# AI Working Journal — Claims Workbench

A running log of how AI (Devin) was directed, challenged, and corrected while building
this project. The journal exists to show *how* AI was used, not whether.

---

## Session log

### 1. Project intake & environment discovery
- **Prompted:** "I'm building a claims workbench for insurance adjusters — caseload
  management, claim details, status workflow, document uploads, repairer messaging.
  Here's the spec doc — read all of it, don't miss anything. Backend must be C#/.NET,
  frontend Angular, SQL Server if it works, runs locally, README with run steps."
- **Action:** Extracted the .docx (ZIP → `word/document.xml`) to recover the full
  requirements, deliverables, and guiding questions rather than relying on the
  summary.
- **Environment findings:** .NET 9 SDK present; SQL Server 2022 running on `localhost`
  (verified via `sqlcmd -E`); **Node.js absent** — installed via winget (v26.15.1).

### 2. Architecture decisions
- Chose **ASP.NET Core 9 + EF Core + SQL Server** after confirming a real SQL Server
  instance was running — user asked upfront to check SQL viability.
- Chose **Angular 22** per request; justified in README (typed contracts, enterprise
  fit for insurance).
- Scoped deliberately: single API service, no auth, no deployment pipeline.
  Documented auth/concurrency/realtime as known gaps rather than half-building them.

### 3. Backend implementation
- Domain model: claim, claimant, policy, adjuster, event (timeline), document,
  repairer message — covering the adjuster workflow end to end.
- **`ClaimStatusMachine`** encodes the lifecycle as data (allowed transitions map), so
  the rule set is auditable in one place. Terminal states enforced server-side.
- **Reserve amount** as the outstanding-liability metric for `/api/dashboard` — the
  figure the business uses to understand total exposure before settlement.
- Documents: metadata in SQL, bytes on disk — deliberate simplification vs blob
  storage, noted in README.
- **Self-correction during build:** first `dotnet run --no-build` launched a stale
  assembly without the EF migration → `Invalid object name 'Claims'`. Diagnosed from
  the EF log ("No migrations were found in assembly"), rebuilt, re-ran. Lesson logged:
  never trust `--no-build` after scaffolding changes.
- **Self-correction:** seed data initially multiplied amounts by 1000 inconsistently,
  producing £147M "approved" totals. Caught by sanity-checking the dashboard JSON;
  rewrote seed amounts as realistic currency values and dropped the DB to reseed.

### 4. Frontend implementation
- Angular 22 standalone components + signals + `@if/@for` control flow; lazy-loaded
  routes; `proxy.conf.json` → `http://localhost:5000`.
- **API contract fix:** enums serialized as numbers (`"status":0`) — added
  `JsonStringEnumConverter` so the contract is self-describing strings; regenerated
  and re-verified before writing UI types against them.
- Components: dashboard (KPIs + breakdowns), claims list (server-side filters +
  pagination), claim detail (status actions, financials edit, document upload/download,
  repairer thread, timeline), new-claim intake form.
- **Self-correction:** `updateClaim` typed as `Partial<ClaimDetail>` rejected
  `assignedAdjusterId` at build time; introduced a proper `UpdateClaimRequest` DTO on
  both sides rather than casting — the compiler caught a real contract mismatch.

### 5. Tests, README & journal
- Added xUnit project (EF Core InMemory) covering the highest-value paths: transition
  legality, terminal-state locks, claim-number generation, filters.
- Deliberately did **not** test controllers/document IO — service-layer tests give the
  best confidence-per-minute.
- Wrote README (run instructions, stack justifications, design decisions, known gaps)
  and this journal.

### 6. Review pass — naming, docs & identity
- **Prompted:** "Before committing, clean up the naming — `ProtectYouClaims` as a DB
  name looks auto-generated. Use Chubb branding throughout, and make sure commits show
  my name and email, not a bot identity."
- Renamed database → `ChubbClaimsWorkbench`, solution → `ChubbClaimsWorkbench.sln`,
  adjuster emails → `@chubb.example`, UI brand → "Chubb". Kept one README line noting
  the scenario insurer is "ProtectYou Insurance" for narrative consistency.
- Commits authored under my git identity via per-commit flags — no global config
  changed.
- **Prompted:** "Go through this review feedback — stack choices should be framed as
  my own decisions, not 'the brief suggested'. Verify the versions in README match the
  actual project files, and make sure the app runs on a fresh clone."
