# Question Engine Redesign — Design

**Date:** 2026-11-23
**Status:** Draft for approval
**Scope:** Replace the file-based + Python question pipeline with a single-process .NET engine that fetches questions from the database, generates variants in C#, renders templates with Handlebars, and executes student code via Judge0.

---

## Intent (the why)

Today a question is a folder of three files (`info.json`, `question.html`, `server.py`) and the system depends on **two separately-launched Python services**:

- `:8001` — runs each question's `server.py` `generate()` to produce variant params + correct answers, and is involved in grading.
- `:8002` — the "code-runner", which spins up Docker `gcc` containers to compile and run student C++.

Running those extra services is the pain point. Starting, deploying, and babysitting a separate Python process (and a Docker-in-Docker sandbox) is "too much work." The goal is to collapse the question pipeline into **one .NET backend** and make questions **data in the database** instead of files on disk, while losing none of the existing content.

## Goals

1. **One process.** Variant generation, templating, and grading orchestration all happen inside the existing .NET API. No locally-run Python service for question logic.
2. **Questions live in the DB.** A question's template, metadata (title/topic/tags/week/day), and grading-relevant config are rows/columns in PostgreSQL, fetched at request time. No `question.html` / `info.json` read from disk at runtime.
3. **Handlebars templating.** The question template is a Handlebars source string stored in the DB, rendered server-side with **Handlebars.Net**, filling the generated variant's values. The PrairieLearn-style `<pl-*>` widget tags survive untouched.
4. **C# variant generation.** Each question's generation logic is a compiled C# class, keyed by slug, run in-process.
5. **Judge0 for code execution.** Student C/C++ (and other languages) is compiled and run through the Judge0 API, replacing the Docker code-runner — behind the existing `ICodeRunnerClient` abstraction.
6. **Preserve everything.** All ~20 existing questions are migrated into the DB. Slugs stay identical so `QuestionBestScore` history is preserved.

## Non-goals

- A visual authoring UI (write template + generator + grading in the browser). Authoring stays "seed + DB" for this phase. A later feature.
- Making *algorithmic* question creation code-free. New algorithmic questions ship with a C# generator class + deploy.
- Changing the `<pl-*>` widget taxonomy or the grader types (relabs / exact / sequence / set / code).
- Building our own code sandbox. Judge0 owns isolation.

## Anti-goals (these make it a failure even if it "works")

