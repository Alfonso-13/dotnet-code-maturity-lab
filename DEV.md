# .NET Code Maturity Lab technical guide

This document is the technical authority for the repository. It describes the architecture, runtime profiles, configuration, routes, persistence, localization, progress model, AI boundary, verification, and GitHub Pages deployment.

<details>
<summary><strong>Resumen técnico en español</strong></summary>

El repositorio mantiene una sola experiencia educativa y dos hosts delgados. La aplicación ASP.NET Core registra SQLite y endpoints reales; el host estático de GitHub Pages registra memoria temporal y publica los mismos componentes como Blazor WebAssembly. Las diferencias se seleccionan en la composición de dependencias, no duplicando las páginas o reglas del laboratorio.

`README.md` presenta el proyecto para revisión de portafolio. Este archivo concentra las decisiones y comandos de desarrollo.

</details>

## Architecture

```mermaid
flowchart LR
  Browser[Browser · shared Blazor UI] --> Server[ASP.NET Core host]
  Server --> API[Minimal API]
  API --> Flow[CreateOrderFlow]
  Flow --> Service[CreateOrderService]
  Flow --> Idempotency[OrderIdempotencyService]
  Service --> Store[IOrderStore]
  Idempotency --> SQLite
  Store --> SQLite[(EF Core · SQLite)]
```

```mermaid
flowchart LR
  Shared[Shared Components + Features] --> ServerHost[ASP.NET Core server host]
  Shared --> PagesHost[Thin WebAssembly host]
  ServerHost --> ServerProfile[LabHostingProfile.Server]
  PagesHost --> DemoProfile[LabHostingProfile.GitHubPages]
  ServerProfile --> SQLiteStore[SqliteOrderStore]
  DemoProfile --> MemoryStore[InMemoryOrderStore]
```

The two project files exist because ASP.NET Core interactive server rendering and a static WebAssembly artifact use different SDKs and startup models. They do not represent two independently maintained applications:

- `DotnetCodeMaturityLab.csproj` owns the server host, Minimal API, EF Core, and SQLite.
- `GitHubPages/DotnetCodeMaturityLab.GitHubPages.csproj` is a thin static host. It links the shared components, learning content, styles, images, domain service, and contracts from the repository root.
- `LabHostingProfile` describes visible runtime capabilities.
- `IOrderStore` selects durable SQLite persistence or browser-session memory through dependency injection.
- `IOrderLabTransport` sends a real loopback HTTP request from the server laboratory or runs the shared domain service in the clearly labeled Pages simulation. `LoopbackOrderHttpClient` rejects nonlocal origins and automatic redirects.
- `IAiOrderSuggestionService` keeps the AI boundary replaceable; the server selects deterministic simulation or Gemini from configuration. Pages always registers simulation.

Do not add runtime checks throughout the UI when a difference can be represented by one profile or dependency registration.

## Runtime configuration

### ASP.NET Core profile

`Program.cs` configures the host and maps the Minimal API endpoints. `ServerServiceRegistration` composes the SQLite store, `CreateOrderFlow`, ordinary and idempotent creation services, the configured AI adapter, and `LabHostingProfile.Server`.

`appsettings.json` contains the local connection string:

```json
{
  "ConnectionStrings": {
    "Orders": "Data Source=App_Data/orders.db"
  }
}
```

The startup code resolves a relative SQLite data source against the application content root, stores data-protection keys under `App_Data/keys`, and creates the educational database when it does not exist.

AI defaults to `AI:Provider=Simulated`. To use Gemini locally, set `AI__Provider=Gemini` and `AI__ApiKey` in the server process environment, then start the local host. `AI__Model` is optional and defaults to `gemini-2.5-flash`. Never add a key to `appsettings.json`, a URL, the Pages project, or source control. The adapter sends only the customer note, accepts a constrained JSON category and short summary, times out after ten seconds, and returns a reviewed fallback on provider failure. The UI labels the active mode. A visitor cannot enter a key in Pages because Pages has no server-side secret boundary.

### GitHub Pages profile

`GitHubPages/Program.cs` registers the shared root app and pages, `InMemoryOrderStore`, the same domain service and deterministic AI provider, and `LabHostingProfile.GitHubPages`.

