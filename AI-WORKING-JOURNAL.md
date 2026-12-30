# AI Working Journal — Claims Workbench

A running log of how AI (Devin) was directed, challenged, and corrected while building
this project. The journal exists to show *how* AI was used, not whether.

---

## Session log

### 1. Project kickoff
- **Prompted:** "Building a claims workbench for insurance adjusters — caseload
  management, claim details, status workflow, document uploads, repairer messaging.
  Read the full spec, don't miss anything. Backend C#/.NET, frontend Angular, SQL
  Server if it works, runs locally, README with run steps."
- Read the full spec document directly rather than working from a summary; confirmed
  SQL Server 2022 was running locally before committing to it. Node.js was missing —
  installed and verified before scaffolding the frontend.

### 2. Architecture & scope
- **Prompted:** "Keep it focused — this needs to run locally and be demoable, no
  deployment pipeline, no auth unless it's cheap."
- Chose **ASP.NET Core 9 + EF Core + SQL Server** and **Angular 22** (typed contracts,
  enterprise fit). Single API service; auth, concurrency tokens, realtime updates and
  E2E tests deliberately scoped out and documented as known gaps rather than
  half-built.

### 3. Backend build
- Domain model: claim, claimant, policy, adjuster, event (timeline), document,
  repairer message.
- **`ClaimStatusMachine`** encodes the lifecycle as data — allowed transitions in one
  auditable map, terminal states enforced server-side.
- **Reserve amount** as the outstanding-liability metric for `/api/dashboard`.
- Documents: metadata in SQL, bytes on disk — deliberate simplification vs blob
  storage, noted in README.
- **Self-corrections:** a stale `--no-build` run produced `Invalid object name
  'Claims'` (no migration in the loaded assembly); seed amounts initially inflated
  ~1000× (£147M totals) — caught by sanity-checking the dashboard JSON and reseeding
  with realistic values.

### 4. Frontend build
- Angular 22 standalone components + signals + `@if/@for`; lazy-loaded routes;
  `proxy.conf.json` → `http://localhost:5000`.
- **Contract fix:** enums serialized as numbers — added `JsonStringEnumConverter`
  before writing UI types.
- **Self-correction:** `updateClaim` typed as `Partial<ClaimDetail>` rejected
  `assignedAdjusterId`; introduced a proper `UpdateClaimRequest` DTO on both sides —
  the compiler caught a real contract mismatch.

### 5. Review pass — naming, docs & commit identity
- **Prompted:** "Clean up naming before committing — `ProtectYouClaims` looks
  auto-generated. Chubb branding throughout, and commits under my name, not a bot
  identity."
- Renamed DB → `ChubbClaimsWorkbench`, solution → `ChubbClaimsWorkbench.sln`, emails →
  `@chubb.example`, UI brand → "Chubb". Commits authored per-commit with my git
  identity — no global config touched.
- **Prompted:** "Review this feedback — frame stack choices as my own decisions, not
  'the brief suggested'. Verify versions in README match the project files, and
  confirm it runs on a fresh clone."
- Rewrote justifications as decisions with reasoning; added an explicit
  sync-vs-async boundary; documented the LocalDB fallback; verified version
  consistency across csproj/package.json/README.

### 6. Repo structure & remote
- **Prompted:** "Push to my GitHub — private repo, realistic name, frontend/backend in
  separate folders. And the backend folder should be a self-contained .NET solution —
  tests and .sln inside it, not scattered at root."
- Created private repo `chubb-claims-workbench`; verified `git ls-files` (no
  `node_modules`/`bin`/`obj`/`uploads`) before pushing. Restructured to standard .sln
  layout (`ClaimsWorkbench.Api` + `ClaimsWorkbench.Api.Tests` under `backend/`); git
  recorded it as renames, history preserved.

### 7. API usability
- **Prompted:** "Add Swagger UI — I want to explore and test the endpoints from the
  browser without needing the frontend running."
- Added Swashbuckle 9.0.6 (pinned — v11 has a breaking restructure on .NET 9),
  `UseSwagger()/UseSwaggerUI()` in Development, launch profile auto-opens `/swagger`.
- Minor fixes along the way: root endpoint (was 404), killed a stale `dotnet run`
  holding the exe lock during VS builds, set PowerShell `RemoteSigned` for `npm`.

### 8. Data realism — the important iteration
- **Prompted:** "Six markets — are those countries? Names all look foreign, use Indian
  names. And 18 seed claims is too many — trim it."
- Switched to Indian names, Indian city markets, INR, and 10 claims (still covers all
  9 statuses).
- **Prompted:** "I checked how Chubb actually operates — CECI builds the software but
  licensed adjusters in each local market handle claims. Seed data should reflect
  that. And the dashboard is summing INR+GBP+USD+AED+SGD into one number — that's
  wrong, we need a base currency."
- **Override applied:** one adjuster + one claimant per market with local names
  (Mumbai→IN, Zurich→CH, London→UK, New York→US, Dubai→AE, Singapore→SG).
- Added `FxRates` — claims keep local settlement currency; dashboard converts to a
  base reporting currency. Covered by unit tests.
- **Prompted:** "Chubb is HQ'd in Zurich — keep mostly international markets with just
  one Indian city. Dashboard in USD, and mention the Zurich HQ."
- Markets → Mumbai, Zurich, London, New York, Dubai, Singapore; base currency → USD;
  amounts resized per currency; "HQ Zurich" added to UI subtitle and README.
- **Prompted:** "Purge APP-GUIDE.md and TECH-SUMMARY.md from git history — only those
  two files."
- Rewrote history via `git filter-branch --index-filter`, force-pushed, verified zero
  commits contain them. Local copies kept, git-ignored.

### 9. Reflection
- AI accelerated scaffolding and boilerplate; the judgement calls — status machine,
  exposure metric, scope cuts, data realism, FX handling — were made explicitly and
  documented.
- Biggest risks were environmental (missing Node, stale build, file locks, execution
  policy) — resolved by verifying real state, not assuming.
- With more time: authN/Z, optimistic concurrency, SignalR for the repairer thread,
  daily FX feed, E2E tests — in README "known gaps".
