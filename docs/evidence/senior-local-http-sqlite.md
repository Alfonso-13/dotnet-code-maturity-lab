# Senior local HTTP and SQLite measurement

Run on **2026-12-02** with .NET SDK 10.0.403 and PowerShell 7.6.9 on Windows.

## Reproduce

From the repository root:

```powershell
pwsh -NoProfile -File ./measure-senior-local.ps1
```

The script builds and starts the real ASP.NET Core server on loopback with a fresh, isolated SQLite database under ignored `artifacts/`. It waits for readiness, runs one complete warmup scenario, then measures 12 scenarios. Each scenario creates an order with an idempotency key, replays it, updates its quantity, attempts a stale update, and reads the saved order. It verifies the returned status, the replayed order ID, and SQLite readback before reporting any timing. A successful run removes its temporary database; a failed run keeps its ignored logs for diagnosis.

## Observed result

These are **client-observed local HTTP latencies**, in milliseconds, from one run. Median and p95 use the nearest-rank value of the 12 measured requests for each operation; the warmup is excluded.

| Operation | HTTP status | Median | p95 |
| --- | ---: | ---: | ---: |
| Create order | 201 | 189.64 | 245.71 |
| Replay same key and payload | 201 | 15.98 | 19.51 |
| Update at revision 1 | 200 | 133.03 | 162.91 |
| Reject stale revision 1 | 409 | 12.45 | 16.00 |
| Read saved order | 200 | 12.00 | 32.46 |

All 12 replay responses returned the original order ID and `Idempotency-Replayed: true`. All 12 stale updates returned 409. Every final GET returned quantity 2 and revision 2, demonstrating that the rejected update did not overwrite the accepted write.

## Limits

This is a small, sequential localhost diagnostic, not a throughput, load, cloud, or production latency benchmark. Timings include the local HTTP client, ASP.NET Core, EF Core, and SQLite. They depend on the machine and may change between runs. The report proves the observed local order behavior and gives one reproducible timing sample; it does not claim a broker, remote delivery, or GitHub Pages persistence. Pages remains a labeled browser simulation.