GitHub Pages cannot execute .NET server endpoints or SQLite. The UI therefore labels its request and persistence flow as a simulation and never claims to contact an external AI provider.

## Commands

Run the server application:

```powershell
./start-local.ps1
```

Equivalent SDK command:

```powershell
dotnet run --project DotnetCodeMaturityLab.csproj
```

The local HTTP-only launcher does not enable HTTPS redirection because it has no HTTPS endpoint. The `https` launch profile opts in to redirection, and non-Development environments enable it by default. Set `HttpsRedirection__Enabled=true` only when the host also exposes an HTTPS endpoint.

Run the static host locally:

```powershell
dotnet run --project GitHubPages/DotnetCodeMaturityLab.GitHubPages.csproj
```

Restore, build, and test:

```powershell
dotnet restore DotnetCodeMaturityLab.slnx
dotnet build DotnetCodeMaturityLab.slnx -c Release --no-restore
dotnet test tests/DotnetCodeMaturityLab.Tests/DotnetCodeMaturityLab.Tests.csproj -c Release --no-restore
```

Build the validated Pages artifact:

```powershell
./build-github-pages.ps1
```

The script publishes into `artifacts/github-pages.staging`, verifies the required static files and deep-route fallback, injects the repository base path, and replaces `artifacts/github-pages` only after validation succeeds.

## Routes and GitHub Pages deep links

`Features/Navigation/AppRoutes.cs` is the canonical route source. Generated links intentionally omit a leading slash so Blazor preserves the configured repository base path.

Public lesson routes are English-first, for example:

```text
learn/junior/csharp-fundamentals
learn/junior/methods-and-classes
learn/junior/ai-and-llms
```

The curriculum still uses stable internal slugs inherited from the original Spanish content. `AppRoutes` maps between internal identifiers and public canonical paths so route concerns do not leak into lesson data.

GitHub Pages serves `404.html` before Blazor can handle a direct deep link. The fallback encodes the requested route into the query string and redirects to the repository root; the startup page restores the original route before the router initializes.

When adding a route:

1. Add or update the canonical value in `AppRoutes`.
2. Use `AppRoutes` from components instead of hard-coded absolute paths.
3. Extend route contract tests for canonical and supported legacy paths.
4. Verify direct navigation and browser refresh in the Pages artifact.

## Localization

English is the default language. `AppLanguageState` owns the current language and shared interface labels. Page-specific copy uses one component and one content model with English and Spanish values.

The browser stores the language under `dotnet-code-maturity-lab-language`. `wwwroot/lab-progress.js` also updates the document `lang` attribute. New visible copy must provide both languages and must not introduce a second language-specific route tree.

## Page title scale

Every screen has one semantic `h1` and selects a shared role from `wwwroot/app.css`: `page-title--overview` for Home, catalogs, roadmap, history, ecosystem, glossary, and empty states; `page-title--task` for laboratory and interview introductions; `page-title--workspace` for the lesson player. The three size tokens are defined in one place (`--title-overview`, `--title-task`, `--title-workspace`) with mobile and short-viewport values. Desktop maxima are 60, 48, and 38 px; mobile values at 390 px are 32, 28, and 24 px. Keep page-specific CSS for width, layout, and spacing, but do not add a separate H1 size override when introducing a new screen.

## Stylesheet organization

`wwwroot/app.css` owns tokens, typography, the application shell, shared navigation, and shared controls. Feature styles live in `wwwroot/styles/`: Home and its learning path in `home.css`; the maturity map in `roadmap.css`; the lesson workspace in `learning-player.css`; laboratory cards and evidence panels in `shared-learning.css`; the Cloud Simulator in `azure.css`; the remaining pages in their named files. `motion.css` owns shared entry animations. Keep breakpoint rules beside their feature rules; `interview-responsive.css` is reserved for interview breakpoints. The server and GitHub Pages hosts load these files in the same documented cascade order; `StylesheetAssetContractTests` checks that order and every file's presence. Avoid creating page-specific H1 sizes or duplicating shared controls. When moving a CSS rule to `styles/`, update its relative `url(...)` paths to point back to `../images/`.

