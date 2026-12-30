# AI Working Journal — Claims Workbench Take-Home

A running log of how AI (Devin) was directed, challenged, and corrected during this
assessment. Per the brief, the journal exists to show *how* AI was used, not whether.

---

## Session log

### 1. Brief intake & environment discovery
- **Prompted:** "Review the entire document, don't miss any point" + constraints
  (C#/.NET backend, Angular preferred, SQL if possible, local run, README).
- **Action:** Extracted the .docx (ZIP → `word/document.xml`) to recover the full rubric,
  deliverables, and guiding questions rather than relying on the user's summary.
- **Key catch:** The brief lists an **AI Working Journal as mandatory — missing = automatic
  rejection**. This was not in the user's summary, so it was added to the plan explicitly.
- **Environment findings:** .NET 9 SDK present; SQL Server 2022 running on `localhost`
  (verified via `sqlcmd -E`); **Node.js absent** — installed via winget (v26.15.1).

### 2. Architecture decisions (directed by me, reviewed by user constraints)
- Chose **ASP.NET Core 9 + EF Core + SQL Server** — user explicitly asked "check if we can
  use SQL"; verified a real SQL Server instance was running before committing.
- Chose **Angular 22** per user request; justified in README (typed contracts, enterprise
  fit for insurance).
- Scoped deliberately to fit the 2–3h target / 5h cap: single API service, no auth, no
  deployment pipeline. Documented auth/concurrency/realtime as known gaps rather than
  half-building them.

### 3. Backend implementation
- Domain model derived from the brief's own entity hints: claim, claimant, policy, event,
  document — plus adjuster and repairer messages for the adjuster workflow.
- **`ClaimStatusMachine`** encodes the lifecycle as data (allowed transitions map), so the
  rule set is auditable in one place. Terminal states enforced server-side.
- **Reserve amount** chosen as the outstanding-liability metric for `/api/dashboard` —
  directly answers the brief's "what does the system need to know about outstanding
  liability exposure?" guiding question.
- Documents: metadata in SQL, bytes on disk (`backend/uploads/`) — noted as a deliberate
  simplification vs blob storage.
- **Self-correction during build:** first `dotnet run --no-build` launched a stale
  assembly without the EF migration → `Invalid object name 'Claims'`. Diagnosed from the
  EF log ("No migrations were found in assembly"), rebuilt, re-ran. Lesson logged: never
  trust `--no-build` after scaffolding changes.
- **Self-correction:** seed data initially multiplied amounts by 1000 inconsistently,
  producing £147M "approved" totals. Caught by sanity-checking the dashboard JSON;
  rewrote seed amounts as realistic currency values and dropped the DB to reseed.

### 4. Frontend implementation
- Angular 22 standalone components + signals + new `@if/@for` control flow; lazy-loaded
  routes; `proxy.conf.json` → `http://localhost:5000`.
- **API contract fix:** enums serialized as numbers (`"status":0`) — added
  `JsonStringEnumConverter` so the contract is self-describing strings; regenerated and
  re-verified before writing UI types against them.
- Components: dashboard (KPIs + status/market/type breakdowns), claims list (server-side
  filters + pagination), claim detail (status workflow actions, financials edit,
  document upload/download, repairer message thread, timeline), new-claim intake form.
- **Self-correction:** `updateClaim` typed as `Partial<ClaimDetail>` rejected
  `assignedAdjusterId` at build time; introduced a proper `UpdateClaimRequest` DTO on both
  sides rather than casting — the compiler caught a real contract mismatch.

### 5. Tests
- Added xUnit project (EF Core InMemory) covering the highest-value paths: transition
  legality, terminal-state locks, claim-number generation, filters. 21 tests, all passing.
- Deliberately did **not** test controllers/document IO — service-layer tests give the
  best confidence-per-minute inside the timebox.

### 6. Overrides / challenges applied
- User constraints overrode defaults: Angular (not my usual React pick), SQL Server
  (not SQLite) — both justified in the README as requested.
- Chose **migrations + startup seed** over `EnsureCreated` for a reproducible schema an
  interviewer can inspect.
- Kept git history meaningful (scaffold → domain → API → seed → UI → tests → docs)
  rather than one giant commit.

### 7. Naming review (candidate feedback)
- Candidate flagged that `ProtectYouClaims` (DB) looked auto-generated. Renamed database
  to `ChubbClaimsWorkbench`, adjuster emails to `@chubb.example`, solution file to
  `ChubbClaimsWorkbench.sln`, and UI brand to "Chubb". Kept one README line noting the
  brief's scenario insurer is "ProtectYou Insurance" so the walkthrough narrative stays
  consistent with the assignment text.
- Commits are authored under the candidate's git identity (ajay886671-creator /
  ajay88671@gmail.com) rather than the tool's default bot identity.

### 8. Reflection
- AI accelerated scaffolding and boilerplate dramatically; the judgement calls that
  mattered — status machine design, exposure metric, scope cuts — were made explicitly
  and are documented for the walkthrough.
- Biggest risks were environmental (missing Node, stale build, file locks while the API
  ran) — all resolved by verifying real state instead of assuming.
- If I had more time (the brief's own question): authN/Z, optimistic concurrency,
  SignalR for the repairer thread, and E2E tests — listed in README "known gaps".
