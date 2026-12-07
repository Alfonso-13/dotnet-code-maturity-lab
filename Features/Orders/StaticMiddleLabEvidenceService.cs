namespace DotnetCodeMaturityLab.Features.Orders;

/// <summary>Pages has no API or SQLite; this is an explicitly labeled walkthrough.</summary>
public sealed class StaticMiddleLabEvidenceService(CreateOrderService service, IOrderStore store) : IMiddleLabEvidenceService
{
    public async Task<MiddleLabEvidence> VerifyAsync(CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        // Pages cannot host HTTP endpoints or SQLite. Execute the same domain service
        // against the browser store and label the result as a simulation.
        await Report("Creating an order with the domain service in browser memory.", "Creando una orden con el servicio de dominio en memoria del navegador.");
        var result = await service.CreateAsync(new CreateOrderRequest(
            $"DEMO-{Guid.NewGuid():N}", 2, 12.50m), cancellationToken);
        if (!result.IsSuccess || result.Order is null) return new(false, "DEMO SIMULATION: order creation failed.");
        await Report($"Domain service created order {result.Order.Id}; no HTTP request ran.", $"El servicio de dominio creó la orden {result.Order.Id}; no hubo petición HTTP.");
        var saved = await store.FindAsync(result.Order.Id, cancellationToken);
        var countBefore = await store.CountAsync(cancellationToken);
        await Report(saved is null ? "Browser-memory readback found no order." : "Browser-memory store returned the order.", saved is null ? "La lectura en memoria no encontró la orden." : "El almacén en memoria devolvió la orden.", saved is null);
        var invalid = await service.CreateAsync(new CreateOrderRequest("", 0, 0), cancellationToken);
        var countAfter = await store.CountAsync(cancellationToken);
        await Report($"Invalid input rejected: {!invalid.IsSuccess}; browser order count unchanged: {countBefore == countAfter}. No SQLite ran.", $"Entrada inválida rechazada: {!invalid.IsSuccess}; cantidad de órdenes sin cambios: {countBefore == countAfter}. No se ejecutó SQLite.");
        var passed = saved?.Id == result.Order.Id && saved.Subtotal == 25m && !invalid.IsSuccess && countBefore == countAfter;
        return new(passed, passed
            ? "DEMO SIMULATION: domain service created and read back an order in browser memory; invalid input changed no data. No HTTP or SQLite was used."
            : "DEMO SIMULATION: browser-memory validation failed.");

        Task Report(string english, string spanish, bool error = false) =>
            trace?.Invoke(new LabTraceEvent("SIMULATION", english, spanish, error)) ?? Task.CompletedTask;
    }
}