The course sidebar uses its own readable secondary-text color; do not change the global `--muted` token to repair contrast in one component. The footer stays at the bottom of the desktop shell and becomes static below 760 px. Below 520 px, the top bar keeps the project name on one line and shows an accessible icon-only GitHub link. Code-pane headers wrap long filenames and labels instead of clipping them; preserve keyboard focus and the full text when changing their layout.

The Pages publishing script reads stylesheet links from the static host and gives each file its own content hash query. When adding a stylesheet, add its link in both host documents and let the existing `wwwroot/styles/*.css` item include it in the static build.

## Learning content and progress

- `LearningContracts` contains neutral records such as `LessonCodePane`, `LessonPerspective`, `ModuleLesson`, and `InterviewQuestion`. Shared rendering must depend on these contracts, never on types named after a seniority level.
- `LearningLevelCatalog` is the bilingual source of truth for level order, availability, module maps, goals, and laboratory metadata.
- `LearningContentCatalog`, `InterviewContentCatalog`, and `LaboratoryContentCatalog` resolve a level-specific provider behind the shared course, interview, and laboratory pages.
- `JuniorCurriculum`, `JuniorLessonCatalog`, `JuniorModuleMetadataCatalog`, and `JuniorInterviewCatalog` remain intentionally level-specific because they own Junior content rather than reusable presentation. `JuniorLessonCatalog` registers each bilingual pair once; `JuniorLessonCatalog.<Topic>.cs` keeps both languages and their code examples together per module.
- `JuniorLaboratory` is the executable Junior capstone selected by the neutral laboratory catalog. `MiddleLaboratory` composes focused code, decision, evidence, journey, and checklist components; its HTTP and AI work remains in services, and `MiddleLabCodeExamples` owns only illustrative snippets.

Progress is stored in browser `localStorage` under the `LearningProgress` versioned contract. Entries are namespaced by level (for example, `junior:fundamentos-csharp` and `middle:solid`) so catalogs cannot overwrite one another. Version 4 migrates existing unqualified Junior entries in place while retaining the original storage key. The current model distinguishes:

- `viewed`: the learner opened the content;
- `reviewed`: the learner reached the final perspective;
- `completed`: the learner explicitly confirmed the module after reviewing its fifth perspective.

Capstone completion is separate: the Junior laboratory records completion only after one successful request and one controlled validation failure provide observable evidence.

When the progress contract changes, preserve user history and document why a migration upgrades or downgrades a state.

### Adding a maturity level

1. Register its bilingual module map in `LearningLevelCatalog` while leaving `IsAvailable` false.
2. Add its curriculum, lesson, metadata, and interview catalogs using the neutral contracts.
3. Register providers in `LearningContentCatalog`, `InterviewContentCatalog`, and `LaboratoryContentCatalog`.
4. Add its internal-to-canonical module slugs to `AppRoutes` and use `LearnModule(level, slug)` from UI code.
5. Run shared content, route, progress migration, responsive, server-host, and GitHub Pages checks.
6. Mark the level available only after its learning path, interview, and capstone are complete.

Middle is registered as an available level with ten bilingual modules, 50 lesson perspectives per language, fourteen interview decisions, and one capstone laboratory. The local capstone calls the running order API and reads a saved SQLite order back through HTTP; it then exercises the configured AI adapter. An additional, explicitly simulated timeout demonstrates the reviewed fallback without calling the provider or changing a saved order. Pages runs the same order-domain rules against browser memory and labels that path as simulation. JWT policy remains a design example. Separate Senior work now implements migration, idempotency, and revision-conflict behavior in the local API; the Middle laboratory does not exercise those endpoints.

The approved visual hierarchy is invariant across Junior, Middle, and Senior. Seniority is communicated by module content, engineering decisions, interview depth, and laboratory behavior—not by duplicating or redesigning the player.

