# Fundo — Loan Management System

A **.NET Core (C#) backend** exposing a RESTful API for loan management, and a
**basic Angular frontend** consuming it.

Full design rationale lives in [`docs/plan-backend.md`](docs/plan-backend.md) and
[`docs/plan-frontend.md`](docs/plan-frontend.md), written up front before implementation.
Setup instructions and per-side decisions/trade-offs are in
[`backend/README.md`](backend/README.md) and [`frontend/README.md`](frontend/README.md).

### Quick start (whole stack)

```sh
cp .env.example .env
docker compose up --build
```

Frontend at `http://localhost:4200`, API at `http://localhost:8080`. Seeded login:
`admin@fundo.com` / `Passw0rd!` (see `.env.example` for `SEED_DEFAULT_PASSWORD`).

### What's here beyond the base requirements

- **Backend**: Clean Architecture (`Domain` → `Application` → `Infrastructure`/`WebApi`),
  enforced by executable architecture tests, not just a diagram. JWT authentication with an
  `ICurrentUserService` abstraction used for audit integrity (who created a loan / made a
  payment comes from the token, never the request body). Optimistic concurrency on payments.
  Rate limiting, no user-enumeration on login, structured JSON logs with correlation IDs, every
  response (success and error alike) wrapped in one generic `{ code, message, data }` envelope.
  53 tests: unit, integration (real SQL Server via Testcontainers — EF InMemory doesn't enforce
  constraints or `rowversion`), and architecture tests.
- **Frontend**: the brief only asked for a read-only table; login, create-loan, and
  make-payment were added so all four backend endpoints are actually exercised, not just the
  read path. Signals-based state, `OnPush` everywhere, server-side pagination/filtering, 49
  Karma/Jasmine specs.
- **DevOps**: both sides are dockerized (non-root users, multi-stage builds) and wired into one
  `docker compose up`. Separate GitHub Actions workflows for backend and frontend
  (build/test/lint/format/docker-build), path-scoped so each only runs when its half changes.

### Notable bugs found and fixed along the way

- EF Core silently generated a no-op `UPDATE` instead of an `INSERT` for a newly-created
  `Payment` child entity, because its `Guid` key is assigned by the domain (not by the
  database) — EF's Added-vs-Modified heuristic for entities discovered via navigation fixup
  guesses "Modified" whenever the key already has a non-default value. Every payment was
  silently failing with a false-positive `409 Concurrency conflict` until this was caught by
  hitting the real API, not just the mocked unit tests. Fixed by explicitly tracking the new
  payment as `Added` from the repository.
- nginx's `add_header` doesn't inherit from a `server` block into a `location` block that
  defines its own `add_header` — it's replaced, not merged. The frontend's security headers
  were silently missing from every actual response until this was caught by checking response
  headers against the dockerized container, not just reading the config.
- `FluentAssertions` v8 (present in the original scaffold) is Xceed-licensed for commercial use
  as of that version; downgraded to the last Apache-2.0 release (7.x) to avoid shipping a
  licensing liability.

### Test coverage (measured, not estimated)

Coverage was measured, not inferred from test counts: coverlet for the backend
(`dotnet test --collect:"XPlat Code Coverage"`) and Istanbul for the frontend
(`ng test --code-coverage`).

| Project / layer | Line coverage | Branch coverage |
|---|---|---|
| `Fundo.Domain` | **100%** | 100% |
| `Fundo.Application` | 97.0% | 75.0% |
| `Fundo.Infrastructure` | 71.9% | 55.5% |
| `Fundo.Applications.WebApi` | 70.6% | 51.3% |
| **Backend overall** | **77.6%** | 61.5% |
| **Frontend overall** | **94.4%** (98.1% of functions) | 78.4% |

Coverage is concentrated where the business risk actually lives, not spread thin chasing one
blended number. `Fundo.Domain` — the loan/payment invariants, the actual rules that make this
a lending product and not CRUD — is the number that matters here, not the total. The lower
`Infrastructure`/`WebApi` figures are largely EF configuration, DI wiring, and Swagger
plumbing exercised indirectly by the 10 integration tests rather than asserted line-by-line;
that's a reasonable place for coverage to taper off.

Reproduce locally:

```sh
cd backend/src && ../scripts/dotnet6 test --collect:"XPlat Code Coverage"   # or `dotnet test`
cd frontend && npx ng test --watch=false --browsers=ChromeHeadless --code-coverage
```

### Project structure, at a glance

- **Backend** — one project per Clean Architecture layer, dependency direction enforced by
  executable `ArchitectureTests` (NetArchTest), not just a diagram:
  ```
  Fundo.Domain              → no dependencies: entities, invariants, domain exceptions.
  Fundo.Application         → use cases, DTOs, validators, ports. Depends on Domain only.
  Fundo.Infrastructure      → EF Core, JWT, BCrypt, seed. Implements Application's ports.
  Fundo.Applications.WebApi → controllers, DI composition root, middleware, ICurrentUserService.
  Fundo.Services.Tests      → Unit / Integration / Architecture, one folder each.
  ```
  Full rationale, including why MediatR/CQRS was deliberately skipped, in
  [`backend/README.md#architecture`](backend/README.md#architecture).
- **Frontend** — feature-based, not type-based: `core/` (singletons — auth, HTTP interceptors),
  `features/*` (one folder per screen, each owning its own `data-access` service), `shared/ui`
  (dumb, stateless components). Standalone components and signals throughout, no NgModules.
  Full layout in [`frontend/README.md#architecture`](frontend/README.md#architecture).

### Best practices applied

- **Architecture**: dependency inversion at every layer boundary, enforced by tests rather than
  convention; a real `ICurrentUserService` abstraction instead of `HttpContext` leaking into
  business logic; DTOs never equal domain entities.
- **Testing pyramid, not just a test count**: fast unit tests for domain/application logic,
  integration tests against a real SQL Server (Testcontainers — EF InMemory doesn't enforce
  `rowversion` concurrency or constraints, so it would have hidden the payment-tracking bug
  described above), architecture tests that fail the build on a layering violation.
- **Security**: JWT hardened (`ClockSkew = TimeSpan.Zero`, signing key validated at startup),
  no user-enumeration on login, rate limiting, strict CORS, security headers on every response,
  optimistic concurrency on money-moving writes, secrets never committed for real environments.
- **Observability**: structured JSON logs, correlation IDs threaded through every request and
  surfaced back to the client in the response envelope, one consistent error contract with a
  stable machine-readable `code` per failure mode instead of parsing message strings.
- **DevOps**: multi-stage, non-root Docker images on both sides; one `docker compose up` for the
  whole stack; path-scoped CI so backend/frontend pipelines only run when their half changes;
  `dotnet format`/ESLint/Prettier enforced in CI, not just recommended locally.

### Recommendations for a production rollout, in priority order

1. **Upgrade the backend to .NET 8 LTS** (net6 has been out of support since Nov 2024) **and the
   frontend past its current `npm audit` finding** (fixed only by a major Angular version jump).
   Both were scaffolded this way and deliberately kept to respect the given stack — this is the
   first thing to change outside that constraint, not an oversight.
2. **Refresh-token rotation.** Today there's only a short-lived access token; fine for a
   take-home, not for a real session lifecycle.
3. **RBAC / per-user loan ownership.** `ICurrentUserService` is already the seam this plugs into
   without touching every call site.
4. **Idempotency-Key on `POST /loans/{id}/payment`** so a retried network request can't
   double-post a payment.
5. **Migrations as a separate release-pipeline step**, not something that runs on every
   container boot — fine for a one-command take-home demo, not for a real deploy.
6. **OpenTelemetry traces/metrics** alongside the structured logs that already exist.
7. **A committed, CI-wired Playwright E2E suite**, replacing the ad-hoc script used to verify
   this build manually during development.

(Full per-side detail and additional smaller trade-offs in each README's own section:
[`backend/README.md#trade-offs-and-what-id-do-with-more-time`](backend/README.md#trade-offs-and-what-id-do-with-more-time),
[`frontend/README.md#trade-offs-and-what-id-do-with-more-time`](frontend/README.md#trade-offs-and-what-id-do-with-more-time).)