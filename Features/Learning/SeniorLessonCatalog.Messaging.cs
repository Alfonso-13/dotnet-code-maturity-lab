using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson MessagingOutbox(AppLanguage language) => Module("mensajeria-outbox",
        Step("mensajeria-outbox", 0, language,
            Code("SaveThenNotify.Example.cs", T(language, "CRASH WINDOW · DESIGN EXAMPLE", "VENTANA DE FALLO · EJEMPLO DE DISEÑO"), """
                await database.SaveChangesAsync(token);
                await notifier.SendAsync(order, token);
                // A crash between these calls leaves a saved order without intent.
                """, "bad-practice"),
            Code("SqliteOrderStore.cs", T(language, "ATOMIC INTENT · RUNNING CODE", "INTENCIÓN ATÓMICA · CÓDIGO REAL"), """
                database.Orders.Add(order);
                database.OrderOutbox.Add(new OrderOutboxEntry(order.Id));
                await database.SaveChangesAsync(cancellationToken);
                // EF Core commits both inserts in one local transaction.
                """, "good-practice"),
            "The Outbox records work to do; it does not claim that any external notification was delivered.",
            "Outbox registra trabajo pendiente; no afirma que se entregó una notificación externa."),
        Step("mensajeria-outbox", 1, language,
            Code("DirectCall.txt", T(language, "DIRECT HTTP · DESIGN OPTION", "HTTP DIRECTO · OPCIÓN DE DISEÑO"), """
                Order request waits for notification service.
                Benefit: simple synchronous outcome.
                Cost: latency and availability are coupled.
                """),
            Code("LocalOutbox.txt", T(language, "ASYNC HANDOFF · LOCAL IMPLEMENTATION", "ENTREGA ASÍNCRONA · IMPLEMENTACIÓN LOCAL"), """
                Order and pending intent share a SQLite commit.
                Processor handles a bounded batch later.
                Benefit: saved order survives a notification failure.
                Cost: delayed effect and retry monitoring.
                """),
            "Use a broker only if throughput, isolation, or consumers justify its operational cost. This app has no broker.",
            "Usa un broker solo si carga, aislamiento o consumidores justifican su costo operativo. Esta app no tiene broker."),
        Step("mensajeria-outbox", 2, language,
            Code("OrderOutboxEntry.cs", T(language, "DURABLE ENTRY · RUNNING CODE", "ENTRADA DURABLE · CÓDIGO REAL"), """
                public Guid OrderId { get; private set; }
                public DateTime? ProcessedAtUtc { get; private set; }
                public int AttemptCount { get; private set; }
                // No customer note or provider payload is stored here.
                """, "good-practice"),
            Code("OrderOutboxProcessor.cs", T(language, "BOUNDED BATCH · RUNNING CODE", "LOTE ACOTADO · CÓDIGO REAL"), """
                if (maxBatch is < 1 or > 50)
                    throw new ArgumentOutOfRangeException(nameof(maxBatch));
                var ids = await reader.OrderOutbox.AsNoTracking()
                    .Where(entry => entry.ProcessedAtUtc == null)
                    .Take(maxBatch)
                    .Select(entry => entry.Id)
                    .ToArrayAsync(cancellationToken);
                """, "good-practice"),
            "A bounded local processor prevents one pass from growing without limit. Multiple instances need a claim/lease strategy not implemented here.",
            "Un procesador local acotado evita un lote ilimitado. Varias instancias necesitan un mecanismo de reserva no implementado aquí."),
        Step("mensajeria-outbox", 3, language,
            Code("OrderOutboxProcessorTests.cs", T(language, "FAIL THEN RECOVER · RUNNING TEST", "FALLAR Y RECUPERAR · PRUEBA REAL"), """
                var failed = await failedProcessor.ProcessBatchAsync();
                Assert.Equal(new OutboxBatchResult(1, 0, 1), failed);

                var recovered = await recoveredProcessor.ProcessBatchAsync();
                Assert.Equal(new OutboxBatchResult(1, 1, 0), recovered);
                """, "good-practice"),
            Code("OrderOutboxProcessorTests.cs", T(language, "DUPLICATE TOLERANCE · RUNNING TEST", "TOLERANCIA A DUPLICADOS · PRUEBA REAL"), """
                // Receipt exists but the outbox entry is still pending.
                await sink.DeliverAsync(second.Order!);
                await recoveredProcessor.ProcessBatchAsync();
                Assert.Equal(2,
                    await database.OrderDeliveryReceipts.CountAsync());
                """, "good-practice"),
            "The receipt is unique per order. The transport may retry; the local business effect stays single.",
            "El recibo es único por orden. El transporte puede repetir; el efecto de negocio local queda único."),
        Step("mensajeria-outbox", 4, language,
            Code("OrderOutboxWorker.cs", T(language, "OPTIONAL WORKER · RUNNING CODE", "WORKER OPCIONAL · CÓDIGO REAL"), """
                using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
                do
                {
                    using var scope = scopeFactory.CreateScope();
                    await scope.ServiceProvider
                        .GetRequiredService<OrderOutboxProcessor>()
                        .ProcessBatchAsync(cancellationToken: stoppingToken);
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
                """, "good-practice"),
            Code("Program.cs", T(language, "EXPLICIT CONFIG · RUNNING CODE", "CONFIGURACIÓN EXPLÍCITA · CÓDIGO REAL"), """
                if (builder.Configuration.GetValue(
                    "OrderOutbox:WorkerEnabled", false))
                    builder.Services.AddHostedService<OrderOutboxWorker>();
                """, "good-practice"),
            "The default sink writes a SQLite receipt only. After three failures the entry needs manual review; the worker does not send email or publish RabbitMQ messages.",
            "El destino predeterminado solo guarda un recibo SQLite. Tras tres fallos la entrada requiere revisión manual; el worker no envía correo ni publica mensajes RabbitMQ."));
}
