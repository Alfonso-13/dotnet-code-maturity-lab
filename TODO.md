# Product backlog

This file records future improvements to the published Junior, Middle, and Senior paths alongside later portfolio stages. Items remain proposals until their technical claims, package choices, and learning outcomes are validated against current primary documentation.

## Deferred navigation sections

The former standalone **Architecture** and **Azure and scale** sidebar links are hidden until each section has complete, verifiable content. Existing Middle and Senior lessons about architecture boundaries and Azure trade-offs remain available in their level paths. Keep legacy URLs compatible, but do not present placeholder pages as published features.

- **Architecture stage:** define its own learning outcomes, interview evidence, and capstone after validating the reference roadmap below. Compare a modular monolith, service split, Clean Architecture, CQRS, and operational costs using the order flow instead of prescribing a pattern.
- **Azure and scale guide:** publish only after a reproducible deployment or measured scenario can explain resource choice, scaling limits, cost, and failure behavior. Senior's current Azure lesson is a design comparison, not proof of a deployed workload.
- **Expanded Senior performance case:** the [local HTTP/SQLite diagnostic](docs/evidence/senior-local-http-sqlite.md) now records 12 sequential create, replay, stale-write, and readback scenarios with median/p95 timings. A controlled workload with a baseline, query or exported trace evidence, and a before/after decision remains future work. Do not present the current diagnostic as a load benchmark or as evidence from GitHub Pages or a hosted deployment.

## Completed levels and release checks

- Middle expanded release completed: ten bilingual modules, 50 perspectives per language, fourteen interview decisions, one capstone laboratory, level-scoped progress, and shared responsive UI are registered and available.
- Keep Middle content current through evidence-backed corrections; add new topics only when they deepen maintainability decisions instead of duplicating Junior syntax coverage.
- Senior now has ten bilingual modules, 50 perspectives per language, twenty interview decisions, and a capstone with real local HTTP/SQLite evidence or an explicitly labeled Pages simulation.
- Preserve one shared UI and domain model; runtime capabilities must continue to be selected through configuration and dependency injection.

Senior is published on GitHub Pages. For each subsequent release, inspect desktop, tablet, and portrait-mobile layouts on the shared player, interview, and capstones in both languages. Verify local HTTP/SQLite and the labeled Pages simulation separately; automated tests cannot prove responsive layout. No external broker, remote notification, live Azure resource, or production AI gateway is implemented.

### Senior curriculum and interview acceptance criteria

Senior should extend the same order API from a maintainable design to a service that can withstand failures, duplicates, load, and operational constraints. Each module should ask for a decision, its alternatives and costs, a code or configuration example, and observable evidence. Reuse the five-perspective player and bilingual content; avoid repeating Junior definitions or Middle refactoring exercises.

- **C# and runtime under load:** distinguish asynchronous I/O from parallel CPU work; explain cancellation, thread-pool starvation, and bounded concurrency through a measurable order-processing scenario. Add garbage collection, allocation pressure, `IDisposable`/`IAsyncDisposable`, and resource ownership where a leak or latency problem makes them relevant. Delegates and events should be introduced through a real extension or notification case, not vocabulary alone.
- **ASP.NET Core operations:** trace middleware and endpoint/filter execution, authentication and authorization boundaries, DI lifetime failures, and centralized error behavior. Diagnose a slow API using traces, request timing, profiling, and controlled load before proposing caching or other optimizations. Treat rate limits and security controls as part of the public contract.
- **EF Core and SQL at scale:** inspect generated SQL and an execution plan with realistic data; compare projection, tracking, indexes, and query shape. Demonstrate a transaction boundary, optimistic concurrency conflict, and a safe migration path. Show how a database bottleneck is distinguished from application or network latency. Use a database-specific example only when its engine and setup are explicit.
- **Reliable messaging:** compare a direct HTTP call with asynchronous messaging for the order notification workflow. Defend when a broker is justified, then show how duplicate delivery, a consumer crash, retry, dead-letter handling, and idempotent processing affect the result. Explain the outbox boundary and eventual consistency without claiming exactly-once delivery. Broker choice, such as RabbitMQ, requires a concrete operational trade-off.
- **Resilience and observability:** exercise timeouts, cancellation, bounded retries with backoff, circuit breaking where justified, and failure isolation for external dependencies. Correlate logs, metrics, and traces without exposing secrets or customer data; turn a production incident into a diagnosis and recovery exercise.
- **System design and deployment:** defend API scalability, caching and invalidation, load balancing, fault tolerance, availability targets, and cost versus complexity. Include container/CI/CD/Azure deployment decisions only with reproducible configuration and a measurable reason to use them.
- **Architecture boundary:** Senior may compare a modular monolith with a service split for this order flow and document one architecture decision. A broader Clean Architecture, CQRS, microservices, and event-driven topology curriculum remains the later Architecture stage; do not add those patterns as automatic upgrades.
- **Interview simulator:** ask scenario questions such as "HTTP or broker for notifications?", "What happens after a duplicate message?", "How does a failed consumer recover?", and "What evidence proves the order was processed once from the business perspective?" Require a clear explanation, a code/configuration or query example, and a real-world trade-off. Avoid answer-position patterns and verify each prompt against a matching lesson.
- **Senior capstone:** extend the real local order flow with at least one reproducible failure, duplicate, concurrency, and recovery path; assert the HTTP contract and durable state in integration tests. GitHub Pages must label every substitute as a simulation and preserve the same visible decision and result contract. Do not present a static animation as proof of a broker, database, cloud service, or outage.

