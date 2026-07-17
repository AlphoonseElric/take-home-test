# Fundo — Loan Management Frontend

Angular 19 (standalone components, signals) frontend for the Loan Management take-home test.
See [`docs/plan-frontend.md`](../docs/plan-frontend.md) at the repo root for the full design
rationale — this README covers how to run it and the key decisions.

## Quick start

### Option A — Docker Compose (whole stack, from the repo root)

```sh
cp .env.example .env   # if you haven't already for the backend
docker compose up --build
```

Opens on **http://localhost:4200**, talking to the API container on port 8080. That `.env` only
holds backend variables — see [`backend/README.md#environment-variables`](../backend/README.md#environment-variables);
the frontend has none of its own (the API base URL is baked in per build via
`src/environments/`, not read from `.env`).

### Option B — Local dev server

Requires the backend running separately (see [`backend/README.md`](../backend/README.md),
Option B — `dotnet run`, which listens on `http://localhost:5080` in Development).

```sh
cd frontend
npm install
npm start
```

Open `http://localhost:4200`. Log in with a seeded user (see backend README):

```
admin@fundo.com   / Passw0rd!
analyst@fundo.com / Passw0rd!
```

## Scripts

```sh
npm start          # ng serve
npm test           # Karma + Jasmine, headless Chrome by default in CI
npm run lint        # ESLint (@angular-eslint)
npm run format      # Prettier --write
npm run format:check
npm run build        # production build → dist/frontend
```

## Architecture

```
src/app/
├── core/                     # singletons - one instance for the whole app
│   ├── auth/                 # AuthService, TokenStorageService, guard, interceptor, jwt.util
│   └── http/                 # error.interceptor, AppHttpError, ApiResponse/ApiErrorResponse models
├── features/
│   ├── auth/login/           # LoginComponent
│   └── loans/
│       ├── data-access/      # LoanService - the only place that knows the /loans API shape
│       ├── loan-list/        # main screen: table, filters, pagination
│       ├── payment-dialog/
│       └── create-loan-dialog/
├── shared/ui/                # dumb, reusable, stateless components (LoanStatusChip)
├── app.component.ts          # shell: toolbar + <router-outlet>
└── app.routes.ts
```

- **Standalone components** throughout, no NgModules.
- **Signals** for component state (`loans`, `loading`, `errorMessage`, filters); `Observable`s
  stay at the RxJS/HTTP boundary, which is what they're for.
- **`OnPush`** change detection everywhere.
- Lazy-loaded routes (`loadComponent`) for `/login` and `/loans`.
- The `loan-list` reload flow is deliberately **imperative, not `effect()`-driven**: every
  mutation site (`onPageChange`, `onStatusChange`, the debounced filter, a dialog closing)
  calls `reload()` directly. An `effect()` reacting to four signals was the first draft, but it
  made behavior harder to reason about and forced tests to flush effects asynchronously for no
  real benefit here — explicit is better than clever for this case.

## Auth

- JWT-only, no refresh token (matches the backend's scope — see its README's trade-offs).
- The token is decoded client-side (`core/auth/jwt.util.ts`, ~15 lines, no dependency) just to
  read `exp` and detect an expired session on app boot or before attaching it to a request.
- **Storage: `sessionStorage`, not `localStorage`.** Still readable by an XSS payload either
  way, but it dies with the tab instead of surviving indefinitely. The properly XSS-resistant
  answer is an httpOnly cookie + refresh token, which needs backend support this take-home
  didn't scope — named explicitly here rather than silently picking the "good enough" option.
- `authInterceptor` attaches the bearer token to every request except `/auth/login` itself.
- `errorInterceptor` normalizes every failed response into one `AppHttpError` shape
  (`{ message, status?, fieldErrors? }`) and force-logs-out on a 401 from anything other than
  the login call.
- `authGuard` protects `/loans`, redirecting to `/login?returnUrl=...`.

## What's implemented beyond the strict "just a table" requirement

The task only asked for a table. Login, create, and payment were added so all four backend
endpoints are actually exercised end-to-end, not just the read path:

- Table with **server-side pagination and filtering** (status, applicant name — debounced).
- **Create loan** and **make payment** dialogs, both with client-side validation that mirrors
  the backend's rules (amount > 0, payment ≤ current balance) — the backend stays the source of
  truth; a rejected request still surfaces its real error message in the dialog.
- Status shown as a colored chip; the "Make payment" action is disabled once a loan is `paid`.
- Snackbar confirmations after create/payment.
- Explicit **loading / error / empty** states for the table, with a retry action on error — not
  just a spinner-or-nothing.

## Testing

48 specs, Karma + Jasmine (kept the scaffold's existing setup rather than migrating to Jest —
not worth the churn for this scope):

- `core/`: `AuthService` (login, logout, session rehydration, expiry handling),
  `authInterceptor`, `errorInterceptor`, `authGuard`.
- `data-access/`: `LoanService` against `HttpTestingController` (verifies URL, method, params,
  body for every call).
- Components: `LoginComponent`, `LoanListComponent` (loading/error/empty states, filtering,
  pagination, dialog wiring), `PaymentDialogComponent`, `CreateLoanDialogComponent`,
  `LoanStatusChipComponent`, `AppComponent` shell.

Run with `npm test` (opens Karma with a real Chrome by default) or
`npm test -- --watch=false --browsers=ChromeHeadless` for a single headless CI-style run.

### Manual verification

The full flow (login → wrong-password error → correct login → table renders seed data → filter
→ create loan → pay it off → status flips to `Paid` and the action disables → logout → guard
re-protects `/loans`) was driven end-to-end with Playwright against both the local dev servers
and the fully dockerized stack. Also checked: no page-level horizontal scroll at a 375px
viewport, with the table itself scrolling internally instead of clipping (see the `min-width` +
`overflow-x: auto` combination in `loan-list.component.scss` — Material's table has no
intrinsic minimum width on its own, so without that it silently squishes columns instead of
scrolling).

## Docker

`frontend/Dockerfile`: multi-stage, `node:20-alpine` build → `nginxinc/nginx-unprivileged` at
runtime (not the standard `nginx` image — that one's master process starts as root to bind
port 80; the unprivileged variant runs entirely as non-root and defaults to port 8080).

`nginx.conf`: SPA fallback (`try_files ... /index.html`, so a hard refresh on `/loans` doesn't
404), long-cache immutable headers for content-hashed build assets, `no-cache` on `index.html`
itself, and the same security headers as the backend. One nginx-specific gotcha worth flagging:
`add_header` does **not** inherit from a `server` block into a `location` block that defines its
own `add_header` — it's fully overridden, not merged. The security headers are repeated in each
location that also sets `Cache-Control` for exactly that reason.

## Trade-offs and what I'd do with more time

- Cookie + refresh-token auth instead of a bearer token in `sessionStorage` (needs backend
  support — see backend README).
- Column sorting (`MatSort`) against the backend.
- A dedicated E2E suite (Playwright) committed to the repo and wired into CI, instead of the
  ad-hoc script used to verify this build manually.
- Zoneless change detection once it's out of developer preview in the Angular version this
  project would track.

## Known, accepted gap

`npm audit` flags `@angular/core` (moderate/high, hydration/XSS-related advisories) at the
pinned `^19.1.0`. The only fix available is a jump to Angular 21 (19 has no patched 19.2.26+),
a two-major-version migration out of scope for this take-home — same call as keeping the
backend on net6: respect the given stack, name the risk explicitly instead of silently
upgrading or silently ignoring it.
