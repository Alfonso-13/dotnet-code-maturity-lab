namespace DotnetCodeMaturityLab.Features.Orders;

/// <summary>
/// GitHub Pages has no HTTP server, SQLite, JWT, or background worker. This
/// browser-only state machine illustrates the same decisions without claiming
/// that any server contract or durable recovery was exercised.
/// </summary>
public sealed class StaticSeniorLabEvidenceService(CreateOrderService service, IOrderStore store)
    : ISeniorLabEvidenceService
{
    private readonly Dictionary<Guid, long> revisions = [];

    public async Task<SeniorLabCheck> CheckRetryAsync(CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        await Report(trace, "Creating one order with the domain service in browser memory.", "Creando una orden con el servicio de dominio en memoria del navegador.");
        var request = new CreateOrderRequest($"DEMO-SENIOR-{Guid.NewGuid():N}", 2, 12.50m);
        var created = await service.CreateAsync(request, cancellationToken);
        if (!created.IsSuccess || created.Order is null)
            return new(false, "PAGES SIMULATION: browser-memory order creation failed.", DetailEs: "SIMULACIÓN PAGES: falló la creación de la orden en memoria del navegador.");

        var stored = await store.FindAsync(created.Order.Id, cancellationToken);
        if (stored is null) return new(false, "PAGES SIMULATION: browser-memory readback failed.", DetailEs: "SIMULACIÓN PAGES: falló la lectura de la orden en memoria del navegador.");
        await Report(trace, $"Browser-memory store read back order {stored.Id}; no HTTP or SQLite ran.", $"El almacén en memoria leyó la orden {stored.Id}; no se ejecutaron HTTP ni SQLite.");
        revisions[stored.Id] = 1;
        // A replay and changed-body conflict are illustrated in browser state;
        // Pages cannot call the real idempotency endpoint or durable key table.
        await Report(trace, "Showing a same-key replay as the same browser order; 201 is illustrative.", "Mostrando el reintento con la misma clave como la misma orden en memoria; 201 es ilustrativo.");
        await Report(trace, "Showing a changed-body conflict; 409 is illustrative, not an HTTP response.", "Mostrando el conflicto por cambiar el cuerpo; 409 es ilustrativo, no una respuesta HTTP.");
        return new(true,
            $"PAGES SIMULATION: one browser-memory order {stored.Id}; same-key replay represents its original ID; changed payload represents 409. No HTTP or SQLite ran.",
            stored.Id,
            $"SIMULACIÓN PAGES: una orden en memoria {stored.Id}; el reintento con la misma clave representa su ID original y el cuerpo distinto representa 409. No se ejecutaron HTTP ni SQLite.");
    }

    public async Task<SeniorLabCheck> CheckConcurrencyAsync(Guid orderId, CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!revisions.TryGetValue(orderId, out var revision) || revision != 1)
            return new SeniorLabCheck(false, "PAGES SIMULATION: create a fresh browser-memory order first.", DetailEs: "SIMULACIÓN PAGES: crea primero una orden nueva en memoria del navegador.");
        await Report(trace, "Browser-only revision check accepted revision 1.", "La comprobación de revisión en navegador aceptó la revisión 1.");
        revisions[orderId] = 2;
        await Report(trace, "Revision advanced to 2 in memory; a second revision-1 update represents 409, without PATCH or SQLite.", "La revisión avanzó a 2 en memoria; un segundo cambio con revisión 1 representa 409, sin PATCH ni SQLite.");
        return new SeniorLabCheck(true,
            "PAGES SIMULATION: revision 1 advances to 2; a second update using revision 1 represents a conflict. No PATCH or SQLite write ran.",
            DetailEs: "SIMULACIÓN PAGES: la revisión 1 avanza a 2; un segundo cambio con revisión 1 representa un conflicto. No hubo PATCH ni escritura SQLite.");
    }

    public async Task<SeniorLabCheck> CheckRecoveryAsync(Guid orderId, CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!revisions.ContainsKey(orderId))
            return new SeniorLabCheck(false, "PAGES SIMULATION: create a browser-memory order first.", DetailEs: "SIMULACIÓN PAGES: crea primero una orden en memoria del navegador.");
        await Report(trace, "Illustrating one injected delivery failure in browser state; no worker ran.", "Representando un fallo de entrega inyectado en el navegador; no hubo worker.");
        await Report(trace, "Illustrating one successful local retry; no durable outbox, broker, or remote delivery ran.", "Representando un reintento local exitoso; no hubo Outbox durable, broker ni entrega remota.");
        return new SeniorLabCheck(true,
            "PAGES SIMULATION: injected first delivery failure, then a successful browser-only retry. No durable outbox, worker, broker, or remote notification ran.",
            DetailEs: "SIMULACIÓN PAGES: se representa un primer fallo de entrega y luego un reintento exitoso en el navegador. No hubo Outbox durable, worker, broker ni notificación remota.");
    }

    private static Task Report(Func<LabTraceEvent, Task>? trace, string english, string spanish) =>
        trace?.Invoke(new LabTraceEvent("SIMULATION", english, spanish)) ?? Task.CompletedTask;
}
