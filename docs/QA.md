# Verification guide

This guide separates automated evidence, local API behavior, and the static GitHub Pages demonstration. The public site does **not** run ASP.NET Core endpoints, SQLite, an Outbox worker, Azure resources, or a live AI provider.

## Reproduce locally

1. Install the .NET 10 SDK and run `start-local.cmd` or `./start-local.ps1` from the repository root.
2. Open `http://localhost:5187` and use `orders.http` for direct HTTP checks. The file includes no credentials.
3. Run `dotnet test tests/DotnetCodeMaturityLab.Tests/DotnetCodeMaturityLab.Tests.csproj -c Release`.
4. Run `pwsh -NoProfile -File ./measure-senior-local.ps1` for an isolated Senior HTTP/SQLite scenario and compare its output with [the observed local sample](evidence/senior-local-http-sqlite.md). It is a sequential diagnostic, not a load benchmark.
5. Run `pwsh -NoProfile -File ./measure-senior-load.ps1 -Requests 20 -ConcurrentWorkers 4` and compare both phases with [the two observed runs](evidence/senior-local-load.md). Confirm 201/201/200, replay identity, unique IDs, and saved readback before interpreting latency. This is a small local diagnostic, not an Azure benchmark.
6. For the static profile, run `./build-github-pages.ps1` and follow [DEV.md](../DEV.md). Inspect the Pages result as a browser simulation, not as proof of the local API.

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
| Cloud Simulator | Eight deterministic scenarios keep SVG paths, resource states, logs, and teaching metrics consistent | `CloudSimulationEngineTests` and browser visual pass | Local measurements remain separate; no Azure resource or mobile client runs |

## Visual release pass

### Laboratory workspace pass

At 1366 × 768 and 1600 × 900, open Junior order, Junior AI, Middle, and Senior in both EN and ES. Confirm the page itself has no vertical scrollbar, while the exercise and execution log can scroll independently and Verification and Complete Laboratory stay visible. Check 1920 × 1080 separately on a display or browser that actually exposes that viewport. On tablet and mobile, confirm stacked panels, readable controls, and no outer horizontal overflow.

Run a valid and invalid Junior order; check that local entries describe the HTTP response and verified SQLite readback, while Pages entries explicitly say simulation. Switch to Junior AI and back without losing the order exercise state. Run a configured provider or deterministic fallback and confirm the order is unchanged. In Middle and Senior, run each check and compare chronological log events with the result cards. Filtering, copying, clearing, collapsing, and resizing the log must not change verification or progress. Rendering tests cover 10, 100, and 1,000 chronological events; the visual release pass still needs to confirm scrolling and available space in the target browser.

### General pass

Check English and Spanish at desktop (1440 px), tablet (768 px), and portrait mobile (390 px). Walk Home, Roadmap, one lesson from each level, all three laboratories, all interview entry screens, Glossary, and the Cloud Simulator. Verify the first-visit intro, reduced-motion behavior, navigation focus, readable secondary text in the course sidebar, full code-pane labels, code copying, modal hints, progress after reload, no outer horizontal scrolling, and direct deep links on the deployed Pages URL. In the Cloud Simulator, execute all eight scenarios, inspect per-resource state and the chronological log, pause, step, reset, change speed and instance count, use zoom/pan/fit/fullscreen, and confirm all values remain labeled simulated. At 1366 × 768 and 1920 × 1080, confirm there is no outer vertical scroll. At 768 × 1024 and 390 × 844, confirm the map remains navigable and the inspector/log tabs are readable. In Middle and Senior labs, click each enabled action and inspect the shared execution log: local checks should add HTTP/SQLite or controlled-failure checkpoints, while Pages must label browser-only simulation. Confirm restart clears the log, cards retain compact outcome summaries, and the journey advances only when evidence passes. On mobile, confirm that the project name fits beside EN/ES and that the footer scrolls with the page. Repeat with a clean browser cache after publishing because a cached stylesheet can mask a successful deployment.

Automated tests verify contracts and state transitions. They do not measure accessibility, load time, cloud availability, distributed delivery, or the quality of a design decision.
