# Chubb — Claims Workbench

A full-stack claims management application for insurance adjusters, built as a take-home
assessment for Chubb CECI (Fullstack Developer — Claims). Chubb is a global insurer
headquartered in Zurich, Switzerland; the scenario follows the brief's fictitious
insurer, "ProtectYou Insurance".

Adjusters use the workbench to manage their caseload: triage incoming claims, review
claimant and policy details, move claims through a governed status lifecycle, upload
documents, and exchange messages with partner repairers — across six markets
(Mumbai, Zurich, London, New York, Dubai, Singapore) for both motor and property claims.
Amounts are stored in each market's local currency (INR/CHF/GBP/USD/AED/SGD);
dashboard totals are normalised to a base reporting currency (USD) via fixed FX
rates (`Services/FxRates.cs` — production would use a daily treasury feed).

---

## Tech stack and justification

| Layer | Choice | Why |
|---|---|---|
| Backend | **ASP.NET Core 9 Web API (C#)** | Mature, well-supported LTS runtime for enterprise APIs; minimal API surface for a resource-oriented domain; first-class ORM and tooling story. |
| ORM / DB | **Entity Framework Core 9 + SQL Server** | Chose a relational store deliberately: claims are inherently relational (claim → claimant, policy, adjuster, events, documents, messages), and financial data benefits from ACID guarantees, constraints and migrations. SQL Server over SQLite because the business scenario implies a real multi-user production database, not an embedded file. EF migrations give the evaluator a reproducible schema. |
| Frontend | **Angular 22 (standalone components, signals)** | Enterprise-grade forms and validation, strict TypeScript contracts that mirror the .NET DTOs end-to-end, and a component model that scales to a dense adjuster UI. Signals provide explicit, readable state without the boilerplate of NgRx — the right weight for a server-owned data model. Angular is also the dominant framework in insurance/banking frontends, so it mirrors the client's likely production stack. |
| Tests | **xUnit + EF Core InMemory** | Fast, isolated coverage of the domain rules that matter most (status machine, service behaviour). |

**Deliberately not used:** a JS-heavy state library (NgRx) — the app's state is
server-owned and fetched per view, so a store would add complexity without benefit.
AutoMapper — explicit DTO mapping keeps the API contract visible in one place.

---

## Architecture

```
frontend/                          Angular SPA (ng serve :4200, proxies /api → :5000)
backend/
  ChubbClaimsWorkbench.sln         Solution: src + tests folders
  ClaimsWorkbench.Api/             ASP.NET Core Web API
    Controllers → ClaimsService → ClaimsDbContext → SQL Server
  ClaimsWorkbench.Api.Tests/       xUnit tests for the status machine and claims service
```

### Domain model

- **Claim** — central aggregate: number, type (Motor/Property), status, priority,
  amounts (claimed / reserve / approved), currency, market, loss & report dates.
- **Claimant**, **Policy**, **Adjuster** — referenced entities.
- **ClaimEvent** — append-only timeline (creation, status changes, notes, reassignments).
- **ClaimDocument** — metadata in SQL; file bytes on disk under
  `backend/ClaimsWorkbench.Api/uploads/` (created at runtime, git-ignored).
- **RepairerMessage** — threaded communication with partner repairers
  (inbound/outbound).

### Status lifecycle (enforced server-side)

```
Reported → UnderReview → Investigation → EstimatePending → Approved → PaymentIssued → Closed
   └── any open state can → Rejected | Withdrawn (terminal)
```

`ClaimStatusMachine` is the single source of truth for legal transitions; the API
rejects illegal moves with `409 Conflict`, and the UI only offers `allowedNextStatuses`
returned by the API — the contract is defined once, on the backend.

### Outstanding liability exposure

`GET /api/dashboard` returns `outstandingLiability` = Σ reserve (falling back to claimed
amount) across all **open** claims, alongside claimed/approved totals, status/market/type
breakdowns, high-priority count and average days open. This is the figure an adjuster
supervisor needs for reserve adequacy reviews.

### Failure handling

- Illegal transitions and updates to terminal claims → `409` with an explanatory message.
- File uploads validated (extension allow-list, 10 MB cap) before touching disk.
- Download of a missing file returns a clean `404` rather than a stack trace.
- Client surfaces API error messages in-banner instead of failing silently.

---

## Running locally

Prerequisites: .NET 9 SDK, Node.js 20+, and SQL Server reachable via Windows auth —
either a running instance on `localhost` (SQL Server / Express / Developer edition) or
LocalDB (installed automatically with Visual Studio and SQL Server Express tools).

```bash
# 1. Backend — creates DB, applies migrations, seeds demo data, listens on :5000
cd backend/ClaimsWorkbench.Api
dotnet run

# 2. Frontend — serves on :4200 and proxies /api to the backend
cd ../../frontend
npm install   # first time only
npm start

# Tests — from backend/ (runs the solution: API + test project)
cd ../backend
dotnet test ChubbClaimsWorkbench.sln
```

On first run the API creates the `ChubbClaimsWorkbench` database, applies all EF Core
migrations and seeds demo data automatically — no manual DB setup is required beyond
having SQL Server reachable.

Open http://localhost:4200 — dashboard, claims list, claim detail (documents, repairer
messages, timeline), and new-claim intake are all functional against seeded data.

