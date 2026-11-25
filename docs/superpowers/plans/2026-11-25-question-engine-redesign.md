# Question Engine Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the file-based + Python question pipeline with a single-process .NET engine that fetches questions from PostgreSQL, generates variants with compiled C# generators, renders templates with Handlebars.Net, and executes student code via Judge0.

**Architecture:** A new `Question` EF entity holds each question's Handlebars template + metadata. At request time the backend loads the row, resolves a compiled `IQuestionGenerator` (keyed by slug) to produce `params` + `correctAnswers`, renders the template with Handlebars.Net, and grades with the existing `QuestionGradingEngine`. Code execution moves behind a new `Judge0CodeRunnerClient` implementing the unchanged `ICodeRunnerClient`. The `:8001` Python service is removed; the Docker code-runner is replaced by Judge0.

**Tech Stack:** .NET 10, EF Core 10 + Npgsql, MediatR, HandlebarsDotNet (new), Judge0 REST API, xUnit (new test project), Angular 19 (one form change).

**Spec:** `docs/superpowers/specs/2026-11-23-question-engine-redesign-design.md`

## Global Constraints

- Backend stays .NET; no new runtime service is introduced for question logic (the point of the redesign). One line, verbatim intent from the spec.
- **Slugs stay identical** across migration — `QuestionBestScore` is keyed by slug and its history must survive.
- The `<pl-*>` widget tags and the five grader types (`relabs`/`exact`/`sequence`/`set`/`code`) are unchanged; `QuestionGradingEngine` is reused as-is.
- Templating must reproduce `ParamSubstitution`'s value contract: scalars inserted as text; **arrays/objects JSON-serialized**; inside `attr="…"` the `"` becomes `&quot;` (Handlebars default `{{ }}` escaping provides the quote step).
- Instructor-authored templates must not execute arbitrary code (Handlebars.Net is logic-less — keep it that way; no runtime C#/JS eval).
- This codebase has **no existing test project**. This plan adds one xUnit project, `EduTrail.Tests`, for pure-logic units. EF/DI/controller/seeder/Program wiring is verified by `dotnet build` + a smoke run with `curl`, matching the project's established manual-verification convention.
- `Question.GeneratorKey` defaults to the slug. Variants are generated **once** at instance creation; `correctAnswers` are stored in `IQuestionInstanceStore`, so the generator is never re-run at grade time.

## Review Focus

- **Judge0 unreachable / network error during grading** → the submit must return field feedback ("code runner unavailable"), never a 500. (Task 10 test.)
- **Judge0 compile error** (status *Compilation Error*) → `GradeCodeResult.Compiled = false` with the first compiler line as the message. (Task 10 test.)
- **Array param rendered into an attribute** (`options="{{params.opts}}"`) → emitted as `&quot;`-escaped JSON, not `System.Object[]`. (Task 1 test.)
- **Code question's correct answers stay hidden** — `GetCorrectAnswersQuery` still strips `pl-code-editor` answer names after the template moves to the DB. (Task 8 test / smoke.)
- **Seeded slug with no registered generator** → seeding skips that question with a logged warning rather than crashing startup; the catalog simply omits it. (Task 9 test.)

---

### Task 1: Question template renderer (Handlebars.Net + JSON formatter)

**Files:**
- Modify: `src/EduTrail.Backend/EduTrail.Infrastructure/EduTrail.Infrastructure.csproj` (add `Handlebars.Net` 2.1.6)
- Create: `src/EduTrail.Backend/EduTrail.Application/QuestionCatalog/Player/IQuestionTemplateRenderer.cs`
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Services/HandlebarsTemplateRenderer.cs`
- Create: `tests/EduTrail.Tests/EduTrail.Tests.csproj` (xUnit; references Application + Infrastructure; add to `EduTrail.sln`)
- Test: `tests/EduTrail.Tests/HandlebarsTemplateRendererTests.cs`

**Interfaces:**
- Produces: `IQuestionTemplateRenderer.Render(string template, JsonElement @params) -> string`; `HandlebarsTemplateRenderer : IQuestionTemplateRenderer`.

- [ ] **Step 1: Create the xUnit test project** referencing `EduTrail.Application` and `EduTrail.Infrastructure`, add it to `EduTrail.sln`, and add `Handlebars.Net` to the Infrastructure csproj.

- [ ] **Step 2: Write the failing tests** in `HandlebarsTemplateRendererTests.cs`:

```csharp
// params: { prompt:"Add", opts:["2","4"], m:5 }, template uses {{params.x}}
RendersScalarStringAsText()            // "{{params.prompt}}" -> "Add"
RendersNumberAsText()                  // "{{params.m}}" -> "5"
RendersArrayAsQuotEscapedJson()        // options="{{params.opts}}" -> options="[&quot;2&quot;,&quot;4&quot;]"
RendersObjectAsJson()                  // nested object param -> &quot;-escaped JSON
MissingKeyRendersEmpty()               // "{{params.nope}}" -> "" (no throw)
```

- [ ] **Step 3: Run the tests, verify they fail** — Run: `dotnet test tests/EduTrail.Tests` — Expected: FAIL (type not defined).

- [ ] **Step 4: Implement `HandlebarsTemplateRenderer`.** Define `IQuestionTemplateRenderer`. In the impl, build a `IHandlebars` with a custom formatter registered via `configuration.Formatters` (or an `IFormatter`) that serializes any non-primitive value to compact JSON (`JsonSerializer.Serialize`); primitives format normally. Compile the template and invoke with context `{ params = <params as nested dictionaries> }` — convert the `JsonElement` into `Dictionary<string,object?>` / `List<object?>` / scalars so Handlebars resolves `{{params.key}}` and the formatter sees real arrays/objects. Keep default `{{ }}` HTML-escaping (supplies `"`→`&quot;`).

- [ ] **Step 5: Run the tests, verify they pass** — Run: `dotnet test tests/EduTrail.Tests` — Expected: PASS.

- [ ] **Step 6: Commit** — `feat: add Handlebars template renderer with JSON formatter`.

---

### Task 2: Deterministic random source

**Files:**
- Create: `src/EduTrail.Backend/EduTrail.Application/QuestionCatalog/Generation/IRandomSource.cs`
- Create: `src/EduTrail.Backend/EduTrail.Application/QuestionCatalog/Generation/SeededRandomSource.cs`
- Test: `tests/EduTrail.Tests/SeededRandomSourceTests.cs`

**Interfaces:**
- Produces: `IRandomSource` with `int NextInt(int minInclusive, int maxInclusive)`, `double NextDouble()`, `T Choice<T>(IReadOnlyList<T> items)`, `List<T> Sample<T>(IReadOnlyList<T> items, int count)` (distinct, no repeats), `void Shuffle<T>(IList<T> items)`. `SeededRandomSource(int? seed = null)` wraps `System.Random`.

- [ ] **Step 1: Write the failing tests:**

```csharp
NextIntRespectsInclusiveBounds()       // always in [min,max]; min==max returns min
SameSeedProducesSameSequence()         // two seeded sources agree across NextInt/Choice/Shuffle
SampleReturnsDistinctItemsOfCount()    // count distinct items drawn from the pool
```

- [ ] **Step 2: Run tests, verify they fail** — Run: `dotnet test tests/EduTrail.Tests` — Expected: FAIL.
- [ ] **Step 3: Implement `SeededRandomSource`.** `NextInt` uses `Random.Next(min, max+1)`. `Sample` shuffles a copy and takes `count`. `Choice` indexes by `Random.Next(items.Count)`.
- [ ] **Step 4: Run tests, verify they pass** — Expected: PASS.
- [ ] **Step 5: Commit** — `feat: add seeded random source for question generators`.

---

### Task 3: Generator abstraction, registry, and first two generators

**Files:**
- Create: `src/EduTrail.Backend/EduTrail.Application/QuestionCatalog/Generation/IQuestionGenerator.cs`
- Create: `src/EduTrail.Backend/EduTrail.Application/QuestionCatalog/Generation/IQuestionGeneratorRegistry.cs`
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Services/QuestionGeneratorRegistry.cs`
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Questions/Generators/SumTwoNumbersGenerator.cs`
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Questions/Generators/ModularArithmeticGenerator.cs`
- Test: `tests/EduTrail.Tests/GeneratorTests.cs`

**Interfaces:**
- Produces:
  - `record GeneratedVariant(JsonObject Params, JsonObject CorrectAnswers)` (System.Text.Json.Nodes).
  - `interface IQuestionGenerator { string Key { get; } GeneratedVariant Generate(IRandomSource rng); }`
  - `interface IQuestionGeneratorRegistry { IQuestionGenerator? Resolve(string key); IReadOnlyCollection<string> Keys { get; } }`
  - `QuestionGeneratorRegistry(IEnumerable<IQuestionGenerator> generators)` — indexes by `Key`.
- Consumes: `IRandomSource` (Task 2).

- [ ] **Step 1: Write the failing tests:**

```csharp
RegistryResolvesByKey()                       // Resolve("sum-two-numbers") != null; Resolve("nope")==null
SumTwoNumbers_ProducesFiveCodeTestCases()     // CorrectAnswers["code"] is array len 5, each {input,expected}; Params has prompt, sample_input, starter_code
ModularArithmetic_ResultEqualsFormula()       // CorrectAnswers["result"] == (a*b)%m for the generated Params a,b,m
```

- [ ] **Step 2: Run tests, verify they fail** — Expected: FAIL.
- [ ] **Step 3: Implement the abstraction + registry + two generators.** Port `questions/sum-two-numbers/server.py` and `questions/modular-arithmetic/server.py` to C# against `IRandomSource`, building `JsonObject`s. `Key` returns the slug. (Shape contracts in Task 4's table.)
- [ ] **Step 4: Run tests, verify they pass** — Expected: PASS.
- [ ] **Step 5: Commit** — `feat: add question generator abstraction, registry, and first generators`.

---

### Task 4: Port the 10 algorithmic generators

**Files:**
- Create one generator per slug under `src/EduTrail.Backend/EduTrail.Infrastructure/Questions/Generators/`
- Test: `tests/EduTrail.Tests/AlgorithmicGeneratorTests.cs`

**Interfaces:** Consumes `IQuestionGenerator`/`IRandomSource`. Each class implements `IQuestionGenerator` with `Key` = slug.

Port each from its `questions/<slug>/server.py` (read the file). The `CorrectAnswers` shape per widget — read `questions/<slug>/question.html` to confirm the `answers-name` and `pl-*` tag:

| Slug | Widget | `correctAnswers[name]` shape |
|---|---|---|
| prim-edge-select | pl-graph-select | list of `[u,v]` edge pairs (the MST) |
| prim-edge-order | pl-order-blocks | ordered list of edge labels |
| prim-mst-weight | pl-number-input | number (total MST weight) |
| merge-sort | pl-order-blocks | ordered list (merge steps) |
| bubble-sort-sequence | pl-order-blocks | ordered list (pass states) |
| bst-traversal | pl-* (read html) | list or string per html |
| testbst | pl-* (read html) | per html |
| unionv5 | pl-* (read html) | per html |
| uptree-path-compression | pl-* (read html) | per html |
| uptree-v5 | pl-* (read html) | per html |

- [ ] **Step 1: Write the failing tests** — one invariant test per generator asserting the `correctAnswers` shape and a correctness invariant that does not just restate the code. Examples:

```csharp
PrimEdgeSelect_Returns4MstEdges_AllFromGraph()   // 5 nodes -> 4 MST edges, each present in Params["edges"]
PrimMstWeight_WeightEqualsSumOfMstEdges()
MergeSort_FinalBlockIsSortedInput()
// ...one per slug; for the read-from-html ones, assert answers-name key exists with the html's shape
```

- [ ] **Step 2: Run tests, verify they fail** — Expected: FAIL.
- [ ] **Step 3: Implement the 10 generators** by porting each `server.py` (union-find, Prim's, sorts, tree build/traversal) to C#. Register nothing here beyond the classes (DI assembly scan picks them up in Task 8).
- [ ] **Step 4: Run tests, verify they pass** — Expected: PASS.
- [ ] **Step 5: Commit** — `feat: port algorithmic question generators to C#`.

---

### Task 5: Port the 8 remaining generators

**Files:**
- Create one generator per slug under `.../Questions/Generators/`: `add`, `double-a-number`, `file-read-write`, `prime-number`, `multiple-choice`, `order-block`, `order-blocks`, `ordering-blocks-v2`
- Test: `tests/EduTrail.Tests/SimpleGeneratorTests.cs`

**Interfaces:** As Task 4.

| Slug | Widget | `correctAnswers[name]` shape |
|---|---|---|
| add | pl-code-editor | array of `{input,expected}` |
| double-a-number | pl-code-editor | array of `{input,expected}` |
| file-read-write | pl-code-editor | array of `{input,expected}` + `solution` string |
| prime-number | pl-number-input or pl-multiple-choice (read html) | per html |
| multiple-choice | pl-multiple-choice | the correct option string; `Params["opts"]` has 4 shuffled options incl. correct |
| order-block / order-blocks / ordering-blocks-v2 | pl-order-blocks | ordered list of block labels |

- [ ] **Step 1: Write the failing tests** — one shape/invariant test per generator (e.g. `MultipleChoice_HasFourOptionsIncludingCorrect()`, `FileReadWrite_ProvidesSolutionAndTests()`).
- [ ] **Step 2: Run tests, verify they fail** — Expected: FAIL.
- [ ] **Step 3: Implement the 8 generators** by porting each `server.py`.
- [ ] **Step 4: Run tests, verify they pass** — Expected: PASS.
- [ ] **Step 5: Commit** — `feat: port remaining question generators to C#`.

---

### Task 6: `Question` entity, EF configuration, and migration

**Files:**
- Create: `src/EduTrail.Backend/EduTrail.Domain/Entities/Question.cs`
- Modify: `src/EduTrail.Backend/EduTrail.Infrastructure/Data/AppDbContext.cs` (add `DbSet<Question> Questions`; configure in `OnModelCreating`)
- Create: EF migration `AddQuestions`

**Interfaces:**
- Produces: `Question` with `Guid Id`, `string Slug`, `Guid Uuid`, `string Title`, `string Topic`, `string Tags` (JSON array string), `int? Week`, `int? Day`, `bool ShowCorrectAnswer`, `string Template`, `string GeneratorKey`, `bool IsActive`, plus `IAuditable` fields (match existing entities).

- [ ] **Step 1: Create the `Question` entity** implementing `IAuditable` like existing entities; `Template` mapped to `text`.
- [ ] **Step 2: Configure in `AppDbContext.OnModelCreating`** — unique index on `Slug`; `Tags` stored as a string column.
- [ ] **Step 3: Add the migration** — Run: `dotnet ef migrations add AddQuestions --project src/EduTrail.Backend/EduTrail.Infrastructure --startup-project src/EduTrail.Backend/EduTrail.API`.
- [ ] **Step 4: Verify build + migration compiles** — Run: `dotnet build src/EduTrail.Backend/EduTrail.API` — Expected: success; migration file present.
- [ ] **Step 5: Commit** — `feat: add Question entity and AddQuestions migration`.

---

### Task 7: DB-backed catalog reader/writer + `QuestionRecord`

**Files:**
- Modify: `.../QuestionCatalog/IReaders/IQuestionCatalogReader.cs` (add `GetQuestionAsync`)
- Create: `.../QuestionCatalog/Dtos/QuestionRecord.cs`
- Modify: `.../QuestionCatalog/Authoring/IQuestionCatalogWriter.cs` (`QuestionDraft`: replace `ServerPy` with `string GeneratorKey`, `QuestionHtml`→`Template`)
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Services/DbQuestionCatalogReader.cs` (implements reader + writer against `AppDbContext`)
- Modify: `.../QuestionCatalog/Authoring/CreateCatalogQuestionCommand.cs` (new draft shape)
- Modify: `src/EduTrail.Backend/EduTrail.Infrastructure/DependencyInjection.cs` (swap `QuestionCatalogReader` → `DbQuestionCatalogReader` for both interfaces)

**Interfaces:**
- Produces:
  - `record QuestionRecord(string Slug, Guid Uuid, string Title, string Topic, List<string> Tags, int? Week, int? Day, bool ShowCorrectAnswer, string Template, string GeneratorKey)`
  - `IQuestionCatalogReader.GetQuestionAsync(string slug) -> Task<QuestionRecord?>` (keep `GetCatalogAsync`; **remove** `GetQuestionFilesAsync`)
  - `DbQuestionCatalogReader` implementing `IQuestionCatalogReader` + `IQuestionCatalogWriter`: `GetCatalogAsync` (active rows → DTOs), `GetQuestionAsync`, `CreateQuestionAsync(draft)` (insert row, slugify title, unique slug), `DeleteQuestion`/`SetScheduleAsync` (operate on rows; keep slug-validation + instructor semantics unchanged).
- Consumes: `AppDbContext` (Task 6).

- [ ] **Step 1: Define `QuestionRecord`, add `GetQuestionAsync`, reshape `QuestionDraft`.** Remove `GetQuestionFilesAsync` from the interface (consumers migrate in Task 8).
- [ ] **Step 2: Implement `DbQuestionCatalogReader`** mapping rows↔DTOs (`Tags` JSON (de)serialized); port slug validation/slugify/containment semantics from the old reader.
- [ ] **Step 3: Update `CreateCatalogQuestionCommand`** to the new draft (template + generatorKey; validate generatorKey is non-empty).
- [ ] **Step 4: Swap DI registration** to `DbQuestionCatalogReader` for both interfaces; delete the `QuestionCatalogReader` registrations.
- [ ] **Step 5: Verify build** — Run: `dotnet build src/EduTrail.Backend/EduTrail.API` — Expected: FAILS only in the three player consumers that still call `GetQuestionFilesAsync` (fixed in Task 8). Confirm the failure is limited to those files.
- [ ] **Step 6: Commit** — `feat: DB-backed question catalog reader/writer`.

---

### Task 8: Wire the player path to the DB + generators + renderer

**Files:**
- Modify: `.../QuestionCatalog/Player/CreateQuestionInstanceCommand.cs`
- Modify: `.../QuestionCatalog/Player/SubmitAnswerCommand.cs`
- Modify: `.../QuestionCatalog/Player/GetCorrectAnswersQuery.cs`
- Modify: `src/EduTrail.Backend/EduTrail.Infrastructure/DependencyInjection.cs` (register `IQuestionTemplateRenderer`, `IQuestionGeneratorRegistry`, and all `IQuestionGenerator`s via assembly scan; register `IRandomSource` factory)
- Delete: `.../QuestionCatalog/Player/ParamSubstitution.cs`
- Test: `tests/EduTrail.Tests/GetCorrectAnswersStripCodeTests.cs`

**Interfaces:**
- Consumes: `IQuestionCatalogReader.GetQuestionAsync` (Task 7), `IQuestionGeneratorRegistry` (Task 3), `IQuestionTemplateRenderer` (Task 1).

- [ ] **Step 1: Rewrite `CreateQuestionInstanceCommand.Handle`** — load `QuestionRecord` via `GetQuestionAsync`; `registry.Resolve(record.GeneratorKey)` (null → return null); `var variant = generator.Generate(new SeededRandomSource())`; convert `variant.Params`/`CorrectAnswers` `JsonObject`→`JsonElement`; `_store.Save(slug, params, correctAnswers)`; `renderer.Render(record.Template, params)`; return DTO with `ShowCorrectAnswer = record.ShowCorrectAnswer`. Drop `IPythonQuestionClient`.
- [ ] **Step 2: Update `SubmitAnswerCommand` and `GetCorrectAnswersQuery`** to call `GetQuestionAsync` and pass `record.Template` where `files.QuestionHtml` was used.
- [ ] **Step 3: Register renderer + registry + generators + random source** in DI (assembly-scan `IQuestionGenerator` from the Infrastructure assembly).
- [ ] **Step 4: Write + run the strip-code test** — `GetCorrectAnswers_RemovesCodeEditorAnswerNames()` against a template containing `pl-code-editor answers-name="code"`: the returned object omits `code`. Expected: PASS.
- [ ] **Step 5: Verify build** — Run: `dotnet build src/EduTrail.Backend/EduTrail.API` — Expected: success (no remaining `GetQuestionFilesAsync`/`IPythonQuestionClient` references).
- [ ] **Step 6: Commit** — `feat: wire question player to DB generators and Handlebars renderer`.

---

### Task 9: Startup seeder — import existing questions into the DB

**Files:**
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Services/QuestionSeeder.cs`
- Modify: `src/EduTrail.Backend/EduTrail.API/Program.cs` (run seeder in the startup scope, after `Migrate()`)
- Test: `tests/EduTrail.Tests/QuestionSeederTests.cs`

**Interfaces:**
- Produces: `QuestionSeeder.SeedAsync()` — for each `questions/<slug>/` folder with `info.json` + `question.html`, upsert a `Question` row (idempotent by slug: insert if absent, else leave content unless `--reseed`) **only when** a generator with `Key == slug` is registered; otherwise log a warning and skip. `Template` ← `question.html`; metadata ← `info.json`; `GeneratorKey` ← slug.
- Consumes: `AppDbContext`, `IQuestionGeneratorRegistry`, questions-path resolution (reuse the existing walk-up logic).

- [ ] **Step 1: Write the failing test** — `Seeder_SkipsSlugsWithoutGenerator()` (registry with a subset → only those rows created; a warning surfaced). Use EF Core InMemory or SQLite-in-memory `AppDbContext`.
- [ ] **Step 2: Run test, verify it fails** — Expected: FAIL.
- [ ] **Step 3: Implement `QuestionSeeder`** and call it from `Program.cs` startup scope.
- [ ] **Step 4: Run test, verify it passes** — Expected: PASS.
- [ ] **Step 5: Smoke test** — start Postgres + API; Run: `curl -ks https://localhost:7238/api/QuestionCatalog` (with auth cookie) — Expected: 20 questions. Create an instance for `modular-arithmetic` and submit a correct answer — Expected: rendered HTML + score 1. (Code questions covered in Task 10.)
- [ ] **Step 6: Commit** — `feat: seed existing questions into the database on startup`.

---

### Task 10: Judge0 code-runner client

**Files:**
- Create: `src/EduTrail.Backend/EduTrail.Infrastructure/Services/Judge0CodeRunnerClient.cs`
- Modify: `src/EduTrail.Backend/EduTrail.API/Program.cs` (replace the `CodeRunnerClient` HttpClient registration with Judge0; **remove** the `IPythonQuestionClient` registration)
- Modify: `src/EduTrail.Backend/EduTrail.API/appsettings.json` (add `Judge0` section; remove `PythonService` + `CodeRunner`)
- Delete: `.../Services/CodeRunnerClient.cs`
- Test: `tests/EduTrail.Tests/Judge0CodeRunnerClientTests.cs`

**Interfaces:**
- Produces: `Judge0CodeRunnerClient : ICodeRunnerClient` (unchanged `RunAsync` + `GradeAsync`). Config keys: `Judge0:BaseUrl`, `Judge0:AuthHeaderName`, `Judge0:AuthKey`, `Judge0:LanguageIds` (map e.g. `cpp:54`), `Judge0:CpuTimeLimit`, `Judge0:MemoryLimit`.
- Consumes: `ICodeRunnerClient` contract (`RunCodeResult`, `GradeCodeResult`, `CodeTestCase`, `CodeCaseResult`).

- [ ] **Step 1: Write the failing tests** with a stub `HttpMessageHandler` returning canned Judge0 JSON:

```csharp
Grade_AllAccepted_ReturnsCompiledAllPassed()      // status.id 3 for each -> Compiled, all CodeCaseResult.Passed
Grade_CompilationError_ReturnsNotCompiled()       // status.id 6 + compile_output -> Compiled=false, first line message
Grade_WrongOutput_ReturnsPassedFalse()            // stdout != expected -> Passed=false
Run_MapsStdoutStderrExit()                         // single submission -> RunCodeResult fields
```

- [ ] **Step 2: Run tests, verify they fail** — Expected: FAIL.
- [ ] **Step 3: Implement `Judge0CodeRunnerClient`** — base64-encode `source_code`/`stdin`/`expected_output`; submit a batch (or per-case) with `wait=true`; map Judge0 `status.id` (3 Accepted, 6 Compilation Error, others → failed) and decode outputs into the result records; map `language` via `Judge0:LanguageIds`.
- [ ] **Step 4: Run tests, verify they pass** — Expected: PASS.
- [ ] **Step 5: Update `Program.cs` + `appsettings.json`** — register `Judge0CodeRunnerClient` as `ICodeRunnerClient` (base URL + optional auth header from config; default base URL a local self-hosted Judge0, e.g. `http://localhost:2358`); remove the Python + Docker-runner registrations and config keys.
- [ ] **Step 6: Smoke test** against a reachable Judge0 (self-hosted or cloud): submit the `sum-two-numbers` code question with a correct solution → score 1; with a non-compiling snippet → compile-error feedback; stop Judge0 → submit returns "code runner unavailable" feedback, not 500.
- [ ] **Step 7: Commit** — `feat: execute student code via Judge0`.

---

### Task 11: Frontend Add Question form

**Files:**
- Modify: the Add Question component under `src/WebSpa/src/app/features/learning-suite/components/questions/` (fields: `template` + `generatorKey`; remove `serverPy`)
- Modify: `question-catalog.service.ts` create payload to `{ title, topic, tags, template, generatorKey }`

**Interfaces:**
- Consumes: `POST api/QuestionCatalog` with the new body shape (Task 7).

- [ ] **Step 1: Update the form + model + service payload** to the new fields; label `generatorKey` as "Generation logic (registered key)".
- [ ] **Step 2: Verify build** — Run: `cd src/WebSpa && npm run build` — Expected: success.
- [ ] **Step 3: Commit** — `feat: update Add Question form for DB-backed questions`.

---

### Task 12: Remove the Python pipeline and update run docs

**Files:**
- Delete: `.../Services/PythonQuestionClient.cs`, `.../QuestionCatalog/IReaders`/`...` old file-based `QuestionCatalogReader.cs`, `IPythonQuestionClient` from `IPlayerAbstractions.cs`, `QuestionFiles` record if now unused
- Modify: `HOWTORUN.md` / any start scripts — drop `python-service` and `code-runner`; add the Judge0 prerequisite
- Move: `python-service/` and `code-runner/` to `legacy/` (or delete) — retire from the run story

**Interfaces:** None produced.

- [ ] **Step 1: Delete the dead Python/file-based code** and any now-unused types; fix references.
- [ ] **Step 2: Update `HOWTORUN.md`** — services are now API + Postgres + Angular (+ external/self-hosted Judge0); remove the two Python services.
- [ ] **Step 3: Verify build + full smoke** — Run: `dotnet build src/EduTrail.Backend/EduTrail.API`; start API + Postgres + Angular + Judge0; sign in, open a code question and a non-code question, submit each, confirm best-score still records. Expected: all pass with no Python service running.
- [ ] **Step 4: Commit** — `chore: remove Python question pipeline; Judge0 + DB only`.

---

## Notes for the executor

- **Judge0 hosting is a config choice, not a code change.** Default the client to a local self-hosted Judge0 base URL; pointing at the cloud API is `Judge0:BaseUrl` + `Judge0:AuthHeaderName`/`AuthKey`. Confirm with the user which to use before the Task 10 smoke test.
- **Generator fidelity is the top risk.** For each port, read the original `server.py` and `question.html` together and make the test assert an invariant of the answer (e.g. "the MST has 4 edges and each is in the graph"), not a restatement of the code.
- The frontend player, Participants tree, Exam, and best-score features are untouched by design — do not modify them.
