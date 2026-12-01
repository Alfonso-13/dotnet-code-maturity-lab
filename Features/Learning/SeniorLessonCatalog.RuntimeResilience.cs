using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson RuntimePerformance(AppLanguage language) => WithMemoryViews(Module("runtime-rendimiento",
        Step("runtime-rendimiento", 0, language,
            Code("BlockedRequest.Example.cs", T(language, "BLOCKED THREAD · DESIGN EXAMPLE", "HILO BLOQUEADO · EJEMPLO DE DISEÑO"), """
                // Blocking on async I/O keeps a request thread occupied.
                Order? order = store.FindAsync(id).Result;
                """, "bad-practice"),
            Code("SqliteOrderStore.cs", T(language, "ASYNC DATABASE I/O · RUNNING CODE", "I/O ASÍNCRONO · CÓDIGO REAL"), """
                await using var database =
                    await contextFactory.CreateDbContextAsync(cancellationToken);
                return await database.Orders.AsNoTracking()
                    .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
                """, "good-practice"),
            "Await frees the request thread while I/O is pending; it does not make the SQLite query itself faster.",
            "Await libera el hilo mientras espera I/O; no acelera por sí mismo la consulta SQLite."),
        Step("runtime-rendimiento", 1, language,
            Code("UnboundedFanOut.Example.cs", T(language, "UNBOUNDED · DESIGN EXAMPLE", "SIN LÍMITE · EJEMPLO DE DISEÑO"), """
                await Task.WhenAll(orderIds.Select(id => FetchAsync(id, token)));
                // A large batch may saturate connections and downstream capacity.
                """, "bad-practice"),
            Code("BoundedFanOut.Example.cs", T(language, "BOUNDED · DESIGN EXAMPLE", "ACOTADO · EJEMPLO DE DISEÑO"), """
                using var gate = new SemaphoreSlim(maxConcurrentRequests);
                async Task FetchOneAsync(Guid id)
                {
                    await gate.WaitAsync(token);
                    try { await FetchAsync(id, token); }
                    finally { gate.Release(); }
                }
                await Task.WhenAll(orderIds.Select(FetchOneAsync));
                """, "good-practice"),
            "A bound must come from capacity measurements; a semaphore is not a substitute for backpressure across replicas.",
            "El límite debe surgir de medidas de capacidad; un semáforo no sustituye el control de presión entre réplicas."),
        Step("runtime-rendimiento", 2, language,
            Code("SqliteOrderStore.cs", T(language, "CANCELLATION · RUNNING CODE", "CANCELACIÓN · CÓDIGO REAL"), """
                public async Task<Order?> FindAsync(
                    Guid id, CancellationToken cancellationToken = default)
                {
                    await using var database =
                        await contextFactory.CreateDbContextAsync(cancellationToken);
                    return await database.Orders.AsNoTracking()
                        .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
                }
                """, "good-practice"),
            Code("LostCancellation.Example.cs", T(language, "LOST SIGNAL · DESIGN EXAMPLE", "SEÑAL PERDIDA · EJEMPLO DE DISEÑO"), """
                // The client disconnected, but the database work cannot stop.
                return await store.FindAsync(id, CancellationToken.None);
                """, "bad-practice"),
            "Cancellation is cooperative. Pass the request token through every I/O boundary that supports it.",
            "La cancelación es cooperativa. Pasa el token de la solicitud por cada límite I/O que lo acepte."),
        Step("runtime-rendimiento", 3, language,
            Code("OrderTelemetry.cs", T(language, "TIMING · RUNNING CODE", "DURACIÓN · CÓDIGO REAL"), """
                private static readonly Histogram<double> Duration =
                    Meter.CreateHistogram<double>(
                        "orders.operation.duration", unit: "ms");
                Duration.Record(
                    Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds,
                    tags);
                """, "good-practice"),
            Code("AllocationProbe.Example.cs", T(language, "ALLOCATION PROBE · DESIGN EXAMPLE", "SONDA DE ASIGNACIONES · EJEMPLO DE DISEÑO"), T(language, """
                // A large temporary byte[] may enter the Large Object Heap (LOH).
                // This sample measures allocated bytes, not LOH use or GC pauses.
                static long MeasureAllocation(int length)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    byte[] payload = new byte[length];
                    GC.KeepAlive(payload);
                    return GC.GetAllocatedBytesForCurrentThread() - before;
                }
                // Profile heap allocations and Gen2 collections under load
                // before deciding whether reuse or pooling is worth its cost.
                """, """
                // Un byte[] temporal grande puede entrar al Large Object Heap (LOH).
                // Esto mide bytes asignados, no uso de LOH ni pausas de GC.
                static long MeasureAllocation(int length)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    byte[] payload = new byte[length];
                    GC.KeepAlive(payload);
                    return GC.GetAllocatedBytesForCurrentThread() - before;
                }
                // Perfila asignaciones y recolecciones Gen2 bajo carga
                // antes de decidir si reutilizar o agrupar buffers conviene.
                """)),
            "Large Object Heap allocations can contribute to Gen2 collections. Neither a latency histogram nor one allocation count proves the cause; profile under representative load.",
            "Las asignaciones en LOH pueden contribuir a recolecciones Gen2. Un histograma de latencia o un conteo aislado no prueban la causa; perfila con carga representativa."),
        Step("runtime-rendimiento", 4, language,
            Code("SqliteOrderStore.cs", T(language, "RESOURCE OWNERSHIP · RUNNING CODE", "PROPIEDAD DE RECURSOS · CÓDIGO REAL"), """
                await using var database =
                    await contextFactory.CreateDbContextAsync(cancellationToken);
                // The operation owns this DbContext and disposes it asynchronously.
                """, "good-practice"),
            Code("NotificationHook.Example.cs", T(language, "DELEGATE BOUNDARY · DESIGN EXAMPLE", "LÍMITE CON DELEGADO · EJEMPLO DE DISEÑO"), """
                Func<Order, CancellationToken, Task> notify = sender.SendAsync;
                // A delegate can inject one behavior; durable delivery still
                // needs an outbox and cannot be inferred from this callback.
                """),
            "Dispose owned contexts and unsubscribe from long-lived events. A retained observer is a possible leak; confirm the retaining path with a heap profile. Span is synchronous; Memory can cross an await while its buffer stays valid.",
            "Libera los contextos propios y cancela suscripciones a eventos longevos. Un observador retenido puede causar una fuga; confirma la referencia con un perfil del heap. Span es síncrono; Memory puede cruzar await mientras su buffer siga válido.")), language);

    private static ModuleLesson WithMemoryViews(ModuleLesson lesson, AppLanguage language)
    {
        var steps = lesson.Steps.ToArray();
        var step = steps[4];
        steps[4] = step with
        {
            CodeVariants =
            [
                new(T(language, "Memory views", "Vistas de memoria"),
                    Code("Span.Example.cs", T(language, "SPAN · SYNCHRONOUS DESIGN EXAMPLE", "SPAN · EJEMPLO SÍNCRONO DE DISEÑO"), T(language, """
                        // Span<T> views existing contiguous data without copying it.
                        static void StampHeader(byte[] buffer)
                        {
                            if (buffer.Length < 4) throw new ArgumentException();
                            Span<byte> header = buffer.AsSpan(0, 4);
                            "ORDR"u8.CopyTo(header);
                        }
                        // Use ReadOnlySpan<T> when mutation is unnecessary.
                        // A Span<T> view cannot be retained across await.
                        """, """
                        // Span<T> ve datos contiguos existentes sin copiarlos.
                        static void StampHeader(byte[] buffer)
                        {
                            if (buffer.Length < 4) throw new ArgumentException();
                            Span<byte> header = buffer.AsSpan(0, 4);
                            "ORDR"u8.CopyTo(header);
                        }
                        // Usa ReadOnlySpan<T> si no necesitas modificar datos.
                        // No conserves una vista Span<T> a través de await.
                        """)),
                    Code("Memory.Example.cs", T(language, "MEMORY · ASYNC DESIGN EXAMPLE", "MEMORY · EJEMPLO ASÍNCRONO DE DISEÑO"), T(language, """
                        // Memory<T> can be passed to an asynchronous API.
                        static async Task SendAsync(Stream stream, byte[] buffer,
                            int count, CancellationToken token)
                        {
                            Memory<byte> payload = buffer.AsMemory(0, count);
                            await stream.WriteAsync(payload, token);
                        }
                        // Keep the backing buffer valid until the task completes.
                        // Use ReadOnlyMemory<T> if callers should not mutate it.
                        """, """
                        // Memory<T> puede usarse en una API asíncrona.
                        static async Task SendAsync(Stream stream, byte[] buffer,
                            int count, CancellationToken token)
                        {
                            Memory<byte> payload = buffer.AsMemory(0, count);
                            await stream.WriteAsync(payload, token);
                        }
                        // Conserva el buffer hasta completar la tarea.
                        // Usa ReadOnlyMemory<T> si nadie debe modificarlo.
                        """))),
                new(T(language, "Resource ownership", "Propiedad de recursos"), step.Left, step.Right),
                new(T(language, "Retained event handler", "Manejador de evento retenido"),
                    Code("OrderObserver.Before.Example.cs", T(language, "SUBSCRIPTION LEAK · DESIGN EXAMPLE", "FUGA POR SUSCRIPCIÓN · EJEMPLO DE DISEÑO"), """
                        // A long-lived publisher keeps this observer reachable.
                        public sealed class OrderObserver(OrderEvents events)
                        {
                            public void Start() => events.Created += OnCreated;
                            private void OnCreated(object? sender, EventArgs args) { }
                            // No unsubscribe: the observer remains referenced.
                        }
                        // Inspect heap roots before calling retention a leak.
                        """, "bad-practice"),
                    Code("OrderObserver.After.Example.cs", T(language, "EXPLICIT RELEASE · DESIGN EXAMPLE", "LIBERACIÓN EXPLÍCITA · EJEMPLO DE DISEÑO"), """
                        // The owner releases the subscription when work ends.
                        public sealed class OrderObserver : IDisposable
                        {
                            private readonly OrderEvents events;
                            public OrderObserver(OrderEvents events)
                            {
                                this.events = events;
                                events.Created += OnCreated;
                            }
                            private void OnCreated(object? sender, EventArgs args) { }
                            public void Dispose() => events.Created -= OnCreated;
                        }
                        // Verify in a heap profile that the observer is released.
                        """, "good-practice"))
            ],
            DefaultCodeVariantIndex = 0
        };
        return lesson with { Steps = steps };
    }

    private static ModuleLesson Resilience(AppLanguage language) => Module("resiliencia",
        Step("resiliencia", 0, language,
            Code("GeminiAiOrderSuggestionService.cs", T(language, "BOUNDED PROVIDER · RUNNING CODE", "PROVEEDOR ACOTADO · CÓDIGO REAL"), """
                using var timeout =
                    CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                using var response = await client.SendAsync(
                    request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                """, "good-practice"),
            null,
            "The provider timeout is distinct from caller cancellation; only the former should become a fallback.",
            "El timeout del proveedor es distinto de la cancelación del cliente; solo el primero debe generar fallback."),
        Step("resiliencia", 1, language,
            Code("GeminiAiOrderSuggestionService.cs", T(language, "FALLBACK · RUNNING CODE", "FALLBACK · CÓDIGO REAL"), """
                catch (Exception exception) when (
                    exception is HttpRequestException or JsonException
                    or OperationCanceledException)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return Fallback(language);
                }
                """, "good-practice"),
            Code("NoFallback.Example.cs", T(language, "COUPLED FAILURE · DESIGN EXAMPLE", "FALLO ACOPLADO · EJEMPLO DE DISEÑO"), """
                // Do not roll back a saved order because optional AI failed.
                await provider.SuggestAsync(note, token);
                await store.SaveAsync(order, token);
                """, "bad-practice"),
            "A fallback must be visible and reviewable. It must not silently pretend a provider answered.",
            "El fallback debe ser visible y revisable. No debe fingir que respondió un proveedor."),
        Step("resiliencia", 2, language,
            Code("Retry.Before.cs", T(language, "UNSAFE RETRY · DESIGN EXAMPLE", "REINTENTO INSEGURO · EJEMPLO DE DISEÑO"), """
                // A lost response does not prove POST failed.
                await RetryThreeTimesAsync(() =>
                    client.PostAsJsonAsync("/api/orders", request));
                """, "bad-practice"),
            Code("OrderEndpoints.cs", T(language, "RETRY CONTRACT · RUNNING CODE", "CONTRATO DE REINTENTO · CÓDIGO REAL"), """
                var keyHeader = httpContext.Request.Headers["Idempotency-Key"];
                // A repeated valid key returns the original order;
                // changed request data with that key returns 409.
                """, "good-practice"),
            "A bounded retry still needs an idempotent effect, backoff, and a reason to retry that failure mode.",
            "Un reintento acotado aún necesita efecto idempotente, espera entre intentos y un fallo que justifique repetir."),
        Step("resiliencia", 3, language,
            Code("GeminiAiOrderSuggestionServiceTests.cs", T(language, "FAULT TEST · RUNNING TEST", "PRUEBA DE FALLO · PRUEBA REAL"), """
                var handler = new AsyncHandler((_, token) =>
                    throw new OperationCanceledException("Provider timed out", token));
                var result = await CreateService(handler)
                    .SuggestAsync("Deliver after 5 PM", AppLanguage.English);
                Assert.True(result.IsFallback);
                """, "good-practice"),
            Code("GeminiAiOrderSuggestionServiceTests.cs", T(language, "CALLER CANCEL · RUNNING TEST", "CANCELACIÓN DEL CLIENTE · PRUEBA REAL"), """
                var handler = new AsyncHandler(async (_, token) =>
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, token);
                    return new HttpResponseMessage(HttpStatusCode.OK);
                });
                using var cancellation = new CancellationTokenSource();
                cancellation.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    CreateService(handler).SuggestAsync("Deliver after 5 PM",
                        AppLanguage.English, cancellation.Token));
                """, "good-practice"),
            "The timeout test uses a fake handler. It verifies adapter behavior, not an actual provider outage.",
            "La prueba de timeout usa un handler falso. Comprueba el adaptador, no una caída real del proveedor."),
        Step("resiliencia", 4, language,
            Code("Recovery.txt", T(language, "RECOVERY DECISION", "DECISIÓN DE RECUPERACIÓN"), """
                Saved order: keep its ID and revision.
                Optional AI timeout: return a labeled reviewable fallback.
                Notification failure: retain a durable pending intent.
                A local outbox can prove recovery; it is not a broker.
                """),
            Code("ResiliencePolicy.md", T(language, "POLLY · DESIGN OPTION", "POLLY · OPCIÓN DE DISEÑO"), """
                Polly is not configured in this repository.
                Candidate remote call: measured timeout, bounded retry with
                backoff for transient failures, then a circuit breaker only
                if repeated failures justify failing fast.
                Never replay a non-idempotent write just because a policy can.
                Prove behavior with fault injection before enabling it.
                """),
            "Polly can express retry and circuit-breaker policies, but this app implements only its own bounded local recovery. A library does not make side effects safe or prove a production outage was handled.",
            "Polly puede expresar políticas de reintento y circuit breaker, pero esta app solo implementa su recuperación local acotada. Una biblioteca no vuelve seguros los efectos ni demuestra que se manejó una caída real."));
}
