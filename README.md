<div align="center">

# .NET Code Maturity Lab

**A bilingual, visual learning laboratory for understanding and defending practical .NET engineering decisions.**

`.NET 10` · `Blazor` · `ASP.NET Core` · `EF Core` · `SQLite` · `xUnit`

[Live demo](https://alfonso-13.github.io/dotnet-code-maturity-lab/) · [Technical guide](DEV.md) · [Verification guide](docs/QA.md) · [MIT license](LICENSE)

[![Build and deploy](https://github.com/Alfonso-13/dotnet-code-maturity-lab/actions/workflows/deploy-pages.yml/badge.svg)](https://github.com/Alfonso-13/dotnet-code-maturity-lab/actions/workflows/deploy-pages.yml)

</div>

---

[![.NET Code Maturity Lab social preview](wwwroot/images/dotnet-code-maturity-lab-social.jpg)](https://alfonso-13.github.io/dotnet-code-maturity-lab/)

## About the project

.NET Code Maturity Lab shows how one order-processing solution grows from C# fundamentals into a complete Junior application, evolves through Middle-level design decisions, and confronts Senior-level reliability and operational trade-offs. Instead of presenting isolated syntax, it connects language features, design intent, tests, persistence, HTTP, maintainability, and safe LLM boundaries through one domain.

The three available portfolio stages contain 33 bilingual modules, 165 code-first perspectives per language, 51 interview decisions, and three integrative laboratories. English is the default interface language; Spanish can be selected without duplicating the rendering model.

![Junior, Middle, and Senior learning levels](wwwroot/images/learning-level-badges.png)

<details>
<summary><strong>Resumen en español</strong></summary>

.NET Code Maturity Lab es un laboratorio visual bilingüe para estudiar y defender decisiones prácticas de ingeniería .NET. Las tres etapas disponibles conectan trece módulos Junior, diez Middle y diez Senior: 165 perspectivas por idioma, cincuenta y una decisiones de entrevista y tres laboratorios integradores. La etapa Senior examina idempotencia, concurrencia, recuperación local y límites operativos.

La aplicación local ejecuta ASP.NET Core, EF Core y SQLite. La demo pública de GitHub Pages comparte la misma interfaz y reglas, pero usa memoria temporal y una simulación determinista; nunca afirma disponer de una API, base de datos o proveedor de IA externos.

</details>

## Interactive demo

[Open the .NET Code Maturity Lab](https://alfonso-13.github.io/dotnet-code-maturity-lab/)

The GitHub Pages deployment from `main` lets reviewers explore all three learning paths, interview simulators, history, ecosystem, glossary, the [Cloud Simulator](https://alfonso-13.github.io/dotnet-code-maturity-lab/azure), and laboratory flows without credentials or a server process. Pages serves an explicitly labeled browser-only simulation; the local profile runs the real HTTP and SQLite exercises. For a focused review, open the [Senior laboratory](https://alfonso-13.github.io/dotnet-code-maturity-lab/labs/senior) and compare its simulated evidence with the local HTTP cases in [`orders.http`](orders.http). The Cloud Simulator is a deterministic design exercise, not a deployed Azure system or live telemetry.

| Profile | Runtime | Persistence | Intended use |
| --- | --- | --- | --- |
| Local application | ASP.NET Core interactive server | EF Core + SQLite | Execute real endpoints and persistence. AI is deterministic by default or Gemini when configured with a server-side key. |
| GitHub Pages | Static Blazor WebAssembly host | Browser-session memory | Explore an explicitly labeled HTTP, persistence, and AI simulation; no external key or server is used. |

The static host links the shared components and domain code instead of maintaining a second learning interface. Runtime differences are selected at the composition boundary through `IOrderStore` and `LabHostingProfile` registrations.

## Junior stage

The order-processing domain connects all thirteen modules:

1. C# fundamentals: data, decisions, and repetition.
2. Methods, constructors, and properties.
3. Value and reference types, class, struct, record, enum, and interface.
4. Object-oriented programming and its pillars.
5. Validation, results, and exceptions.
6. Collections, generics, and complexity.
7. LINQ and lambda expressions.
8. `Task`, `Task<T>`, `ValueTask`, `async`, and `await`.
9. Unit tests, HTTP integration tests, and AAA.
10. REST, DTOs, routes, methods, and common HTTP status codes.
11. Relational persistence with SQL and Entity Framework Core.
12. ASP.NET Core composition, middleware, configuration, and dependency injection.
13. Generative AI and LLM fundamentals: server boundaries, secrets, minimum context, output validation, fallback, and human review.

Every module uses five perspectives with copyable C# examples, contextual hints, navigation, and explicit viewed, reviewed, and completed progress. The interview simulator adds boxing/unboxing and `IEnumerable` versus `IQueryable` questions with corresponding examples in the memory and LINQ lessons.

## Middle stage

Ten modules reuse the same learning player while shifting the evidence from syntax to maintainable design: applied SOLID, dependency injection, strategy and composition, safe refactoring, EF Core query and index behavior, ProblemDetails, JWT claims and policy authorization, HTTP integration, pragmatic architecture boundaries, and maintainable AI integration. The stage includes 50 bilingual perspectives, fourteen interview decisions, and a capstone that checks architecture choices, the implemented HTTP/persistence flow, and the configured AI boundary. A separately labeled timeout simulation shows the safe AI fallback. JWT policy remains an educational example. The local API now also exposes separate Senior-stage idempotency and revision-conflict exercises; the Middle lesson examples do not claim those exact endpoints.

## Senior stage

Ten modules and 50 bilingual perspectives apply production reasoning to the same order flow: idempotency, optimistic concurrency, middleware and security, SQL migrations, local outbox recovery, bounded resilience, observability, architecture decisions, Azure deployment trade-offs, and AI operations. The 21-question interview simulator adds a measured-evidence decision to the existing operational scenarios. The capstone runs a real local HTTP and SQLite retry, conflict, and injected recovery sequence; GitHub Pages shows an explicitly labeled browser-only simulation of those decisions. A local delivery receipt proves no remote notification, broker, or cloud deployment. See [DEV.md](DEV.md) for exact guarantees and limits.

A [reproducible local HTTP and SQLite measurement](docs/evidence/senior-local-http-sqlite.md) records one observed create, replay, stale-write, and readback scenario with timings and explicit limits. It is evidence from the local server, not a performance claim about the Pages demo.

A separate [controlled local concurrency probe](docs/evidence/senior-local-load.md) compares verified sequential and four-client order scenarios. The [Azure and scale guide](docs/azure-and-scale.md) documents the proposed topology behind the interactive Cloud Simulator. Its eight scenarios generate structured, explicitly simulated events that drive the SVG map, resource inspector, execution log, and teaching metrics together. The Middle and Senior capstones report local HTTP, SQLite, and controlled failures separately from Pages simulation. No Azure deployment or cloud benchmark is claimed.

## Engineering highlights

- One shared bilingual component model with English-first canonical routes.
- One visual course, interview, and laboratory shell for every seniority level; catalogs change the content without duplicating the design.
- Thin server and static hosts that select persistence and runtime capabilities through dependency injection.
- EF Core and SQLite persistence behind an `IOrderStore` contract, with migrations that preserve an existing local database.
- Senior-stage local API exercises for idempotent order creation, revision conflicts, and a bounded SQLite Outbox handoff. The local receipt is not an email or broker delivery.
- A separate JWT-protected operations endpoint demonstrates 401, 403, and per-process 429 responses without changing the open learning laboratory.
- Real Minimal API endpoints with unit, persistence, route-contract, and HTTP integration coverage.
- Configurable server-only Gemini adapter with constrained output, timeout fallback, and human review. The default and Pages AI adapter is visibly labeled as deterministic simulation.
- Browser-local learning progress namespaced by level, with an explicit migration that preserves existing Junior history.
- GitHub Pages deep-link recovery and repository base-path handling.
- Automated Pages workflow that tests, builds, validates, and deploys only from `main`.

## Visual learning model

| Compare | Experiment | Decide |
| --- | --- | --- |
| ![Compare code alternatives](wwwroot/images/learning-compare.svg) | ![Experiment and observe behavior](wwwroot/images/learning-experiment.svg) | ![Decide through context and trade-offs](wwwroot/images/learning-decide.svg) |

The application also includes a maturity roadmap, a visual .NET history timeline, and an ecosystem guide covering ASP.NET Core, Blazor, Razor Pages, MVC, .NET MAUI, WPF, EF Core, SignalR, and gRPC.

## Run locally

Requirement: .NET 10 SDK.

```powershell
git clone https://github.com/Alfonso-13/dotnet-code-maturity-lab.git
cd dotnet-code-maturity-lab
./start-local.ps1
```

Alternatively:

```powershell
dotnet run --project DotnetCodeMaturityLab.csproj
```

The server profile creates `App_Data/orders.db`. On the first launch after this update, an older `EnsureCreated` database is backed up as `orders.db.pre-migrations.bak`, then registered with EF Core migrations without deleting saved orders. Local database files, build output, and deployment artifacts are ignored by Git.

To use a real AI provider in the local server, set `AI__Provider=Gemini` and `AI__ApiKey` in the server process environment before running `start-local.cmd` or `start-local.ps1`. Without those settings, AI is visibly labeled as a deterministic simulation. GitHub Pages always uses the simulation and never receives a provider key. See [DEV.md](DEV.md) for the configuration contract and limits.

Run the automated suite and build the static artifact with:

```powershell
dotnet test tests/DotnetCodeMaturityLab.Tests/DotnetCodeMaturityLab.Tests.csproj -c Release
./build-github-pages.ps1
```

Architecture, configuration, route behavior, verification, troubleshooting, and deployment are documented in [DEV.md](DEV.md). Future Architecture and advanced AI curriculum candidates are kept separately in [TODO.md](TODO.md) so planned work is not confused with available functionality.

## Scope and reuse

This repository is an educational portfolio project, not a hosted production learning platform or a public AI service. The Pages build does not execute ASP.NET Core endpoints, SQLite, or an external model. A real public service would additionally require authentication, authorization, global abuse and budget controls, exported observability, secret management, and an explicit privacy policy.

Junior, Middle, and Senior are published. The Azure design guide is available with local evidence and explicit cloud limits. A real Azure rollout and the later Architecture stage remain proposals in [TODO.md](TODO.md).

## License

Available under the [MIT License](LICENSE).
