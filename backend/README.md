# Fundo — Loan Management API

.NET 6 / C# backend for the Loan Management take-home test, built with Clean Architecture,
JWT authentication, EF Core + SQL Server, and a full test pyramid (unit, integration,
architecture). See [`docs/plan-backend.md`](../docs/plan-backend.md) at the repo root for the
full design rationale — this README covers how to run it and the key decisions.

## Quick start

### Option A — Docker Compose (recommended, zero local setup)

```sh
cp .env.example .env   # from the repo root; then edit values if you like
docker compose up --build
```

This builds the API image, starts SQL Server, waits for its healthcheck, applies EF Core
migrations, seeds demo data, and starts the API on **http://localhost:8080**. The same
`docker compose up` also builds and serves the Angular frontend on **http://localhost:4200**
(see [`frontend/README.md`](../frontend/README.md)) — one command for the whole stack.

Seeded login (see `.env` → `SEED_DEFAULT_PASSWORD`, default `Passw0rd!`):

```
admin@fundo.com   / Passw0rd!
analyst@fundo.com / Passw0rd!
```

Try it:

```sh
curl -X POST http://localhost:8080/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@fundo.com","password":"Passw0rd!"}'
```

### Option B — Local `dotnet run`

The solution targets **net6.0** (net6 is EOL — see [Trade-offs](#trade-offs-and-what-id-do-with-more-time) —
but the scaffold explicitly asked to keep the existing architecture, so the TFM was left as-is).
If your machine only has newer SDKs installed, install .NET 6 separately, e.g.
`brew install dotnet@6`.

```sh
cd backend/src
dotnet restore

# a SQL Server instance reachable at the connection string in appsettings.Development.json
docker run -d -p 1433:1433 -e ACCEPT_EULA=Y -e SA_PASSWORD=Dev_Passw0rd! \
  mcr.microsoft.com/mssql/server:2022-latest

dotnet run --project Fundo.Applications.WebApi
```

Swagger UI (Development only, with a "Bearer" auth button): `https://localhost:5001/swagger`.

## Environment variables

Set via the repo-root `.env` (copied from `.env.example`, gitignored) and consumed by
`docker-compose.yml`. Not needed for Option B (`dotnet run` reads `appsettings.Development.json`
instead).

| Variable | Required | Description |
|---|---|---|
| `SA_PASSWORD` | yes | SQL Server `sa` password. Must meet SQL Server's complexity policy (8+ chars, upper+lower+digit+symbol). |
| `JWT_KEY` | yes | HMAC signing key for JWTs. Minimum 32 characters. |
| `SEED_DEFAULT_PASSWORD` | yes | Password for both seeded demo users (`admin@fundo.com`, `analyst@fundo.com`). |
| `FRONTEND_ORIGIN` | no (default `http://localhost:4200`) | Origin allowed by CORS to call the API. |

`docker-compose.yml` fails fast with a clear error if a required variable is missing.

## Running tests

```sh
cd backend/src
dotnet test
```

- **Unit tests** (`Unit/`) run instantly, no external dependencies.
- **Integration tests** (`Integration/`) spin up a real SQL Server via
  [Testcontainers](https://dotnet.testcontainers.org/), so **Docker must be running**.
  EF Core's InMemory provider was deliberately not used — it doesn't enforce constraints or
  `rowversion` concurrency behavior, which this suite specifically exercises.
- **Architecture tests** (`Architecture/`) use NetArchTest to fail the build if a layer
  violates the dependency rule below — not just a diagram nobody re-checks.

## Architecture

```
Fundo.Domain            → no dependencies. Entities, invariants, domain exceptions.
Fundo.Application       → use cases, DTOs, validators, ports (interfaces). Depends on Domain only.
Fundo.Infrastructure    → EF Core, JWT, BCrypt, seed. Implements Application's ports.
Fundo.Applications.WebApi → controllers, DI composition root, middleware, ICurrentUserService.
Fundo.Services.Tests    → xUnit: Unit / Integration / Architecture.
```

Dependency direction: `WebApi → Application → Domain`, and `WebApi → Infrastructure → Application`.
`Application` never references `Infrastructure` — the ports it declares are implemented there and
wired up in `WebApi`'s composition root. Enforced by `ArchitectureTests`, not just convention.

**MediatR/CQRS was deliberately skipped.** With five use cases, it's ceremony without payoff;
plain application services with one method each give the same testability and separation with
less indirection. A trade-off worth naming, not an oversight.

### `ICurrentUserService` — a real abstraction, not decoration

```
Fundo.Application.Common.Interfaces.ICurrentUserService   (the port: UserId, Email, IsAuthenticated)
Fundo.Applications.WebApi.Services.CurrentUserService      (the only class that reads ClaimsPrincipal)
```

No service outside `CurrentUserService` ever touches `HttpContext` or `ClaimsPrincipal`. Since this
build has no roles or per-user ownership (see [Auth model](#auth-model) below), its job is
**audit integrity**: `Loan.CreatedByUserId` and `Payment.PerformedByUserId` are read from
`ICurrentUserService`, never from the request body — so a caller can't forge who created a loan
or made a payment. `CreateLoanServiceTests` and `MakePaymentServiceTests` assert this directly
using a `FakeCurrentUserService` that never touches `HttpContext`. The abstraction is also what
makes adding RBAC/ownership later a change confined to one class, not a grep-and-replace across
every service.

## API

| Verb | Route | Auth | Notes |
|---|---|---|---|
| `POST` | `/auth/login` | — | Rate-limited (5/min/IP). Same generic 401 for unknown email vs. wrong password. |
| `POST` | `/loans` | Bearer | 201 + `Location`. `CreatedByUserId` comes from the token, not the body. |
| `GET` | `/loans/{id}` | Bearer | 404 if not found. |
| `GET` | `/loans?page=&pageSize=&status=&applicantName=` | Bearer | Server-side pagination and filtering. |
| `POST` | `/loans/{id}/payment` | Bearer | 400 on overpay/already-paid, 409 on a real concurrent-write conflict. |
| `GET` | `/health` | — | SQL Server connectivity check. |

Every response body — success and error alike — is wrapped in one generic envelope:
`{ code, message, data, correlationId?, errors? }`. `code` is a semantic string (`"OK"`,
`"CREATED"`, `"VALIDATION_ERROR"`, `"NOT_FOUND"`, `"AUTHENTICATION_FAILED"`,
`"CONCURRENCY_CONFLICT"`, `"BUSINESS_RULE_VIOLATION"`, `"INTERNAL_ERROR"`), not a mirror of the
HTTP status — the HTTP status code itself stays semantically correct (200/201/400/401/404/409/500).
`correlationId` also comes back as the `X-Correlation-Id` response header and is attached to every
log line for that request. Success wrapping is applied globally by `ApiResponseResultFilter`
(a result filter, so the four controller actions never build the envelope themselves); errors are
wrapped by `ExceptionHandlingMiddleware`, and the one path that bypasses both — `[ApiController]`'s
automatic 400 on a malformed request body — is normalized to the same shape via
`ConfigureApiBehaviorOptions` in `Startup.cs`, so the frontend only ever unwraps one contract.

This replaces an earlier iteration that used [RFC 7807](https://www.rfc-editor.org/rfc/rfc7807)
`ProblemDetails` for errors — a more standards-compliant, tool-interoperable choice. Moving to a
single custom envelope for both success and error is a deliberate trade-off in exchange for one
consistent, simpler contract for this specific frontend to consume, made explicitly rather than
silently.

## Security

- **JWT**: `ValidateIssuer`/`ValidateAudience`/`ValidateLifetime`/`ValidateIssuerSigningKey` all
  on, `ClockSkew = TimeSpan.Zero` (the 5-minute default would let an "expired" token keep
  working). Signing key validated at startup — the app fails fast if it's missing or short.
- **No user enumeration**: login always returns the same generic 401. When the email doesn't
  exist, the handler still runs a BCrypt hash (`AuthenticationService`) so response time doesn't
  leak which emails are registered.
- **Rate limiting** on `/auth/login` (`AspNetCoreRateLimit` — the framework-native limiter is
  net7+, unavailable on net6).
- **CORS** locked to the configured frontend origin(s); never `AllowAnyOrigin`.
- **Security headers** (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, a strict
  `Content-Security-Policy`) on every response except `/swagger`.
- **Optimistic concurrency** on `Loan.RowVersion`: two simultaneous payments on the same loan
  produce one `200` and one `409`, never a lost update.
- **Input validation in two layers**: FluentValidation at the request boundary (format), domain
  invariants in `Loan`/`Payment` (business rules) — defense in depth, not just one gate.
- **Secrets**: `appsettings.json` (the file committed for every environment) ships empty
  values. Real values come from environment variables in Docker/CI, or `dotnet user-secrets`
  locally. `appsettings.Development.json` **is** committed with clearly-labeled, throwaway
  dev-only values (DB password, JWT key, seed password) so `dotnet run` works out of the box for
  whoever's grading this — never used anywhere but a developer's own machine.

## Auth model

JWT authentication only — no roles, no per-user ownership of loans (any authenticated user can
see and act on all loans). The take-home listed auth as a bonus; this implements it completely
rather than a partial RBAC model. `ICurrentUserService` is structured so adding roles/ownership
later doesn't require touching the application services that already depend on it.

## Seed data

On startup the app applies pending migrations and, if the `Users` table is empty, seeds two users
and ten loans (mix of `active`/`paid`, amounts and names picked to line up with what the original
frontend mockup already showed). The seeder is idempotent — safe to run on every boot, checked
independently per table so a crash mid-seed doesn't leave things unrecoverable.

Running migrations at app startup is a take-home convenience (`docker compose up` stays a
one-liner). In a real deployment this would be a separate release-pipeline step — see
[Trade-offs](#trade-offs-and-what-id-do-with-more-time).

## Project layout

```
backend/
├── Dockerfile               # multi-stage, non-root user, curl-based HEALTHCHECK
├── .dockerignore
└── src/
    ├── src.sln
    ├── Fundo.Domain/
    ├── Fundo.Application/
    ├── Fundo.Infrastructure/
    │   └── Persistence/Migrations/    # committed - not gitignored
    ├── Fundo.Applications.WebApi/
    └── Fundo.Services.Tests/
        ├── Unit/
        ├── Integration/
        └── Architecture/
docker-compose.yml            # repo root: sqlserver + api
.env.example                  # repo root: copy to .env (gitignored)
```

## CI

`.github/workflows/backend.yml` runs on every push/PR touching `backend/`: restore → build →
`dotnet test` (integration tests included — GitHub's `ubuntu-latest` runners ship Docker, which
Testcontainers needs) → `dotnet format --verify-no-changes` → a `docker build` of the API image
to catch a broken Dockerfile before it reaches anyone.

## Trade-offs and what I'd do with more time

- **Migrate to .NET 8 LTS.** net6 went out of support in Nov 2024; kept only because the
  scaffold's own README asked to respect the existing architecture. This is the first thing I'd
  change outside that constraint.
- **Refresh tokens with rotation.** Right now there's just a short-lived access token.
- **RBAC / per-user loan ownership**, building on the `ICurrentUserService` seam that's already
  in place for it.
- **Idempotency-Key on `POST /loans/{id}/payment`** so a retried network request can't double-post
  a payment.
- **Migrations as a separate deploy step**, not something that runs on every container boot.
- **OpenTelemetry** traces/metrics, not just structured logs.

## Known non-issues (documented, not fixed)

- **DataProtection ephemeral-key warning** in container logs: expected for a stateless container;
  this app has no cookies/antiforgery tokens that would need persisted keys across restarts.
- **`dotnet-ef` pinned as a local tool** (`.config/dotnet-tools.json`) at 6.0.36, matching the EF
  Core package version — needed because this machine's ambient SDKs are 8.0/9.0; `dotnet tool
  restore` before running `dotnet ef migrations add` if you need to generate a new one.