- Reintroducing a **separately-launched local service** for question logic — the whole point is to remove that.
- Losing any existing question, or any student's best-score history.
- Allowing instructor-authored content to **execute arbitrary code on the server** (this is why runtime-compiled C#/Roslyn and unsandboxed `eval` are rejected — see Decisions).
- Hard-coupling grading to a single code-exec vendor. `ICodeRunnerClient` stays the seam.

---

## Current architecture (what changes)

| Concern | Today | After |
|---|---|---|
| Catalog | `QuestionCatalogReader` scans `questions/` folders | DB-backed repository reads `Questions` table |
| Question content | `info.json` + `question.html` + `server.py` files | Rows/columns in `Questions` |
| Variant generation | `IPythonQuestionClient` → POST `:8001/generate` runs `server.py` | `IQuestionGenerator` C# class, resolved by slug, run in-process |
| Templating | `ParamSubstitution.Substitute(html, params)` (`{{params.x}}`) | `IQuestionTemplateRenderer` using Handlebars.Net |
| Grading | `QuestionGradingEngine` parses `<pl-*>` tags from template | **Unchanged** — reads template from DB instead of file |
| Code execution | `CodeRunnerClient` → Docker runner `:8002` | `Judge0CodeRunnerClient` → Judge0 API |
| Instance storage | `IQuestionInstanceStore` holds params+correctAnswers between create and grade | **Unchanged** |

The player flow is otherwise the same: create-instance → render → student answers → submit → grade → best-score. The frontend player is **unchanged**; it still receives rendered HTML with `<pl-*>` tags and renders them via its component registry.

---

## Decisions (made during brainstorming)

- **Backend stays .NET.** Moving to Node would mean rewriting auth/EF/MediatR/controllers — more work, not less.
- **Handlebars.Net** for templating. It is logic-less and safe for DB-stored, instructor-authored templates, and matches the requested Handlebars model. (Scriban/Fluid were viable alternatives; Handlebars.Net chosen to match the explicit ask.)
- **Compiled C# generators, not JSON specs or JS.** ~10 of the 20 questions compute answers by running real algorithms (Prim's MST, merge/bubble sort, BST traversal, union-find). Declarative JSON cannot express those. Compiled C# is native, needs no interpreter or sandbox library, and migrates every question ~1:1.
  - *Rejected:* runtime-compiled C# from the DB (Roslyn) — cannot be safely sandboxed on .NET (a generator could touch files/network/processes); security regression vs today's locked-down Python sandbox.
  - *Rejected:* JS via Jint — data-driven and sandboxed, but the user prefers C#, and compiled generators avoid the interpreter entirely.
  - *Consequence accepted:* template/metadata/tags/week-day/grading config are editable in the DB without a deploy; adding a brand-new algorithmic question needs a C# class + deploy. Fine for the "seed + DB, no visual authoring" phase.
- **Judge0** for code execution (user-chosen). Cloud or self-hosted; same client code, different base URL.
- **Migrate all 20 existing questions** into the DB, keeping slugs stable.

---

## Data model

New EF entity `Question` (implements `IAuditable`, consistent with existing entities):

| Column | Type | Notes |
|---|---|---|
| `Id` | `Guid` (PK) | |
| `Slug` | `string` unique, maxlen ~200 | Stable; the key the player/best-score use |
| `Uuid` | `Guid` | Carried from `info.json` |
| `Title` | `string` | |
| `Topic` | `string` | |
| `Tags` | `string` (JSON array) or `text[]` | List of tags |
| `Week` | `int?` | Scheduling (existing feature) |
| `Day` | `int?` | Scheduling (existing feature) |
| `ShowCorrectAnswer` | `bool` | |
| `Template` | `text` | Handlebars source (the old `question.html`, `{{params.x}}` preserved) |
| `GeneratorKey` | `string` | Which `IQuestionGenerator` produces variants; defaults to `Slug` |
| `IsActive` | `bool` | Soft hide |
| audit fields | | `CreatedDate/ById`, `UpdatedDate/ById` |

Grading config is **not** a new column: it continues to live in the template's `<pl-*>` tags (`answers-name`, `language`, `atol`, `rtol`, …), exactly as the grading engine reads it today. No schema change to grading.

EF migration `AddQuestions` auto-applies on startup (existing pattern). `QuestionBestScore` is unchanged and keyed by slug — preserved by keeping slugs identical.

---

## Components

### Generation

```csharp
public interface IQuestionGenerator
{
    string Key { get; }                 // matches Question.GeneratorKey (default = slug)
    GeneratedVariant Generate(IRandomSource rng);
}

public record GeneratedVariant(JsonObject Params, JsonObject CorrectAnswers);
```

- One class per question (`SumTwoNumbersGenerator`, `PrimEdgeSelectGenerator`, …), each a near-line-for-line port of its `server.py`.
- Resolved through an `IQuestionGeneratorRegistry` (DI assembly scan or explicit map) by `GeneratorKey`.
- `IRandomSource` wraps `Random` so generation is testable (and optionally seedable). Variants are generated **once** at instance creation and the resulting `correctAnswers` are stored in `IQuestionInstanceStore` — grading reads the stored answers, so the generator is never re-run at grade time.
- Output shapes must match what the grader expects per widget: `code` → `[{ input, expected }]`; `relabs` → number/array; `exact` → string; `sequence` → ordered list; `set` → list of edge pairs.

### Templating

```csharp
public interface IQuestionTemplateRenderer
{
    string Render(string template, JsonObject @params);
}
```

- Handlebars.Net implementation. Renders with context `{ params = <generated params> }` so existing `{{params.x}}` tokens resolve. Current templates are **flat** — only `{{params.<key>}}` (the old `ParamSubstitution` regex matched nothing else); no loops/conditionals exist to port.
- **Must reproduce `ParamSubstitution`'s value contract**, or ~6 questions break silently:
  - Scalar string/number → inserted as text.
  - **Array/object → JSON-serialized** (e.g. `opts` → `["2","4","6","9"]`), because templates inject whole arrays into attributes: `options="{{params.opts}}"`, `nodes="{{params.nodes}}"`, `edges="{{params.edges}}"`, and the frontend parses those attributes as JSON.
  - Inside `attr="…"`, the `"` in that JSON must become `&quot;`. Handlebars.Net's **default `{{ }}` HTML-escaping already does the `"`→`&quot;` step**; the remaining need is JSON-serializing non-primitives. Implement this with a Handlebars.Net **custom formatter** that serializes any non-primitive value to compact JSON. Then default-escaped `{{params.opts}}` yields exactly what `ParamSubstitution` produced.
  - Keep default `{{ }}` escaping (not `{{{ }}}`) — it is required for the quote-safety above. Note a benign difference from the old behavior: scalar strings are now HTML-escaped too (e.g. `<iostream>` in `starter="…"` becomes `&lt;iostream&gt;`), which browsers decode back on `getAttribute`, so widgets read the same value — and it is strictly safer.
- Replaces `ParamSubstitution`.

### Grading

- `QuestionGradingEngine` is reused as-is. `SubmitAnswerCommand` and `CreateQuestionInstanceCommand` load the `Question` from the DB and pass `question.Template` where they previously passed `files.QuestionHtml`.

### Code execution (Judge0)

- New `Judge0CodeRunnerClient : ICodeRunnerClient` (keeps `RunAsync` and `GradeAsync(language, code, tests)`).
- Per test case: submit `{ source_code, language_id, stdin, expected_output, cpu_time_limit, memory_limit }` (base64-encoded) and read back `status`, `stdout`, `stderr`, `compile_output`. Prefer the **batch** submissions endpoint; use `wait=true` or token polling.
- Compile error (Judge0 status *Compilation Error*) → `Compiled=false` with `compile_output`. Otherwise pass = status *Accepted* / stdout matches expected (trimmed).
- `CodeRunConcurrencyLimiter` is retained — now doubly useful to stay under Judge0 per-day quotas.
- Config (`appsettings`): `Judge0:BaseUrl`, `Judge0:AuthHeaderName`, `Judge0:AuthKey`, `Judge0:LanguageIds` (e.g. `cpp → 54`), `Judge0:CpuTimeLimit`, `Judge0:MemoryLimit`.

### Removal / deprecation

- Delete `PythonQuestionClient` + `IPythonQuestionClient`, its DI/HttpClient registration, and the `PythonService` base-address config.
- Replace `CodeRunnerClient` (Docker) with `Judge0CodeRunnerClient`; retire the code-runner project + its `CODE_RUNNER_SECRET`.
- Replace file-scanning `QuestionCatalogReader` with a DB-backed implementation of `IQuestionCatalogReader` + `IQuestionCatalogWriter` (catalog list, `GetQuestion`, `SetSchedule`, `Create`, `Delete` all operate on rows).
- The `python-service/` and `code-runner/` directories are retired from the run/deploy story (kept in git history / `legacy/` if desired).

### Migration / seeding

- A `QuestionSeeder` runs on startup: for each existing `questions/<slug>/` folder, upsert a `Question` row (template from `question.html`, metadata from `info.json`) **idempotently by slug**, provided a matching `IQuestionGenerator` is registered. After one run the folder is vestigial.
- All 20 `server.py` files are ported to C# generator classes. Each is verified to produce the same `correctAnswers` shape the grader consumes.

---

## Frontend impact

- **Player, Participants, Exam, best-score, week/day tree:** unchanged.
- **Add Question form:** currently posts `questionHtml` + `serverPy`. In this phase it can only create/edit **template + metadata** (generation is compiled code), so it is limited to template/metadata edits or deferred until the authoring-UI feature. Decision deferred to the plan.

---

## Constraints & risks

- **Judge0 data egress / cost (hosted).** Student code leaves your server to a third party, and hosted tiers cap submissions/day (Pro €27/mo ≈ 2,000/day, then €0.001 each). Mitigation: self-host Judge0 in Docker — identical client code, internal base URL — if egress or cost matters.
- **Generator fidelity.** Each ported generator must reproduce its `server.py` output distribution and, critically, the exact `correctAnswers` shape per widget type. This is the main correctness risk; each port is verified against the grader during implementation.
- **Template trust.** Templates are instructor-authored and DB-stored. Handlebars.Net is logic-less (safe), but `{{{ }}}` raw output is an XSS vector if templates ever become untrusted; keep default escaping.
- **EF migration** auto-applies on startup (existing behavior).

---

## Left to the builder (plan phase)

- Exact `Question` EF configuration + `AddQuestions` migration; `Tags` storage choice (JSON string vs `text[]`).
- `IQuestionGeneratorRegistry` mechanism (assembly scan vs explicit registration).
- Judge0 client details: batch vs per-case, `wait=true` vs polling, full language-id map, limit values, status→feedback mapping.
- Seeder strategy: import from the `questions/` folder on first run vs embed templates as resources.
- Disposition of the Add Question form for this phase.
- The 20 generator ports themselves (and their verification against the grader).
```