## Cross-cutting AI evolution

Junior already teaches the safe baseline: server-side secrets, minimum context, constrained output, fallback, and human review. Later levels should deepen that boundary instead of duplicating the Junior module.

### Middle candidate outcomes

- Re-evaluate `Microsoft.Extensions.AI`, Semantic Kernel / Agent Framework, Microsoft Foundry, OpenAI-compatible APIs, and local models when a second real provider, hosted profile, or multistep workflow exists. The current single-call decision and source links are recorded in DEV.md; no dependency is needed for this release.
- Add embeddings, vector search, retrieval-augmented generation, function calling, and evaluation only for a sourced knowledge task with measurable retrieval and privacy requirements. The current short order note does not justify them.
- Provider fakes, caller cancellation, provider timeout fallback, and an explicitly simulated timeout in the Middle laboratory are covered. The simulation does not claim that a real provider outage occurred.

### Senior and architecture candidate outcomes

- Operate AI workloads with observability, privacy-safe logging, security controls, rate limits, budgets, performance measurements, and CI/CD evaluation gates.
- Compare tool calling, MCP, agents, and multi-agent orchestration only where they solve a demonstrated problem; avoid presenting orchestration complexity as a default.
- Cover cloud-native deployment, managed identity and secret storage, failure isolation, model/provider portability, and cost-aware routing.
- Build a portfolio-grade AI case whose behavior remains understandable and testable without requiring visitors to provide credentials.

## Interview simulator expansion

Before adding questions, compare each candidate against the existing Junior catalog to prevent duplicate prompts. Middle and Senior questions must evaluate reasoning through a clear explanation, a code or query example, and a realistic use case rather than memorized definitions.

### Candidate topic groups

- C# and runtime: `const` vs `readonly` vs `static readonly`, interface vs abstract class, boxing and unboxing, and `IEnumerable` vs `IQueryable`.
- ASP.NET Core and Web API: middleware execution, DI lifetimes, authentication vs authorization, PUT vs PATCH, and centralized exception handling.
- SQL Server: clustered vs non-clustered indexes, second-highest-value queries, `WHERE` vs `HAVING`, execution plans, and SQL injection prevention.
- Entity Framework Core: N+1 queries, `AsNoTracking`, eager vs lazy loading, migrations, and diagnosing slow database queries.
- Real-world engineering: slow API diagnosis, nullable database values, SOLID application, business logic boundaries, and production-only incident debugging.

These groups are curriculum candidates, not a commitment to exactly 25 questions. The review for this release found: boxing/unboxing and `IEnumerable` versus `IQueryable` belong to Junior and now have lesson evidence and interview questions; DI lifetimes, middleware, JWT/401/403, `AsNoTracking`, query shape, and HTTP integration are already covered in Middle lessons and questions. Junior now compares I/O-bound and CPU-bound work; Middle shows eager versus lazy loading as a design example; Senior explains `Span<T>`, `Memory<T>`, and LOH diagnosis without claiming that the local API uses large buffers or lazy-loading proxies. These additions do not yet have dedicated interview questions. SQL Server-specific index taxonomy and second-highest-salary puzzles do not match this SQLite order flow. Slow production API diagnosis and incident debugging belong to Senior. Add a future prompt only when a corresponding lesson and observable example exist.

### Ten-question Senior interview coverage check

This checklist maps a common interview prompt to the current portfolio evidence. A design example explains a trade-off; it does not claim that a runtime integration or production experiment exists.

