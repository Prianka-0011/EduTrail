# How to Run EduTrail

EduTrail has **three parts** that run together, plus an external code-execution
service (**Judge0**) used only for code-editor questions:

| Part | Tech | URL | Needed for |
|------|------|-----|------------|
| Database | PostgreSQL (Docker) | `localhost:5432` | everything |
| Backend API | ASP.NET Core (.NET 10) | `https://localhost:7238` | everything |
| Frontend | Angular 19 | `https://localhost:4200` | the UI |
| Judge0 (external) | Cloud or self-hosted | configured in `appsettings.json` | C/C++ code questions |

Question generation and templating now run **inside the backend** (compiled C#
generators + Handlebars) — there is no longer a separate Python service.

All folder paths below are relative to the **repo root**, which is the folder that
contains `EduTrail.sln` (e.g. `E:\Projects\eduTrail\EduTrail`).

---

## Prerequisites (install once)

- **.NET 10 SDK** — `dotnet --version`
- **Node.js 18+** — `node -v`
- **Docker Desktop** — `docker --version` (for PostgreSQL, and optionally a
  self-hosted Judge0)

First time only, trust the local HTTPS dev certificate:

```powershell
dotnet dev-certs https --trust
```

---

## 1. Database — PostgreSQL (run from the repo root)

```powershell
docker compose up -d database-edu-trail
```

This starts PostgreSQL on `localhost:5432` with database `EduTrailDb`
(user `postgres`, password `EduTrail123!`). The backend's defaults already match.

> **Port 5432 already in use?** If you also have PostgreSQL installed directly on
> Windows, it occupies 5432 and the backend will fail with
> `password authentication failed`. Stop the Windows service (Administrator
> PowerShell): `Stop-Service postgresql-x64-17` — then restart the container:
> `docker compose restart database-edu-trail`.

Check it: `docker ps` should list `edu-trail-postgres` as `Up`.

> **Docker engine stuck "starting"?** If `docker info` hangs or the container
> won't start even though Docker Desktop is open (the engine can get wedged in a
> half-up state), quit Docker Desktop fully (tray icon → Quit), reopen it, and
> wait for **"Engine running"** before retrying. A reboot clears a stuck engine
> reliably.

---

## 2. Backend API (run from the repo root)

```powershell
dotnet run --project src/EduTrail.Backend/EduTrail.API --launch-profile https
```

- Runs on `https://localhost:7238` (Swagger at `https://localhost:7238/swagger`).
- Applies database migrations automatically on startup.
- **Seeds the question catalog on startup**: imports each `questions/<slug>/`
  folder into the database (idempotent by slug) when a matching C# generator is
  registered. Watch for the `[QuestionSeeder]` line in the console.
- Leave this terminal running.

---

## 3. Frontend (run from `src/WebSpa/`)

First time only — install packages:

```powershell
cd src/WebSpa
npm install
```

Every time — start the dev server:

```powershell
cd src/WebSpa
npm start
```

Open **https://localhost:4200**.

> If you get an OpenSSL error, run `$env:NODE_OPTIONS="--openssl-legacy-provider"`
> in the same terminal first, then `npm start` again.

---

## Code execution — Judge0 (only for C/C++ code questions)

Code-editor questions compile and run student code through **Judge0**
(<https://judge0.com>). Other question types work without it.

Configure it under `Judge0` in
`src/EduTrail.Backend/EduTrail.API/appsettings.json`:

```json
"Judge0": {
  "BaseUrl": "http://localhost:2358",
  "AuthHeaderName": "",
  "AuthKey": "",
  "CpuTimeLimit": "5",
  "MemoryLimit": "256000",
  "LanguageIds": { "cpp": 54, "c": 50, "python": 71, "java": 62 }
}
```

Pick one:

- **Self-hosted (no egress / no cost):** run Judge0 in Docker and point `BaseUrl`
  at it (default `http://localhost:2358`). See the Judge0 install guide for the
  `docker-compose` setup. Leave `AuthHeaderName`/`AuthKey` empty unless you set a
  token.
- **Cloud (RapidAPI):** set `BaseUrl` to the Judge0 CE RapidAPI host and
  `AuthHeaderName` to `X-RapidAPI-Key` with your key in `AuthKey`. Note: student
  code leaves your server, and tiers cap submissions per day.

---

## Start order (quick reference)

Run each in **its own terminal**, in this order:

```powershell
# Terminal 1 — repo root
docker compose up -d database-edu-trail

# Terminal 2 — repo root
dotnet run --project src/EduTrail.Backend/EduTrail.API --launch-profile https

# Terminal 3 — src/WebSpa/
npm start

# (Judge0: self-hosted container or cloud endpoint, only for code questions)
```

Then browse to **https://localhost:4200**.

---

## Sign in

- **Email:** `adminpower@yopmail.com`
- **Password:** `Admin@123`

This is the seeded **Instructor** account (can Browse, Add, and Delete questions).
Students see the **Participants**, **Exam**, and **Practice** menu items.

---

## Adding a question (instructors)

Sign in as the instructor and open **Questions → Add Question**:

- Write the **Template** — Handlebars HTML with `{{params.x}}` placeholders and
  `<pl-*>` inputs (e.g. `<pl-number-input answers-name="result">`).
- Pick a **Generation logic** generator from the dropdown. Each entry shows what
  it randomizes and how the answer is computed (e.g.
  *"Random a, b (5–15) and prime m → answer (a × b) mod m"*). The generator sets
  the correct answer under an `answers-name` your template must reuse (commonly
  `result`).

Variant generation is **compiled C# that ships with the backend**, so the
dropdown lists the generators currently registered. A question that needs
brand-new generation logic (a formula or algorithm none of the listed generators
produce) requires a developer to add a small generator class under
`src/EduTrail.Backend/EduTrail.Infrastructure/Questions/Generators/`; once
deployed it appears in the dropdown automatically.

---

## Stopping

- Frontend / backend: press `Ctrl+C` in each terminal.
- Database: `docker compose stop database-edu-trail` (data is kept),
  or `docker compose down` to remove the container.
```