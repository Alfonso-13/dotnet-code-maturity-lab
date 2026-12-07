using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

if (args.Length != 3 || !int.TryParse(args[1], out int requests) || requests is < 4 or > 200
    || !int.TryParse(args[2], out int concurrentWorkers) || concurrentWorkers is < 2 or > 16)
{
    Console.Error.WriteLine("Usage: SeniorLoadProbe <base-url> <requests:4-200> <concurrent-workers:2-16>");
    return 2;
}

using var client = new HttpClient { BaseAddress = new Uri(args[0]), Timeout = TimeSpan.FromSeconds(20) };
await RunSampleAsync(client); // Warm the host and EF model before either measured phase.
await RunPhaseAsync("sequential", 1);
await RunPhaseAsync("concurrent", concurrentWorkers);
return 0;

async Task RunPhaseAsync(string name, int workers)
{
    using var limit = new SemaphoreSlim(workers);
    var wall = Stopwatch.StartNew();
    var tasks = Enumerable.Range(0, requests).Select(async _ =>
    {
        await limit.WaitAsync();
        try { return await RunSampleAsync(client); }
        finally { limit.Release(); }
    });
    Sample[] samples = await Task.WhenAll(tasks);
    wall.Stop();

    if (samples.Select(sample => sample.OrderId).Distinct().Count() != requests)
        throw new InvalidOperationException("Unique requests produced duplicate order IDs.");

    Console.WriteLine($"{name}: workers={workers}, requests={requests}, wall={wall.Elapsed.TotalSeconds:F2}s, " +
                      $"throughput={requests / wall.Elapsed.TotalSeconds:F2} verified scenarios/s");
    Print("POST 201", samples.Select(sample => sample.CreateMs).ToArray());
    Print("replay 201", samples.Select(sample => sample.ReplayMs).ToArray());
    Print("GET 200", samples.Select(sample => sample.ReadMs).ToArray());
    Console.WriteLine("verified: unique order IDs, same-key replay, and saved SQLite readback");
}

static void Print(string operation, double[] values)
{
    Array.Sort(values);
    double p50 = values[(int)Math.Ceiling(values.Length * .5) - 1];
    double p95 = values[(int)Math.Ceiling(values.Length * .95) - 1];
    Console.WriteLine($"  {operation,-11} p50={p50,8:F2}ms  p95={p95,8:F2}ms");
}

static async Task<Sample> RunSampleAsync(HttpClient client)
{
    string key = "load-" + Guid.NewGuid().ToString("N");
    var payload = new { productCode = "LOAD-" + Guid.NewGuid().ToString("N"), quantity = 1, unitPrice = 10m };
    using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
    {
        Content = JsonContent.Create(payload)
    };
    createRequest.Headers.Add("Idempotency-Key", key);
    var timer = Stopwatch.StartNew();
    using var created = await client.SendAsync(createRequest);
    timer.Stop();
    double createMs = timer.Elapsed.TotalMilliseconds;
    if (created.StatusCode != HttpStatusCode.Created)
        throw new InvalidOperationException($"Create returned {(int)created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
    using var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
    Guid id = createdJson.RootElement.GetProperty("id").GetGuid();

    using var replayRequest = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
    {
        Content = JsonContent.Create(payload)
    };
    replayRequest.Headers.Add("Idempotency-Key", key);
    timer.Restart();
    using var replayed = await client.SendAsync(replayRequest);
    timer.Stop();
    double replayMs = timer.Elapsed.TotalMilliseconds;
    if (replayed.StatusCode != HttpStatusCode.Created
        || !replayed.Headers.TryGetValues("Idempotency-Replayed", out var headers)
        || !headers.Contains("true"))
        throw new InvalidOperationException("Replay did not return the stored 201 result.");
    using var replayJson = JsonDocument.Parse(await replayed.Content.ReadAsStringAsync());
    if (replayJson.RootElement.GetProperty("id").GetGuid() != id)
        throw new InvalidOperationException("Replay changed the order ID.");

    timer.Restart();
    using var read = await client.GetAsync($"/api/orders/{id}");
    timer.Stop();
    double readMs = timer.Elapsed.TotalMilliseconds;
    if (read.StatusCode != HttpStatusCode.OK)
        throw new InvalidOperationException($"Read returned {(int)read.StatusCode}.");
    using var savedJson = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
    if (savedJson.RootElement.GetProperty("id").GetGuid() != id
        || savedJson.RootElement.GetProperty("quantity").GetInt32() != 1)
        throw new InvalidOperationException("SQLite readback did not match the created order.");

    return new Sample(id, createMs, replayMs, readMs);
}

internal sealed record Sample(Guid OrderId, double CreateMs, double ReplayMs, double ReadMs);
