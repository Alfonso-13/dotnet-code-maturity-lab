using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

/// <summary>
/// Uses a real local HTTP client and database. The recovery step deliberately
/// injects one delivery failure for this order, then advances an exercise-only
/// clock to verify the persisted retry without waiting on wall time.
/// </summary>
public sealed class ServerSeniorLabEvidenceService(
    NavigationManager navigation,
    IDbContextFactory<OrderDbContext> contextFactory,
    IOrderDeliverySink deliverySink,
    ILogger<OrderOutboxProcessor> logger,
    IConfiguration configuration) : ISeniorLabEvidenceService
{
    public async Task<SeniorLabCheck> CheckRetryAsync(CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        try
        {
            using var client = LoopbackOrderHttpClient.Create(navigation);
            var request = new CreateOrderRequest($"SENIOR-{Guid.NewGuid():N}", 2, 12.50m);
            var key = Guid.NewGuid().ToString("N");
            await Report(trace, "HTTP", "POST with a new idempotency key.", "POST con una clave de idempotencia nueva.");
            using var first = await PostWithKeyAsync(client, request, key, cancellationToken);
            await Report(trace, "HTTP", $"First POST returned {(int)first.StatusCode}.", $"El primer POST respondió {(int)first.StatusCode}.");
            using var replay = await PostWithKeyAsync(client, request, key, cancellationToken);
            await Report(trace, "HTTP", $"Same-key replay returned {(int)replay.StatusCode}; replay header: {replay.Headers.TryGetValues("Idempotency-Replayed", out var values) && values.Contains("true")}.", $"El reintento con la misma clave respondió {(int)replay.StatusCode}; encabezado de reintento: {replay.Headers.TryGetValues("Idempotency-Replayed", out var valuesEs) && valuesEs.Contains("true")}.");
            using var conflict = await PostWithKeyAsync(client, request with { Quantity = 3 }, key, cancellationToken);
            await Report(trace, "HTTP", $"Changed-body replay returned {(int)conflict.StatusCode}.", $"El reintento con otro cuerpo respondió {(int)conflict.StatusCode}.");
            if (first.StatusCode != HttpStatusCode.Created || replay.StatusCode != HttpStatusCode.Created
                || conflict.StatusCode != HttpStatusCode.Conflict
                || replay.Headers.GetValues("Idempotency-Replayed").SingleOrDefault() != "true")
                return new(false, "LIVE API: expected 201, replayed 201, and changed-payload 409.", DetailEs: "API REAL: se esperaban 201, 201 repetido y 409 con un cuerpo distinto.");

            var created = await first.Content.ReadFromJsonAsync<CreateOrderResponse>(cancellationToken);
            var repeated = await replay.Content.ReadFromJsonAsync<CreateOrderResponse>(cancellationToken);
            if (created is null || repeated?.Id != created.Id)
                return new(false, "LIVE API: the replay did not return the original order ID.", DetailEs: "API REAL: el reintento no devolvió el identificador de la orden original.");

            await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
            var orderCount = await database.Orders.CountAsync(order => order.Id == created.Id, cancellationToken);
            var intentCount = await database.OrderOutbox.CountAsync(entry => entry.OrderId == created.Id, cancellationToken);
            await Report(trace, "SQLITE", $"Stored rows for this order: {orderCount} order, {intentCount} outbox intent.", $"Filas guardadas para esta orden: {orderCount} orden y {intentCount} intención Outbox.");
            return orderCount == 1 && intentCount == 1
                ? new(true, $"LIVE HTTP + SQLITE: first POST 201; replay 201 with same ID {created.Id}; changed payload 409; one order and one outbox intent.", created.Id,
                    $"HTTP + SQLITE REALES: primer POST 201; reintento 201 con el mismo ID {created.Id}; cuerpo distinto 409; una orden y una intención Outbox.")
                : new(false, "LIVE SQLITE: expected one order and one durable intent.", DetailEs: "SQLITE REAL: se esperaba una orden y una intención durable.");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException or TaskCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Report(trace, "ERROR", "Local retry verification stopped before completion.", "La comprobación local de reintento se detuvo antes de terminar.", true);
            return new(false, "LIVE API: local HTTP or SQLite verification failed. Check the server URL and retry.", DetailEs: "API REAL: falló la comprobación HTTP o SQLite local. Revisa la URL del servidor y reintenta.");
        }
    }

    public async Task<SeniorLabCheck> CheckConcurrencyAsync(Guid orderId, CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        try
        {
            using var client = LoopbackOrderHttpClient.Create(navigation);
            await Report(trace, "HTTP", "PATCH quantity 3 with expected revision 1.", "PATCH de cantidad 3 con revisión esperada 1.");
            using var first = await client.PatchAsJsonAsync($"api/orders/{orderId}/quantity",
                new UpdateOrderQuantityRequest(3, 1), cancellationToken);
            await Report(trace, "HTTP", $"First PATCH returned {(int)first.StatusCode}.", $"El primer PATCH respondió {(int)first.StatusCode}.");
            using var stale = await client.PatchAsJsonAsync($"api/orders/{orderId}/quantity",
                new UpdateOrderQuantityRequest(4, 1), cancellationToken);
            await Report(trace, "HTTP", $"Stale PATCH with revision 1 returned {(int)stale.StatusCode}.", $"El PATCH obsoleto con revisión 1 respondió {(int)stale.StatusCode}.");
            using var readback = await client.GetAsync($"api/orders/{orderId}", cancellationToken);
            var order = await readback.Content.ReadFromJsonAsync<CreateOrderResponse>(cancellationToken);
            await Report(trace, "SQLITE", $"GET {(int)readback.StatusCode} read back quantity {order?.Quantity}, revision {order?.Revision}.", $"GET {(int)readback.StatusCode} leyó cantidad {order?.Quantity}, revisión {order?.Revision}.");
            var passed = first.StatusCode == HttpStatusCode.OK
                && stale.StatusCode == HttpStatusCode.Conflict
                && readback.StatusCode == HttpStatusCode.OK
                && order is { Quantity: 3, Revision: 2 };
            return new(passed, passed
                ? "LIVE HTTP + SQLITE: first PATCH 200 advanced revision to 2; stale PATCH 409; readback retained quantity 3."
                : "LIVE API: expected 200, stale 409, and unchanged revision-2 readback.", DetailEs: passed
                ? "HTTP + SQLITE REALES: primer PATCH 200 avanzó a revisión 2; PATCH obsoleto 409; la lectura conservó cantidad 3."
                : "API REAL: se esperaban 200, 409 para la revisión obsoleta y lectura sin cambios en revisión 2.");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException or TaskCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Report(trace, "ERROR", "Local concurrency verification stopped before completion.", "La comprobación local de concurrencia se detuvo antes de terminar.", true);
            return new(false, "LIVE API: concurrency check failed. Retry with a new order.", DetailEs: "API REAL: falló la comprobación de concurrencia. Reintenta con una orden nueva.");
        }
    }

    public async Task<SeniorLabCheck> CheckRecoveryAsync(Guid orderId, CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        if (configuration.GetValue("OrderOutbox:WorkerEnabled", false))
        {
            await Report(trace, "ERROR", "Optional worker is enabled; controlled recovery cannot run concurrently.", "El worker opcional está activo; la recuperación controlada no puede ejecutarse a la vez.", true);
            return new(false, "LIVE SQLITE: disable the optional outbox worker for this controlled recovery exercise, then restart the app.", DetailEs: "SQLITE REAL: desactiva el worker Outbox opcional para este ejercicio y reinicia la aplicación.");
        }

        // The failure is intentionally injected only into this lab call. No remote
        // broker or notification is involved; the actual intent and receipt are SQLite rows.
        var clock = new ExerciseClock();
        var sink = new FailOnceSink(deliverySink);
        var processor = new OrderOutboxProcessor(contextFactory, sink, clock, logger);
        await Report(trace, "LOCAL", "Invoking outbox processor with a sink that fails once; no remote delivery.", "Ejecutando el procesador Outbox con un receptor que falla una vez; sin entrega remota.");
        var failed = await processor.ProcessOrderAsync(orderId, sink, cancellationToken);
        await Report(trace, "SQLITE", $"First batch: {failed.Examined} examined, {failed.Delivered} delivered, {failed.Failed} failed; intent remains pending.", $"Primer lote: {failed.Examined} revisado, {failed.Delivered} entregado, {failed.Failed} fallido; la intención queda pendiente.");
        if (failed != new OutboxBatchResult(1, 0, 1))
            return new(false, "LIVE SQLITE: the controlled first delivery attempt was not recorded as pending.", DetailEs: "SQLITE REAL: el primer intento fallido no quedó registrado como pendiente.");

        clock.Advance(TimeSpan.FromSeconds(6));
        await Report(trace, "LOCAL", "Advanced the exercise clock 6 seconds past retry backoff; no real wait.", "Se avanzó el reloj del ejercicio 6 segundos tras la espera de reintento; sin espera real.");
        var recovered = await processor.ProcessOrderAsync(orderId, sink, cancellationToken);
        await Report(trace, "SQLITE", $"Second batch: {recovered.Examined} examined, {recovered.Delivered} delivered, {recovered.Failed} failed.", $"Segundo lote: {recovered.Examined} revisado, {recovered.Delivered} entregado, {recovered.Failed} fallido.");
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entry = await database.OrderOutbox.SingleOrDefaultAsync(item => item.OrderId == orderId, cancellationToken);
        var receipts = await database.OrderDeliveryReceipts.CountAsync(item => item.OrderId == orderId, cancellationToken);
        await Report(trace, "SQLITE", $"Persisted intent attempts: {entry?.AttemptCount}; processed: {entry?.ProcessedAtUtc is not null}; local receipts: {receipts}.", $"Intentos persistidos: {entry?.AttemptCount}; procesada: {entry?.ProcessedAtUtc is not null}; recibos locales: {receipts}.");
        var passed = recovered == new OutboxBatchResult(1, 1, 0)
            && entry is { AttemptCount: 2, ProcessedAtUtc: not null } && receipts == 1;
        return new(passed, passed
            ? "LIVE SQLITE + INJECTED FAILURE: first local handoff failed; persisted intent retried after backoff; one unique local receipt. No broker or remote notification ran."
            : "LIVE SQLITE: recovery did not produce one processed intent and one local receipt.", DetailEs: passed
            ? "SQLITE REAL + FALLO INYECTADO: falló la primera entrega local; la intención persistida se reintentó tras la espera; quedó un recibo local único. No hubo broker ni notificación remota."
            : "SQLITE REAL: la recuperación no produjo una intención procesada y un recibo local.");
    }

    private static async Task<HttpResponseMessage> PostWithKeyAsync(
        HttpClient client, CreateOrderRequest request, string key, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/orders")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(message, cancellationToken);
    }

    private static Task Report(Func<LabTraceEvent, Task>? trace, string source, string english, string spanish, bool error = false) =>
        trace?.Invoke(new LabTraceEvent(source, english, spanish, error)) ?? Task.CompletedTask;

    private sealed class FailOnceSink(IOrderDeliverySink inner) : IOrderDeliverySink
    {
        private bool failed;

        public Task DeliverAsync(Order order, CancellationToken cancellationToken = default)
        {
            if (!failed)
            {
                failed = true;
                throw new IOException("Controlled Senior laboratory failure");
            }
            return inner.DeliverAsync(order, cancellationToken);
        }
    }

    private sealed class ExerciseClock : TimeProvider
    {
        private DateTimeOffset now = TimeProvider.System.GetUtcNow();
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan duration) => now += duration;
    }
}
