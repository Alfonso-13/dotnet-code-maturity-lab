# Senior local concurrent HTTP/SQLite probe

Run twice on **2026-12-04**, Windows, .NET SDK 10.0.403, PowerShell 7.6.9. This is a small, controlled **localhost diagnostic**, not an Azure, production, or sustained load benchmark.

## Reproduce

```powershell
pwsh -NoProfile -File ./measure-senior-load.ps1 -Requests 20 -ConcurrentWorkers 4
```

The script builds the real ASP.NET Core host, starts it on loopback, and gives it a fresh SQLite database under ignored `artifacts/`. It disables the optional Outbox worker and uses simulated AI. After one warmup, it runs 20 scenarios sequentially and 20 with up to four concurrent workers. Each scenario creates an order with a unique idempotency key, replays that request, and reads the saved order. It checks 201/201/200, the replay header and order ID, unique created IDs, and the final quantity before reporting any latency. Successful runs remove their isolated database; failed runs retain logs for diagnosis.

All timings are client-observed. p50 and p95 use the nearest-rank observation of 20 requests. Throughput counts **verified three-request scenarios**, not HTTP requests. Each phase uses the same process and database; the sequential phase always runs first.

| Run | Workers | Verified scenarios/s | Create p50 / p95 ms | Replay p50 / p95 ms | Read p50 / p95 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 sequential | 1 | 4.38 | 206.60 / 251.08 | 7.99 / 11.38 | 7.61 / 10.03 |
| 1 concurrent | 4 | 4.46 | 262.72 / 1368.62 | 8.72 / 3229.04 | 8.96 / 192.70 |
| 2 sequential | 1 | 4.39 | 208.07 / 244.70 | 8.72 / 11.45 | 8.87 / 11.19 |
| 2 concurrent | 4 | 4.62 | 192.03 / 3718.16 | 8.28 / 10.97 | 7.87 / 11.76 |

In these two runs, four client workers did not materially increase verified scenario throughput. Concurrent tail latency was variable: the slowest operations shifted between create and replay. Both runs passed every contract and readback check. These observations motivate investigating database waits, EF command timing, process CPU, and the order of phases. They **do not prove** that SQLite `fsync`, EF Core, the thread pool, or another component caused the tail latency. They also do not establish a safe replica count or a cloud latency target. A later benchmark should alternate phase order, use larger samples and realistic data, and export correlated traces before claiming a bottleneck or speedup.

GitHub Pages remains a labeled browser simulation. Its animation and local storage are not part of this measurement.
