# Chubb — Claims Workbench

A full-stack claims management application for insurance adjusters, built as a take-home
assessment for Chubb CECI (Fullstack Developer — Claims). The scenario follows the brief's
fictitious insurer, "ProtectYou Insurance".

Adjusters use the workbench to manage their caseload: triage incoming claims, review
claimant and policy details, move claims through a governed status lifecycle, upload
documents, and exchange messages with partner repairers — across six markets
(UK, US, Canada, Australia, Germany, Singapore) for both motor and property claims.

---

## Tech stack and justification

| Layer | Choice | Why |
|---|---|---|
| Backend | **ASP.NET Core 9 Web API (C#)** | Required by the brief. First-class EF Core support, minimal API surface for a resource-oriented domain, easy local run. |
| ORM / DB | **Entity Framework Core 9 + SQL Server** | The brief asked "can we use SQL" — yes. Claims are relational (claim → claimant, policy, adjuster, events, documents, messages), so a relational store with ACID guarantees is the right fit for financial data. SQL Server was already available locally via Windows auth; EF migrations give a reproducible schema. |
| Frontend | **Angular 22 (standalone components, signals)** | Chosen per brief suggestion. Justification: (1) TypeScript end-to-end gives a compile-time-checked contract with the .NET API DTOs; (2) Angular is the dominant enterprise framework in insurance/banking frontends, so it mirrors the client's likely production stack; (3) signals + new control flow keep state management explicit and readable for a data-dense adjuster UI. |
| Tests | **xUnit + EF Core InMemory** | Fast, isolated coverage of the domain rules that matter most (status machine, service behaviour). |

**Deliberately not used:** a JS-heavy state library (NgRx) — the app's state is
server-owned and fetched per view, so a store would add complexity without benefit.
AutoMapper — explicit DTO mapping keeps the API contract visible in one place.

---

## Architecture

```
frontend/   Angular SPA (ng serve :4200, proxies /api → :5000)
backend/    ASP.NET Core Web API
            Controllers → ClaimsService → ClaimsDbContext → SQL Server
tests/      xUnit tests for the status machine and claims service
```

### Domain model

- **Claim** — central aggregate: number, type (Motor/Property), status, priority,
  amounts (claimed / reserve / approved), currency, market, loss & report dates.
- **Claimant**, **Policy**, **Adjuster** — referenced entities.
- **ClaimEvent** — append-only timeline (creation, status changes, notes, reassignments).
- **ClaimDocument** — metadata in SQL; file bytes on disk under `backend/uploads/`.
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

Prerequisites: .NET 9 SDK, Node.js 20+, SQL Server (or LocalDB) with Windows auth.

```bash
# 1. Backend — creates DB, applies migrations, seeds demo data, listens on :5000
cd backend
dotnet run

# 2. Frontend — serves on :4200 and proxies /api to the backend
cd ../frontend
npm install   # first time only
npm start
```

Open http://localhost:4200 — dashboard, claims list, claim detail (documents, repairer
messages, timeline), and new-claim intake are all functional against seeded data.

If you use **LocalDB** instead of a full SQL instance, change
`backend/appsettings.json` → `DefaultConnection` to:

```
Server=(localdb)\MSSQLLocalDB;Database=ChubbClaimsWorkbench;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

### Tests

```bash
dotnet test        # from repo root — 21 tests covering the status machine and service layer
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

OpenAPI spec is available at `/openapi/v1.json` when the API runs in Development.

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