| Prompt | Current level and evidence | Boundary or later work |
| --- | --- | --- |
| Async/await and blocking `.Result`/`.Wait()` | Junior contrasts I/O and CPU work; Senior compares blocked and awaited request paths. | A production thread-pool incident is not reproduced. |
| DI lifetimes and captive dependencies | Junior explains Transient/Scoped/Singleton; Middle tests the design cost of a Singleton holding a Scoped `DbContext`. | No additional framework is needed. |
| Middleware order and custom logging | Junior traces the pipeline; Middle handles exceptions centrally; Senior shows a request-timing middleware design example and asks about order and sensitive data. | The timing middleware is not installed in the running API. |
| Diagnose a slow API | Senior compares bounded signals, query/provider timing, and a baseline before choosing a fix; a separate local HTTP/SQLite diagnostic records one small sequential sample. | No controlled load run, exported trace, or measured speedup is claimed. |
| EF Core N+1, tracking, and lazy loading | Middle compares eager/lazy/projection and command-count evidence; Junior introduces `AsNoTracking`. | Lazy-loading proxies are not configured in the local order schema. |
| JWT, OAuth 2.0, roles, and policies | Middle compares role and claim policies; a distinct Senior operations route validates JWT and returns 401/403 in HTTP tests. | No OAuth 2.0 authorization flow or token issuer is hosted; the teaching order endpoint stays open. |
| GC and memory leaks | Senior explains LOH allocation diagnosis, disposal, and an event-subscription retention example. | The allocation probe and leak are design examples; no heap profile of a real leak is claimed. |
| Exceptions, logs, retries, and Polly | Middle covers safe exception responses; Senior compares privacy-safe logs, timeout/fallback, idempotent retry, and local Outbox recovery. | Polly and a remote circuit breaker are design options, not configured integrations. |
| Monolith, microservices, and transports | Senior records a one-app ADR and compares direct REST, gRPC, and broker communication against local Outbox evidence. | No separate service, gRPC endpoint, or broker runs here. |
| Clean Architecture, Repository, and CQRS | Middle and Senior demonstrate pragmatic ports and one architecture decision. | A systematic pattern comparison belongs to the later Architecture stage. |

## Reference material

![.NET solution architect roadmap reference](docs/references/dotnet-solution-architect-roadmap-2027.png)

This roadmap was supplied by the project owner on 2026-11-23 to guide the later Architecture stage after Middle and Senior. It is preserved as planning input, not implementation authority. Its Core Development, Backend and Data, Cloud and DevOps, and Architecture and AI tracks must be reconciled with the existing curriculum and verified against current primary documentation before becoming modules.

![.NET AI Engineer roadmap reference](docs/references/dotnet-ai-engineer-roadmap-2026-27.png)

The image above was supplied by the project owner on 2026-11-19 as planning inspiration. It is preserved for later curriculum analysis, not treated as an authoritative source. Attribution visible in the original image remains intact; every topic and version must be verified before implementation.

![Full-stack .NET interview checklist reference](docs/references/full-stack-dotnet-interview-checklist.png)

This interview checklist was supplied by the project owner on 2026-11-19. It is retained to compare future Middle and Senior interview coverage. The visible attribution remains intact; question wording and technical answers must be reviewed against current Microsoft and database documentation before use.

### Reference reconciliation · 2026-11-23

The three owner-supplied references overlap, but they describe different destinations. They are mapped to the product stages below so future work deepens the existing order flow instead of duplicating topics or moving production concerns into Junior.

| Reference topic family | Current placement | Decision |
| --- | --- | --- |
| C#, OOP, LINQ, async/await, HTTP, middleware, basic authentication/authorization, EF Core foundations | Junior | Covered by the thirteen-module foundation. Boxing/unboxing and `IEnumerable` versus `IQueryable` interview prompts now have matching lesson examples. |
| SOLID, dependency lifetimes, Strategy, safe refactoring, EF Core query shape, ProblemDetails, JWT policy authorization, integration testing, application boundaries | Middle | Covered by the ten-module maintainability stage and its capstone. |
| JWT validation, claims, roles, policy-based authorization, and 401 versus 403 | Middle / Senior | Junior introduces middleware order and authentication versus authorization. Middle teaches bearer-token trust and `orders.write` through code examples and interview reasoning. Senior implements a separate JWT-protected aggregate operations endpoint with the `orders.operations.read` scope and tests 401/403; the open order lab does not use JWT. |
| SQL indexes, migrations, generated SQL, query plans, N+1 detection, and database-oriented diagnosis | Middle / Senior | The Middle EF Core module teaches projection, tracking, a composite-index migration example, plan inspection, and transaction boundaries. Senior work now executes EF Core migrations locally and preserves legacy orders; the lesson's illustrative index remains separate from the running schema. |
| Caching, background services, performance diagnosis, and operational troubleshooting | Senior candidate | Teach these through measurable production behavior, not isolated API memorization. |
| Docker, CI/CD, Azure, observability, security hardening, rate limits, resilience, messaging, and cost control | Senior | These belong to operating the solution under production constraints. |
| Clean/vertical architecture, CQRS, microservices, event-driven and distributed systems | Architecture | Middle introduces pragmatic dependency boundaries; the later Architecture stage must compare system-level trade-offs without prescribing ceremony. |
| LLM concepts, safe server boundary, minimum context, validated output, fallback, and human review | Junior | Covered as the safe baseline. |
| Provider-independent AI, structured output, timeout/cancellation, fakes, contract tests, and deterministic fallback | Middle | The server can use Gemini with a private key and validated output; Pages and the default server mode remain deterministic simulations. Fake-provider contract tests, cancellation, provider timeout fallback, and a labeled fault scenario in the laboratory are covered. |
| Embeddings, vector search, RAG, function calling, MCP, agents, model evaluation, production security and cost | Senior / Architecture AI | Add only through verified use cases, current primary documentation, and observable operational evidence. |
