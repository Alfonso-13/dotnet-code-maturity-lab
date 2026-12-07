# Azure and scale: proposed order flow

The interactive [Cloud Simulator](https://alfonso-13.github.io/dotnet-code-maturity-lab/azure) illustrates a **possible** destination for this portfolio project. No Azure resource has been deployed. The current API, SQLite transaction, Outbox worker, and HTTP measurements run locally; GitHub Pages runs a labeled browser simulation. All Cloud Simulator metrics, logs, resource states, and packet animations are deterministic teaching values, even when the simulator is opened on the local server. They are not Azure telemetry or API calls.

## Boundary map

| Proposed component | Role | Current evidence or gap |
| --- | --- | --- |
| Azure Static Web Apps | Serve the proposed web front end; a mobile app is shown as a second future client. | Pages currently serves the static web demo; no mobile client or Static Web Apps deployment. |
| Microsoft Entra ID | Issue identities for a protected front end and APIs. | Local JWT validation exists for a separate operations route; no Entra sign-in or issuer integration. |
| Azure App Service | Host the ASP.NET Core Orders, Operations, and optional AI API boundaries. | All three are logical boundaries in one local host, not separate services. |
| Azure SQL | Share durable orders, idempotency keys, and Outbox intents across instances. | The running implementation uses one local SQLite file. A provider and migration change would require tests. |
| Outbox publisher | Claim committed intents and publish them once business state is durable. | The local worker has no distributed lease and cannot safely be duplicated across replicas. |
| Azure Service Bus | Buffer delivery work, with explicit duplicate and poison-message handling. | No broker runs in this repository. |
| Azure Functions with Service Bus trigger | Consume a queued intent and invoke a delivery adapter. | No Function or remote delivery is implemented. The local SQLite receipt proves only a local handoff. |
| Azure Key Vault and managed identities | Supply narrowly scoped secrets to server components. | Local configuration keeps provider keys on the server. No managed identity or Key Vault integration exists. |
| Application Insights | Export correlated, privacy-safe logs, metrics, and traces. | Local instrumentation exists; no Azure exporter or production telemetry is configured. |

The SVG workspace groups clients, proposed Azure resources, and external services. Its eight scenarios advance structured simulated events through HTTP, identity, storage, asynchronous delivery, telemetry, and failure paths. Entra ID issues a token to a client; the client calls the API directly and the API validates the token. Entra is not an HTTP proxy. Animated packets appear only for the active operation and never represent observed requests or exported traces. The request path would commit the order and Outbox intent together. The asynchronous path would publish a **committed** intent to Service Bus. A Function triggered by the queue would need an idempotent consumer contract because delivery can repeat. The diagram's three API names describe logical capabilities; a later service split needs independent load or ownership evidence.

## What the local evidence says

The [sequential diagnostic](evidence/senior-local-http-sqlite.md) verifies create, replay, update conflict, and readback. The [concurrent probe](evidence/senior-local-load.md) compares 20 verified scenarios at one and four workers in two runs. Four workers did not materially improve throughput and had variable tail latency. That **does not identify a root cause**. Inspect EF command timing, SQLite waits, CPU, and traces before changing capacity or database settings. Do not infer fourfold throughput from four HTTP replicas; the current file and worker are instance-owned.

## Deployment decision gate

1. Define a workload, availability target, budget ceiling, recovery target, and data retention requirement.
2. Repeat local measurements with phase order varied and exported evidence. Decide whether the pressure is HTTP processing, database writes, or external delivery.
3. If cloud deployment is justified, select hosting and shared storage together. App Service with Azure SQL is a candidate, not a selected production design. Container Apps is another candidate when measured HTTP concurrency or independent worker scaling warrants it.
4. Assign one migration owner and a safe distributed Outbox claim or separate publisher. Verify identity, queue deduplication, poison handling, rollback, cost, and telemetry in an isolated Azure environment before presenting the diagram as deployed.

No Azure resources or charges are created by this guide. A real deployment requires a subscription, a budget decision, and a new verification report.

## Primary references

- [ASP.NET Core with App Service and Azure SQL](https://learn.microsoft.com/en-us/azure/app-service/tutorial-dotnetcore-sqldb-app)
- [Container Apps HTTP scaling](https://learn.microsoft.com/en-us/azure/container-apps/scale-app)
- [Service Bus trigger for Azure Functions](https://learn.microsoft.com/en-us/azure/azure-functions/functions-bindings-service-bus-trigger)
- [App Service Key Vault references](https://learn.microsoft.com/en-us/azure/app-service/app-service-key-vault-references)
- [OpenTelemetry with Application Insights](https://learn.microsoft.com/en-us/azure/azure-monitor/app/opentelemetry-configuration/)
- [EF Core SQLite provider limitations](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/limitations)
