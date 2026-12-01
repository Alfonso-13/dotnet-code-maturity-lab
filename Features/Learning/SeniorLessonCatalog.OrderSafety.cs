using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson Idempotency(AppLanguage language) => Module("idempotencia",
        Step("idempotencia", 0, language,
            Code("Retry.Before.cs", T(language, "UNSAFE CLIENT", "CLIENTE INSEGURO"), """
                // The first response is lost after the server saved the order.
                await client.PostAsJsonAsync("/api/orders", request);
                await client.PostAsJsonAsync("/api/orders", request);
                // Two independent creates may have happened.
                """, "bad-practice"),
            Code("ClientExample.cs", T(language, "KEYED CLIENT", "CLIENTE CON CLAVE"), """
                using var retry = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
                {
                    Content = JsonContent.Create(request)
                };
                retry.Headers.Add("Idempotency-Key", clientIntentId);
                await client.SendAsync(retry);
                // A retry must reuse the same key and the same order data.
                """, "good-practice"),
            "A timeout does not prove the server failed. The client must keep the same key across its retry.",
            "Un timeout no prueba que falló el servidor. El cliente debe conservar la misma clave al reintentar."),
        Step("idempotencia", 1, language,
            Code("SameIntent.http", T(language, "SAME INTENT", "MISMA INTENCIÓN"), """
                POST /api/orders
                Idempotency-Key: checkout-123
                { "productCode": "MONITOR-24", "quantity": 2, "unitPrice": 100 }

                POST /api/orders
                Idempotency-Key: checkout-123
                { "productCode": "MONITOR-24", "quantity": 2, "unitPrice": 100 }
                // Same intent: return the original order and Location.
                """),
            Code("ChangedIntent.http", T(language, "DIFFERENT INTENT", "INTENCIÓN DISTINTA"), """
                POST /api/orders
                Idempotency-Key: checkout-123
                { "productCode": "MONITOR-24", "quantity": 3, "unitPrice": 100 }
                // Same key, changed body: 409 ProblemDetails.
                """),
            "A business-unique product code is not a request key: two legitimate orders may contain the same product.",
            "Un código de producto único no es una clave de solicitud: dos órdenes válidas pueden contener el mismo producto."),
        Step("idempotencia", 2, language,
            Code("OrderRequestKey.cs", T(language, "DURABLE KEY", "CLAVE DURABLE"), """
                public sealed class OrderRequestKey
                {
                    public string Key { get; private set; } = "";
                    public string Fingerprint { get; private set; } = "";
                    public Guid OrderId { get; private set; }
                }
                // Key is the primary key in SQLite.
                """, "good-practice"),
            Code("OrderIdempotencyService.cs", T(language, "ATOMIC COMMIT", "COMMIT ATÓMICO"), """
                await using var transaction =
                    await database.Database.BeginTransactionAsync(token);
                database.Orders.Add(created);
                database.OrderRequestKeys.Add(
                    new OrderRequestKey(key, fingerprint, created.Id));
                await database.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
                """, "good-practice"),
            "The key and order must share a commit. A key inserted after the order leaves a crash window for duplicates.",
            "La clave y la orden deben compartir commit. Insertar la clave después deja una ventana de fallo para duplicados."),
        Step("idempotencia", 3, language,
            Code("OrderEndpointsTests.cs", T(language, "HTTP EVIDENCE", "EVIDENCIA HTTP"), """
                Assert.Equal(HttpStatusCode.Created, first.StatusCode);
                Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
                Assert.Equal(firstOrder.Id, replayedOrder.Id);
                Assert.Equal(HttpStatusCode.Conflict, changedBody.StatusCode);
                Assert.Single(all!);
                """, "good-practice"),
            Code("OrderEndpointsTests.cs", T(language, "COMPETING ARRIVALS", "LLEGADAS SIMULTÁNEAS"), """
                var responses = await Task.WhenAll(
                    SendAsync(), SendAsync());
                // Both responses identify the same durable order.
                """, "good-practice"),
            "A green response alone is weak evidence; compare IDs and durable row count after concurrent calls.",
            "Una respuesta exitosa no basta; compara IDs y cantidad de filas durables tras llamadas simultáneas."),
        Step("idempotencia", 4, language,
            Code("OrderEndpoints.cs", T(language, "REPLAY CONTRACT", "CONTRATO DE REPETICIÓN"), """
                if (outcome.Replayed)
                    httpContext.Response.Headers["Idempotency-Replayed"] = "true";

                var saved = CreateOrderResponse.FromOrder(outcome.Order!);
                return Results.Created($"/api/orders/{saved.Id}", saved);
                """, "good-practice"),
            null,
            "This local contract has no key expiry or distributed store. State those limits before proposing it for production.",
            "Este contrato local no tiene vencimiento de claves ni almacén distribuido. Declara esos límites antes de proponerlo en producción."));

    private static ModuleLesson Concurrency(AppLanguage language) => Module("concurrencia",
        Step("concurrencia", 0, language,
            Code("Race.Before.txt", T(language, "TWO READERS", "DOS LECTORES"), """
                Reader A: GET order -> quantity 1, revision 1
                Reader B: GET order -> quantity 1, revision 1
                A writes quantity 2.
                B writes quantity 3 using stale revision 1.
                // Without a condition, B silently overwrites A.
                """, "bad-practice"),
            Code("Race.After.txt", T(language, "EXPLICIT CONFLICT", "CONFLICTO EXPLÍCITO"), """
                A: PATCH quantity 2, expectedRevision 1 -> 200, revision 2
                B: PATCH quantity 3, expectedRevision 1 -> 409
                B must reload revision 2 before making a new decision.
                """, "good-practice"),
            "Optimistic concurrency detects stale intent; it does not decide whose business change is preferable.",
            "La concurrencia optimista detecta intención obsoleta; no decide qué cambio de negocio conviene."),
        Step("concurrencia", 1, language,
            Code("LastWriteWins.Example.cs", T(language, "LAST WRITE WINS", "GANA LA ÚLTIMA"), """
                order.Quantity = request.Quantity;
                await database.SaveChangesAsync(token);
                // No expected version is checked.
                """, "bad-practice"),
            Code("UpdateOrderQuantityService.cs", T(language, "CONDITIONAL UPDATE", "ACTUALIZACIÓN CONDICIONAL"), """
                var changed = await database.Orders
                    .Where(order => order.Id == id &&
                                    order.Revision == request.ExpectedRevision)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(order => order.Quantity, request.Quantity)
                        .SetProperty(order => order.Revision,
                            request.ExpectedRevision + 1), token);
                if (changed == 0)
                    return new(UpdateOrderQuantityStatus.Conflict, null);
                """, "good-practice"),
            "A 409 asks the caller to reload. Blindly retrying a stale update would erase the competing decision.",
            "Un 409 pide recargar. Reintentar a ciegas una actualización obsoleta borraría la decisión competidora."),
        Step("concurrencia", 2, language,
            Code("Order.cs", T(language, "APPLICATION TOKEN", "TOKEN DE APLICACIÓN"), """
                public long Revision { get; private set; }
                // New orders start at revision 1.
                """, "good-practice"),
            Code("OrderRevision.cs", T(language, "LEGACY ROWS", "FILAS HEREDADAS"), """
                migrationBuilder.AddColumn<long>(
                    name: "Revision",
                    table: "Orders",
                    type: "INTEGER",
                    nullable: false,
                    defaultValue: 1L);
                """, "good-practice"),
            "SQLite does not generate SQL Server rowversion values. The application increments this token in the conditional update.",
            "SQLite no genera rowversion de SQL Server. La aplicación incrementa este token en la actualización condicional."),
        Step("concurrencia", 3, language,
            Code("OrderEndpointsTests.cs", T(language, "RACE TEST", "PRUEBA DE CARRERA"), """
                var responses = await Task.WhenAll(
                    client.PatchAsJsonAsync(route,
                        new UpdateOrderQuantityRequest(2, 1)),
                    client.PatchAsJsonAsync(route,
                        new UpdateOrderQuantityRequest(3, 1)));
                // Exactly one 200, one 409, and revision 2 in SQLite.
                """, "good-practice"),
            null,
            "Assert both HTTP outcomes and the database result. Scheduling alone does not prove conflict handling.",
            "Comprueba ambas respuestas HTTP y el resultado en base de datos. La simultaneidad por sí sola no prueba el manejo del conflicto."),
        Step("concurrencia", 4, language,
            Code("Boundary.Example.cs", T(language, "DATABASE BOUNDARY", "LÍMITE DE BASE DE DATOS"), """
                // Persist the state change before calling an external service.
                await database.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
                // A later notification needs a durable recovery plan.
                """, "good-practice"),
            null,
            "Never keep a SQLite transaction open while waiting on an external provider. The outbox module addresses that gap.",
            "No mantengas abierta una transacción SQLite mientras esperas a un proveedor externo. El módulo Outbox aborda ese vacío."));

    private static ModuleLesson Observability(AppLanguage language) => Module("observabilidad",
        Step("observabilidad", 0, language,
            Code("OrderIdempotencyService.cs", T(language, "TRACE", "TRAZA"), """
                using var activity =
                    OrderTelemetry.Activities.StartActivity("order.create");
                // The operation spans the key lookup and durable write.
                """, "good-practice"),
            Code("OrderTelemetry.cs", T(language, "OUTCOME", "RESULTADO"), """
                Activity.Current?.SetTag("orders.outcome", outcome);
                // created, replayed, or key-conflict
                """, "good-practice"),
            "A trace needs an exporter and context propagation to follow work across processes; this local span proves neither.",
            "Una traza necesita exportador y propagación de contexto para seguir procesos; este span local no prueba ninguna de las dos."),
        Step("observabilidad", 1, language,
            Code("Logging.Before.cs", T(language, "SENSITIVE LOG", "LOG SENSIBLE"), """
                logger.LogInformation("Create request: {Body}", request);
                // Product and future customer fields may enter retained logs.
                """, "bad-practice"),
            Code("OrderIdempotencyService.cs", T(language, "SAFE EVENT", "EVENTO SEGURO"), """
                logger.LogInformation(
                    "Order creation replayed; no new order was written");
                // No key, product, request body, or AI secret is logged.
                """, "good-practice"),
            "Logs describe events; avoid high-cardinality or sensitive values when a bounded outcome answers the question.",
            "Los logs describen eventos; evita valores sensibles o de cardinalidad alta si basta un resultado acotado."),
        Step("observabilidad", 2, language,
            Code("OrderTelemetry.cs", T(language, "METRIC", "MÉTRICA"), """
                private static readonly Counter<long> Operations =
                    Meter.CreateCounter<long>("orders.operations");
                Operations.Add(1,
                    new KeyValuePair<string, object?>("operation", operation),
                    new KeyValuePair<string, object?>("outcome", outcome));
                """, "good-practice"),
            null,
            "Count bounded outcomes. Do not put order IDs or idempotency keys in metric tags.",
            "Cuenta resultados acotados. No pongas IDs de órdenes ni claves de idempotencia en etiquetas métricas."),
        Step("observabilidad", 3, language,
            Code("Incident.txt", T(language, "DIAGNOSIS", "DIAGNÓSTICO"), """
                HTTP 409 + orders.outcome=revision-conflict
                  -> stale client revision, not a database outage
                HTTP 201 + orders.outcome=replayed
                  -> saved order returned, no second row
                Rising p95 latency -> compare API, SQL, and provider timings;
                  inspect the slow query and reproduce under controlled load.
                Change one suspected cause, then measure against the baseline.
                """),
            Code("Boundary.txt", T(language, "LIMIT", "LÍMITE"), """
                Local logs, ActivitySource, and Meter are present.
                Exporter, retention, alerting, and distributed propagation
                are not configured in this portfolio service.
                No controlled production load or measured speedup is claimed.
                """),
            "Compare a slow request with a baseline and isolate API, SQL, and dependency time before choosing a fix. The repository does not prove a production speedup.",
            "Compara la solicitud lenta con una línea base y separa tiempos de API, SQL y dependencias antes de elegir una solución. El repositorio no demuestra una mejora de velocidad en producción."),
        Step("observabilidad", 4, language,
            Code("Verification.txt", T(language, "CHECKLIST", "LISTA DE COMPROBACIÓN"), """
                1. Reproduce a duplicate request with one key.
                2. Inspect the 201 response and replay header.
                3. Count one durable order in SQLite.
                4. Inspect the bounded operation outcome.
                """),
            null,
            "A green UI animation is a teaching aid. HTTP, durable state, and emitted signals are the evidence.",
            "Una animación verde ayuda a enseñar. HTTP, estado durable y señales emitidas son la evidencia."));
}
