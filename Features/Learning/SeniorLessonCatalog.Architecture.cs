using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson ArchitectureDecision(AppLanguage language) => Module("decisiones-arquitectura",
        Step("decisiones-arquitectura", 0, language,
            Code("0001-keep-order-flow-local.md", T(language, "CURRENT PRESSURE", "PRESIÓN ACTUAL"), """
                One order API + one SQLite database + one local Outbox.
                The evidence covers duplicate requests, revision conflicts,
                and local recovery. It does not show a separate scaling need.
                """),
            Code("SplitTrigger.md", T(language, "REVISIT TRIGGER · DESIGN CRITERION", "DISPARADOR · CRITERIO DE DISEÑO"), """
                Revisit if measured load requires independent consumers,
                a second team owns notifications, or an external sink
                needs guarantees the local processor cannot provide.
                """),
            "State the constraint before naming a pattern. A service split needs an actual ownership or capacity pressure.",
            "Declara la restricción antes de nombrar un patrón. Separar servicios requiere una presión real de propiedad o capacidad."),
        Step("decisiones-arquitectura", 1, language,
            Code("DirectCall.md", T(language, "DIRECT CALL · ALTERNATIVE", "LLAMADA DIRECTA · ALTERNATIVA"), """
                + Few moving parts and immediate result.
                - Create request waits for the notification dependency.
                - Crash after saving but before calling loses the intent.
                """),
            Code("0001-keep-order-flow-local.md", T(language, "LOCAL OUTBOX · CHOSEN", "OUTBOX LOCAL · ELEGIDA"), """
                + Order and intent share one transaction.
                + Failure/recovery can be tested without external services.
                - Delivery is delayed; retries and dead letters need ownership.
                """, "good-practice"),
            "A broker would add network and duplicate-delivery failures. Choose it only after the expected benefit is measurable.",
            "Un broker agregaría fallos de red y entregas duplicadas. Elígelo cuando el beneficio esperado sea medible."),
        Step("decisiones-arquitectura", 2, language,
            Code("IOrderStore.cs", T(language, "PERSISTENCE PORT · RUNNING CODE", "PUERTO DE PERSISTENCIA · CÓDIGO REAL"), """
                public interface IOrderStore
                {
                    Task AddAsync(Order order,
                        CancellationToken cancellationToken = default);
                    Task<Order?> FindAsync(Guid id,
                        CancellationToken cancellationToken = default);
                }
                """, "good-practice"),
            Code("OrderOutboxProcessor.cs", T(language, "DELIVERY PORT · RUNNING CODE", "PUERTO DE ENTREGA · CÓDIGO REAL"), """
                public interface IOrderDeliverySink
                {
                    Task DeliverAsync(Order order,
                        CancellationToken cancellationToken = default);
                }
                """, "good-practice"),
            "Ports make the decision reversible in code; they do not make a network split free.",
            "Los puertos hacen reversible la decisión en código; no vuelven gratuita una división por red."),
        Step("decisiones-arquitectura", 3, language,
            Code("OrderOutboxProcessorTests.cs", T(language, "BOUNDARY EVIDENCE · RUNNING TEST", "EVIDENCIA DEL LÍMITE · PRUEBA REAL"), """
                Assert.Equal(new OutboxBatchResult(1, 0, 1), failed);
                Assert.Equal(new OutboxBatchResult(1, 1, 0), recovered);
                Assert.Equal(2, await database.OrderDeliveryReceipts.CountAsync());
                """, "good-practice"),
            Code("0001-keep-order-flow-local.md", T(language, "UNPROVEN CLAIM", "AFIRMACIÓN NO PROBADA"), """
                No broker is installed.
                No remote notification is delivered.
                No multi-instance lease exists.
                """),
            "A passing local test proves the local boundary only. Document what distributed behavior remains untested.",
            "Una prueba local demuestra solo el límite local. Documenta qué conducta distribuida no está probada."),
        Step("decisiones-arquitectura", 4, language,
            Code("0001-keep-order-flow-local.md", T(language, "DECISION RECORD", "REGISTRO DE DECISIÓN"), """
                Decision: keep one application and one database.
                Revisit: measured load, independent team ownership,
                or a real external delivery requirement.
                Evidence needed: latency, throughput, failure and recovery time.
                """),
            Code("CommunicationOptions.md", T(language, "COMMUNICATION · DESIGN OPTIONS", "COMUNICACIÓN · OPCIONES DE DISEÑO"), """
                REST: request/response when the caller needs an answer.
                gRPC: typed request/response when both services support it.
                Broker: asynchronous delivery with extra operations and
                  duplicate-message handling.
                Current app: in-process calls + SQLite Outbox; no remote
                  service, gRPC endpoint, or broker is deployed.
                """),
            "Choose a transport from latency, coupling, ownership, and failure requirements. These are design comparisons, not running integrations. Clean Architecture, Repository, and CQRS belong to the later Architecture stage.",
            "Elige el transporte según latencia, acoplamiento, propiedad y fallos. Son comparaciones de diseño, no integraciones ejecutadas. Clean Architecture, Repository y CQRS corresponden a la etapa Architecture posterior."));
}