The Junior async lesson now contrasts an I/O wait with CPU calculation; `await` does not make CPU work faster, and `Task.Run` per ASP.NET Core request is not a throughput fix. Middle EF Core compares eager loading with lazy loading and projection. Its related-entity examples are design examples: the running local order schema does not configure lazy-loading proxies or a `Lines` navigation. Senior runtime demonstrates `Span<T>` for a synchronous buffer view, `Memory<T>` for an asynchronous buffer lease, and an allocation probe that motivates LOH profiling. These memory examples are also design examples, not optimizations applied to the current order API. The allocation count alone does not identify LOH objects or prove GC latency. This distinction follows [ASP.NET Core performance guidance](https://learn.microsoft.com/aspnet/core/fundamentals/best-practices), [EF Core related-data guidance](https://learn.microsoft.com/ef/core/querying/related-data/), [.NET memory-view usage guidance](https://learn.microsoft.com/dotnet/standard/memory-and-spans/memory-t-usage-guidelines), and [LOH guidance](https://learn.microsoft.com/dotnet/standard/garbage-collection/large-object-heap).

## Order API and persistence

The server maps:

```text
POST /api/orders
GET  /api/orders
GET  /api/orders/{id:guid}
PATCH /api/orders/{id:guid}/quantity
GET  /api/operations/outbox  (JWT and scope required)
```

`OrderEndpoints` validates the optional `Idempotency-Key` header shape and translates application outcomes into HTTP responses. `CreateOrderFlow` chooses ordinary creation through `CreateOrderService` or durable replay through `OrderIdempotencyService`; it validates the request before the idempotent service computes a fingerprint and opens a transaction. `SqliteOrderStore` creates a short-lived `OrderDbContext` per operation and uses no-tracking reads. The protected operations read is separate from the open educational order routes.

The laboratory verifies observable behavior rather than private methods:

- a valid request produces an identifier, subtotal, and stored order;
- an invalid request produces validation errors and does not change persistence;
- deliberate delays expose each educational stage; they do not represent actual network latency.

## AI boundary

The Junior AI module demonstrates a replaceable integration boundary. It calls a live provider only when the local server is configured for Gemini.

`SimulatedAiOrderSuggestionService` is deterministic so tests and the Pages demo can reproduce minimum-context input, a constrained category allowlist, validation and fallback, rejection of instructions that attempt to override the application contract, and mandatory human review.

In simulated mode, no note is sent outside the process. With Gemini configured, the note is sent from the server to the provider. The key stays server-side; output is validated, fallback is deterministic, and review remains mandatory. This educational adapter is not a production AI gateway: operational budgets, rate limits, privacy rules, and managed secret storage remain future work.

### Tooling decision for the current learning outcome

The current use case makes one constrained classification/suggestion call. It already has an application-owned `IAiOrderSuggestionService`, an allowlisted result contract, a Gemini adapter, and a deterministic Pages adapter. Based on the current [.NET AI ecosystem guidance](https://learn.microsoft.com/dotnet/ai/dotnet-ai-ecosystem), adding an orchestration framework would not improve this observable contract. No new AI package is required for the Junior or Middle release.

| Candidate | Fit now | Revisit when |
| --- | --- | --- |
| `Microsoft.Extensions.AI` | Useful provider-neutral `IChatClient` and embedding abstractions, but this single adapter already has a narrow application contract. | A second real provider or reusable AI middleware makes an adapter migration valuable. |
| Semantic Kernel / Microsoft Agent Framework | No multistep agent or tool workflow exists here. The current Microsoft guidance positions Agent Framework for multistep orchestration. | A measurable workflow needs planning, tools, or handoffs. |
| Microsoft Foundry | Managed model selection, evaluation, and governance are outside this local/Pages exercise. | A hosted operational profile needs managed controls. |
| OpenAI-compatible or local model | Plausible additional adapters behind the same interface; neither is configured or claimed today. | A concrete provider portability or offline requirement is defined and tested. |
| Embeddings, vector search, RAG | The order note is short and no document corpus needs retrieval. RAG would add ingestion, indexing, access-control, evaluation, and cost decisions without improving this case. | A sourced knowledge-base task needs retrieval; see the [Microsoft RAG overview](https://learn.microsoft.com/dotnet/ai/conceptual/rag). |

The Middle laboratory's fault button is an explicitly simulated provider timeout. It shows the fallback and review requirement without contacting Gemini or changing the SQLite order. Unit tests separately exercise a fake provider, adapter timeout, and caller cancellation. This distinction prevents a demo from being mistaken for a live outage test.

### Educational versus running API boundaries

JWT validation, claims, authorization policies, and 401/403 remain lesson and interview examples in Middle. Senior now adds a distinct running operation at `GET /api/operations/outbox`, protected by JWT bearer authentication and the `orders.operations.read` scope. The open order-creation laboratory is unchanged. The endpoint returns aggregate counts only, never order details or credentials. Its fixed-window rate limit is eight authorized requests per minute **per server process**, not a distributed abuse-control guarantee.

The Senior interview material also includes design-only examples for request-timing middleware, an event subscription that retains an observer, and REST/gRPC/broker communication choices. They are not installed integrations or measured production incidents. JWT validation here does not implement an OAuth 2.0 authorization flow or token issuer; the local Outbox retry is not a Polly policy. GC/LOH allocation examples motivate heap profiling but do not prove a memory leak in the running order service. `TODO.md` maps the complete ten-question interview reference to implemented evidence and these limits; Clean Architecture, Repository, and CQRS remain topics for the separate Architecture stage.

For local JWT practice, use the .NET SDK's `dotnet user-jwts create --scope orders.operations.read --project DotnetCodeMaturityLab.csproj` while running the Development profile. The tool stores the signing key in user secrets and may update local authentication configuration; inspect `appsettings.json` before committing unrelated changes. Send the issued token as `Authorization: Bearer <token>`. A token without this scope demonstrates 403; no token demonstrates 401. Do not copy a generated token or signing key into this repository. [Microsoft's Minimal API guidance](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/security?view=aspnetcore-10.0) documents the development tool and policy flow. The automated HTTP tests use an isolated test signing key instead of a developer token.

The local SQLite database now uses five reviewed migrations. [EF Core documents](https://learn.microsoft.com/ef/core/managing-schemas/ensure-created) that `EnsureCreated` and migrations do not work well together. `OrderDatabaseInitializer` detects the old `Orders` table without migration history, validates its columns, writes a one-time SQLite backup, records the initial schema migration, and applies later migrations. A mismatched legacy schema fails startup without modifying the database. The baseline migration ID is deliberately pinned to the generated migration; never rename or regenerate that migration after release.

Migration tooling is pinned in `dotnet-tools.json` to the same EF Core version as the runtime package. For a later schema change, run `dotnet tool restore`, then `dotnet ef migrations add <Name> --output-dir Features/Orders/Migrations --project DotnetCodeMaturityLab.csproj --startup-project DotnetCodeMaturityLab.csproj`. Review the generated SQL and verify both fresh and legacy database paths before merging. Local learners should retain their `App_Data/orders.db` and its pre-migration backup; do not reset the database as an upgrade shortcut.

The Senior-stage API exercises currently available in the local server are:

- `POST /api/orders` with optional `Idempotency-Key` (1–128 printable ASCII characters). A same-key, same-payload retry returns the original 201 response and `Idempotency-Replayed: true`; a changed payload returns 409. A SQLite transaction commits the order and key together. Keys have no expiry yet and are scoped to this one educational database, so this is not a production retention policy.
- `PATCH /api/orders/{id}/quantity` with `{ "quantity": 2, "expectedRevision": 1 }`. One conditional SQL update advances the revision; a stale revision returns 409 without overwriting the winner. The endpoint is an intentionally open local exercise, not a secured public mutation API.
- `OrderTelemetry` emits `orders.operations` and `orders.operation.duration` with bounded operation/outcome tags plus ActivitySource spans. No product code, request body, AI key, or customer text is recorded. The repository does not yet configure an exporter or claim distributed tracing.
- An order and its `OrderOutbox` entry are saved together. `OrderOutboxProcessor` handles at most 50 pending entries per pass; failed attempts wait 5 then 10 seconds, and a third failure marks the entry for manual review. The default sink writes a unique SQLite `OrderDeliveryReceipt`, so repeating the local handoff does not duplicate that receipt even if acknowledgement failed. `OrderOutbox:WorkerEnabled=true` starts an optional five-second background pump; it is off by default so the capstone can trigger controlled recovery. This is a local durable handoff demonstration, **not** email delivery, a broker, or exactly-once transport. A multi-instance worker would need a claim/lease mechanism before production use.

GitHub Pages executes none of these HTTP/SQLite behaviors. Its Senior capstone uses browser memory and labels each result as a simulation. The server capstone calls the running API and reads SQLite state; its injected local delivery failure is scoped to the exercise. Middle and Senior evidence services emit bilingual `LabTraceEvent` checkpoints through an awaited callback after each operation; the shared console shows the newest entry first without inventing intermediate results. The journey panels derive completed stages from evidence results and their animated connectors remain visual explanations, not live traces or another verification layer. The cards show short outcome summaries. Neither profile claims a broker, remote notification, or Azure deployment.

For one reproducible local behavior and timing sample, run `pwsh -NoProfile -File ./measure-senior-local.ps1` and read [the Senior HTTP/SQLite evidence](docs/evidence/senior-local-http-sqlite.md). The script uses an isolated database and verifies idempotent replay, revision conflict, and persisted readback. Its sequential localhost timings are diagnostic, not a production performance claim.

For a small controlled concurrency comparison, run `pwsh -NoProfile -File ./measure-senior-load.ps1 -Requests 20 -ConcurrentWorkers 4` and read [the two observed runs](docs/evidence/senior-local-load.md). The script starts one local host with an isolated SQLite database and invokes `tools/SeniorLoadProbe`. It warms the host, then compares one and four client workers, verifying creation, idempotent replay, and persisted readback. p50/p95 are client-observed nearest-rank values; throughput counts verified three-request scenarios. The phases share one process and always run sequential first. This diagnostic does not isolate the cause of tail latency or establish a safe replica count. The [Azure design guide](docs/azure-and-scale.md) records the candidate service map and the evidence required before a real deployment.

`Features/Azure/CloudSimulationEngine.cs` is a deterministic model, not a remote adapter. Its structured steps change the SVG topology, resource inspector, log, and teaching metrics in one advance. The API instance count and p95 values are simulated, never measured Azure data. `CloudTopology.cs` holds resource and connector geometry, including the direct client-to-API path after Entra issues a token. `Components/Pages/CloudSimulator.razor` owns playback and responsive panels; `wwwroot/azure-canvas.js` only handles pan, zoom, fit, and fullscreen. Keep new scenarios in the engine and test their paths and state transitions. The selected Microsoft service icons in `wwwroot/images/azure-official/` are unmodified extracts from the official [Azure](https://learn.microsoft.com/en-us/azure/architecture/icons/) and [Microsoft Entra](https://learn.microsoft.com/en-us/entra/architecture/architecture-icons) architecture icon packages, used solely in this architectural diagram; generic client and project-owned worker symbols are not Microsoft product icons.

## Automated verification

The concise [verification matrix](docs/QA.md) maps HTTP and UI scenarios to tests, while [`orders.http`](orders.http) provides credential-free local requests. Keep their expected statuses aligned with endpoint and test changes. The public Pages laboratory demonstrates the same decisions in browser memory; it cannot validate the server's persistence or authorization.

The test project covers Junior, Middle, and Senior catalogs: 33 lesson routes, 165 perspectives per language, 51 bilingual interview decisions, three laboratory contracts, code formatting and curriculum contracts, order rules, SQLite persistence, local migration, HTTP integration behavior, protected JWT operations, outbox recovery, AI output/fallback, cancellation, and Pages routing contracts. Middle JWT policy remains illustrative; the separate Senior operations endpoint enforces JWT and scope.

Run:

```powershell
dotnet test tests/DotnetCodeMaturityLab.Tests/DotnetCodeMaturityLab.Tests.csproj -c Release
```

### VSTest host troubleshooting

If `vstest.console` cannot connect to `testhost` before its timeout, the run is **aborted**, not successful. Do not report it as green.

Capture diagnostic output before changing code:

```powershell
dotnet test tests/DotnetCodeMaturityLab.Tests/DotnetCodeMaturityLab.Tests.csproj -c Release --diag artifacts/vstest.log
```

Check for orphaned `dotnet`, `testhost`, or `vstest.console` processes from an earlier aborted run and confirm the installed .NET 10 SDK with `dotnet --info`. `VSTEST_CONNECTION_TIMEOUT` may extend startup time, but it is not a substitute for diagnosing a host that never connects. The GitHub Actions test job remains the release gate for Pages deployment.

## GitHub Pages deployment

`.github/workflows/deploy-pages.yml` runs on pushes to `main` and manual dispatches from `main`. It restores the solution, runs the Release test suite, builds and validates the static artifact, uploads `artifacts/github-pages/wwwroot`, and deploys to the `github-pages` environment.

Repository settings must use **Settings → Pages → Source: GitHub Actions**. Editable source remains in `main`; generated deployment output is not a development branch.

### SEO and social preview contract

`Features/Seo/SiteSeo.cs` is the semantic source of truth for the public title, description, canonical URL, and social image used by the server host. The static Pages document repeats those literal values because crawlers and link unfurlers do not execute Blazor; automated contract tests keep both hosts aligned.

The public preview is `wwwroot/images/dotnet-code-maturity-lab-social.jpg` at 1200 × 630 pixels. `robots.txt`, `sitemap.xml`, and `site.webmanifest` are shared assets and must be linked into the static host project. `build-github-pages.ps1` rejects an artifact if any required discovery file or large social-card metadata is missing.

## Code documentation standard

Comments are required when code contains behavior a reviewer cannot safely infer from syntax alone. Prefer comments that explain intent, constraints, compatibility, or a non-obvious state transition.

Document public safety boundaries, progress migrations, compatibility mappings, simulated timing, Pages route recovery, browser observers and throttling, and deployment safeguards. Do not narrate straightforward validation, property assignment, or standard framework calls. Update a comment when the protected decision changes.

## Laboratory workspace

`Components/Orders/LabWorkspace.razor` owns the four exercise views: Junior order, Junior AI, Middle, and Senior. It keeps the journey above a scrollable exercise pane, the execution log beside it on desktop, and verification below. `LabTraceConsole.razor` displays timestamped checkpoints in chronological order; filter, copy, clear, collapse, and width controls affect presentation only. Clearing the view does not erase evidence or browser progress. At tablet and mobile sizes the panels stack and the page may scroll.

Middle and Senior receive checkpoints from the existing evidence services. Junior records the selected transport request, returned HTTP or simulated result, and verified readback; Junior AI records the provider or deterministic simulation and fallback result. Source labels must match the operation: a Pages result is never proof of HTTP, SQLite, or a live provider. The UI timing and journey highlights remain teaching aids, not traces of internals. Keep future execution messages at the boundary where the result is actually known.

## Repository structure

```text
Components/              Shared layout, learning pages, interview, and laboratory UI
Features/AI/             Replaceable AI contract and deterministic Junior provider
Features/Configuration/  Public site identity and links
Features/Learning/       Shared contracts and registries plus level-specific bilingual catalogs
Features/Localization/   Language state and localized values
Features/Navigation/     Canonical route generation and compatibility mapping
Features/Orders/         Domain, service, stores, EF Core, and Minimal API endpoints
GitHubPages/             Thin static WebAssembly host and deep-link fallback
tests/                   Unit, content, route, persistence, AI, and HTTP integration tests
docs/references/         Owner-supplied planning references; not implementation authority
wwwroot/                 Shared styles, scripts, images, and browser storage adapters
```

## Scope and security boundaries

This is an educational portfolio repository. The local server is not presented as a production deployment. Before exposing equivalent functionality publicly, add authentication and authorization, managed secrets, exported observability, abuse and budget controls, a privacy policy, and operational ownership. The local migration path is deliberately scoped to one SQLite database and does not prove a multi-instance rollout.

Junior, Middle, and Senior are published from `main`. Senior reuses the shared learning player, interview layout, and laboratory shell. Its local capstone requires the optional outbox worker to remain disabled (the default) so it can control one failure and retry. Device-level visual QA remains a release check alongside automated route and content tests; inspect the deployed Pages simulation and the local HTTP/SQLite profile separately.