**Connection string.** The default in `backend/ClaimsWorkbench.Api/appsettings.json` targets a SQL Server
instance on `localhost` using Windows authentication (no password needed):

```
Server=localhost;Database=ChubbClaimsWorkbench;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

If your machine only has **LocalDB** (common with Visual Studio installs — it auto-starts
on first connection), change `DefaultConnection` to:

```
Server=(localdb)\MSSQLLocalDB;Database=ChubbClaimsWorkbench;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

### Tests

```bash
cd backend
dotnet test ChubbClaimsWorkbench.sln   # 25 tests covering the status machine, service layer and FX conversion
```

---

## API surface

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/dashboard` | Caseload KPIs + outstanding liability |
| GET | `/api/lookups` | Markets, statuses, transitions, adjusters, claimants, policies |
| GET | `/api/claims` | Paged, filterable claim list (`status`, `market`, `type`, `adjusterId`, `search`) |
| GET | `/api/claims/{id}` | Claim detail aggregate (claimant, policy, events, docs, messages, allowed transitions) |
| POST | `/api/claims` | Create claim (+ claimant + policy + assignment) |
| PUT | `/api/claims/{id}` | Update financials, priority, description, assignment |
| POST | `/api/claims/{id}/status` | Governed status transition with optional note |
| POST | `/api/claims/{id}/notes` | Append note to timeline |
| POST | `/api/claims/{id}/documents` | Upload document (multipart) |
| GET | `/api/documents/{id}/download` | Download stored file |
| GET/POST | `/api/claims/{id}/messages` | Repairer message thread |

OpenAPI spec is at `/openapi/v1.json`; an interactive **Swagger UI** is hosted at
`/swagger` (Development only) so every endpoint can be exercised from the browser.

---

## Key design decisions

1. **Status machine on the server, not the client.** The adjuster UI can be bypassed;
   transition rules live in `ClaimStatusMachine` and are enforced in `ClaimsService`,
   with every change written to the claim's event timeline (audit trail).
2. **Reserve amount as the exposure metric.** `ReserveAmount` is the adjuster's current
   best estimate of liability; the dashboard sums it for open claims. Claims in
   `Rejected`/`Withdrawn` carry no reserve.
3. **Files on disk, metadata in SQL.** Storing binaries in SQL bloats backups; the DB
   holds searchable metadata and the filesystem holds bytes — a pragmatic split for a
   local demo (a blob store would be the production answer).
4. **No auth.** Out of scope for the timebox; noted as a gap below.
5. **Pagination + server-side filtering** on the claims list so the UI stays responsive
   as caseloads grow.
6. **Synchronous vs asynchronous boundaries.** Operations an adjuster must see the
   result of immediately — status transitions, note entry, claim creation, reserve
   updates — are synchronous REST calls. Anything that can tolerate delay — FNOL
   ingestion, document OCR/scanning, fraud checks, repairer notifications — belongs in
   an async pipeline (queued jobs); none of those exist yet, which is why they appear
   under "known gaps" rather than being faked synchronously.
7. **Local currency for settlement, base currency for reporting.** Claims store
   amounts in the market's currency (what the claimant is actually paid); the
   dashboard converts reserves/claimed/approved totals to USD using
   `FxRates.ToUsd` so group-level exposure is a single comparable figure. The
   rates are static for the demo — a production system would apply the daily FX
   rate at transaction time and store it on the claim for audit.

## Known gaps / what I'd do next

- **Authentication & authorisation** — adjuster identity is currently implicit;
  production needs JWT/OIDC, role-based access, and per-adjuster caseload scoping.
- **Concurrency** — no optimistic concurrency token on `Claim`; two adjusters editing
  simultaneously could lose updates. EF `RowVersion` is the fix.
- **Real-time updates** — the timeline/messages would benefit from SignalR rather than
  manual refresh.
- **Async work** — FNOL ingestion, document OCR, fraud scoring would be queued jobs
  (e.g., Azure Service Bus / Hangfire), not synchronous requests.
- **Audit hardening** — events are append-only in practice but not DB-enforced;
  temporal tables or an event store would formalise it.
- **E2E tests** — Playwright/Cypress coverage of the critical adjuster flows.
- **i18n** — six markets implies multiple languages; UI strings are currently
  English-only.