- Rewrote stack justifications as decisions with reasoning, added an explicit
  sync-vs-async boundary decision, and documented the LocalDB fallback connection
  string. Verified `net9.0` ↔ "ASP.NET Core 9" and `@angular/core ^22` ↔ "Angular 22"
  consistency across csproj/package.json/README.

### 7. Repo structure & push
- **Prompted:** "Push this to my GitHub — private repo, realistic name, frontend and
  backend in separate folders, normal branch name."
- Created private repo `chubb-claims-workbench` via GitHub API. Verified `git
  ls-files` before pushing: no `node_modules`, `bin/`, `obj/`, or `uploads/` tracked.
- **Prompted:** "The tests folder sitting outside backend and the .sln at root looks
  messy — the backend folder should be self-contained like a normal .NET solution."
- Restructured to standard .sln layout: `backend/ChubbClaimsWorkbench.sln` with
  `ClaimsWorkbench.Api` + `ClaimsWorkbench.Api.Tests` as src/tests projects;
  `frontend/` untouched. Git tracked everything as renames — history preserved.

### 8. Local-run fixes
- **Prompted:** "Building from Visual Studio fails — the exe is locked by a running
  ClaimsWorkbench.Api process. And IIS Express shows a 404 on its port."
- Root cause: a background `dotnet run` held the exe lock; the IIS Express profile
  uses a different port than the Angular proxy expects, and the API has no page at
  `/`. Killed the stray process; added a root endpoint returning service info + docs
  link.
- **Prompted:** "Let's add Swagger UI so the API can be explored from the browser —
  that'll make demos and debugging much easier."
- Added Swashbuckle.AspNetCore 9.0.6 (v11 has a breaking restructure — pinned the
  stable line for .NET 9), `UseSwagger()/UseSwaggerUI()` in Development, and set the
  `http` launch profile to auto-open `/swagger`. Verified all endpoints live.
- **Prompted:** "`npm start` fails with 'running scripts is disabled' — fix the
  PowerShell execution policy for my user."
- Set execution policy to `RemoteSigned` for the user account; noted `npm.cmd start`
  as the policy-proof alternative.

### 9. Data realism iterations
- **Prompted:** "Six markets — does that mean countries? The names all look foreign,
  can we use Indian names? And 18 claims feels like too much seed data — trim it
  down."
- Interpreted "markets" as regions; switched to Indian names, Indian city markets,
  INR currency, and 10 claims (still covers all 9 statuses).
- **Prompted:** "Use the Chubb logo I put in `frontend/public/` as the favicon —
  replace the default Angular icon."
- Wired `favicon.jpeg` via `index.html`; removed stray icon files.
- **Prompted:** "I looked into how Chubb actually operates — CECI India builds the
  software, but licensed adjusters in each local market handle the claims. Our seed
  data should reflect that. Also the dashboard sums INR+GBP+USD+AED+SGD into one
  number — that's wrong, we need a base currency."
- **Override applied:** one adjuster + one claimant per market with local names
  (London→UK, New York→US, Dubai→UAE, Singapore→SG, Zurich→CH, Mumbai→IN).
- Added `FxRates` (static demo rates → USD base) so dashboard totals are comparable;
  claims keep local settlement currency. Added unit tests.
- **Prompted:** "Chubb is a global insurer HQ'd in Zurich — keep mostly foreign
  markets with just one Indian city. Dashboard should report in USD, and mention the
  Zurich HQ somewhere."
- Replaced Pune with Zurich (CHF); resized amounts per currency; base currency → USD;
  added "HQ Zurich" to the dashboard subtitle and README.
- **Prompted:** "Remove APP-GUIDE.md and TECH-SUMMARY.md from the git history
  completely — just those two files, keep everything else."
- Rewrote history with `git filter-branch --index-filter`, force-pushed, verified
  zero commits contain either file. Local copies kept on disk, git-ignored.

### 10. Reflection
- AI accelerated scaffolding and boilerplate dramatically; the judgement calls that
  mattered — status machine design, exposure metric, scope cuts, data realism — were
  made explicitly and are documented for walkthrough.
- Biggest risks were environmental (missing Node, stale build, file locks while the
  API ran, PowerShell execution policy) — all resolved by verifying real state instead
  of assuming.
- With more time: authN/Z, optimistic concurrency, SignalR for the repairer thread,
  daily FX feed integration, and E2E tests — listed in README "known gaps".
