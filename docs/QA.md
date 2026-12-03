# Verification guide

This guide separates automated evidence, local API behavior, and the static GitHub Pages demonstration. The public site does **not** run ASP.NET Core endpoints, SQLite, an Outbox worker, Azure resources, or a live AI provider.

## Reproduce locally

1. Install the .NET 10 SDK and run `start-local.cmd` or `./start-local.ps1` from the repository root.
2. Open `http://localhost:5187` and use `orders.http` for direct HTTP checks. The file includes no credentials.
3. Run `dotnet test tests/DotnetCodeMaturityLab.Tests/DotnetCodeMaturityLab.Tests.csproj -c Release`.
4. Run `pwsh -NoProfile -File ./measure-senior-local.ps1` for an isolated Senior HTTP/SQLite scenario and compare its output with [the observed local sample](evidence/senior-local-http-sqlite.md). It is a sequential diagnostic, not a load benchmark.
5. For the static profile, run `./build-github-pages.ps1` and follow [DEV.md](../DEV.md). Inspect the Pages result as a browser simulation, not as proof of the local API.

## Evidence matrix

| Scenario | Expected result | Automated evidence | Runtime boundary |
| --- | --- | --- | --- |
| Valid order | `201 Created`, Location, calculated subtotal, persisted readback | `OrderEndpointsTests.PostOrder_ValidRequest_ReturnsCreatedAndPersistsOrder` | Real local HTTP and SQLite; browser memory in Pages |
| Invalid order | `400` field errors, no new order | `OrderEndpointsTests.PostOrder_InvalidRequest_ReturnsBadRequestWithoutPersisting` | Real local HTTP and SQLite; simulated result in Pages |
| Idempotent replay | Same key and payload return the original order with `Idempotency-Replayed: true` | `OrderEndpointsTests.PostOrder_ReplayedKey_ReturnsSameOrder_AndDifferentPayloadConflicts` | Real local SQLite transaction; simulated result in Pages |
| Reused key with changed payload | `409` without creating a second order | Same test as above | Real local HTTP and SQLite; simulated result in Pages |
| Stale order revision | One update succeeds; stale update returns `409` and does not overwrite it | `OrderEndpointsTests.PatchQuantity_StaleRevision_ReturnsConflictWithoutOverwriting` | Real local conditional update; simulated result in Pages |
| Protected operations | `401` without JWT, `403` without required scope, then bounded `429` | `OrderEndpointsTests` protected-operation cases | Real local API only; Pages does not authenticate |
| Outbox recovery | One injected failure can be retried to a local delivery receipt | `OrderOutboxProcessorTests` and Senior lab evidence tests | SQLite receipt is not remote delivery or a broker |
| AI boundary | Output needs review; timeout fallback and caller cancellation are controlled | `GeminiAiOrderSuggestionServiceTests` and AI contract tests | Pages and default local profile simulate AI; configured Gemini is server-only |
| Deep link and content | Published routes resolve; bilingual lessons and questions remain linked | `GitHubPagesRoutingContractTests`, curriculum and interview tests | Browser visual and accessibility review still required |

## Visual release pass

Check English and Spanish at desktop (1440 px), tablet (768 px), and portrait mobile (390 px). Walk Home, Roadmap, one lesson from each level, all three laboratories, all interview entry screens, and Glossary. Verify the first-visit intro, reduced-motion behavior, navigation focus, readable secondary text in the course sidebar, full code-pane labels, code copying, modal hints, progress after reload, no outer horizontal scrolling, and direct deep links on the deployed Pages URL. On mobile, confirm that the project name fits beside EN/ES and that the footer scrolls with the page. Repeat with a clean browser cache after publishing because a cached stylesheet can mask a successful deployment.

Automated tests verify contracts and state transitions. They do not measure accessibility, load time, cloud availability, distributed delivery, or the quality of a design decision.
