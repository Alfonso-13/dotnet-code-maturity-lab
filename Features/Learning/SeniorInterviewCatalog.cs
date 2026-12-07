using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

/// <summary>
/// Two decision scenarios per Senior module. The readable answer order is
/// deliberately stable here; InterviewOptionOrder rotates it in each attempt.
/// Each explanation names the constraint that makes the chosen option defensible.
/// </summary>
public static class SeniorInterviewCatalog
{
    public static IReadOnlyList<InterviewQuestion> Get(AppLanguage language) =>
    [
        Q(language, "idempotencia", 0,
            "A client times out after POST /api/orders. What makes a retry safe?|El cliente agota el tiempo tras POST /api/orders. ¿Qué hace seguro el reintento?",
            "Repeat the same key and payload; return the stored result|Repetir clave y cuerpo; devolver el resultado guardado",
            "Retry with a new key each time|Reintentar siempre con una clave nueva",
            "Assume timeout means the order was not stored|Suponer que el timeout implica que no se guardó",
            "The server may have committed before the response was lost; the key binds one intent to one result.|El servidor pudo guardar antes de perder la respuesta; la clave vincula intención y resultado."),
        Q(language, "idempotencia", 1,
            "Two requests use one key with different order bodies. What is the contract?|Dos solicitudes usan una clave con cuerpos distintos. ¿Cuál es el contrato?",
            "Reject the changed request with 409|Rechazar la solicitud cambiada con 409",
            "Overwrite the first saved order|Sobrescribir la primera orden",
            "Return the first order as if the body matched|Devolver la primera orden como si coincidiera",
            "A persisted payload fingerprint prevents one key from silently representing two intents.|Una huella persistida impide que una clave represente dos intenciones."),
        Q(language, "concurrencia", 0,
            "Two clients read revision 1 and both update quantity. What should the second writer see?|Dos clientes leen revisión 1 y actualizan cantidad. ¿Qué debe ver el segundo?",
            "A conflict after the first conditional update wins|Un conflicto tras ganar la primera actualización condicional",
            "A silent overwrite of the first update|Una sobrescritura silenciosa",
            "A success response before the database write|Una respuesta exitosa antes de escribir",
            "Compare and advance the revision atomically so a stale writer cannot replace newer state.|Compara y avanza la revisión atómicamente para impedir reemplazos obsoletos."),
        Q(language, "concurrencia", 1,
            "Why save the order and outbox intent in one transaction?|¿Por qué guardar orden e intención Outbox en una transacción?",
            "Either both persist or neither persists|O persisten ambos o ninguno",
            "It guarantees an external email was delivered|Garantiza entrega de correo externo",
            "It removes the need for a delivery worker|Elimina la necesidad de un worker",
            "The local transaction protects the consistency boundary, not external delivery.|La transacción local protege consistencia, no entrega externa."),
        Q(language, "observabilidad", 0,
            "A request becomes slow. Which evidence should guide diagnosis first?|Una solicitud se vuelve lenta. ¿Qué evidencia guía el diagnóstico?",
            "Compare operation latency and failure outcomes against a baseline|Comparar latencia y fallos con una línea base",
            "Assume GC is the cause from one slow request|Suponer que GC es la causa por una solicitud",
            "Log every order body to find the slow one|Registrar todos los cuerpos de órdenes",
            "Bounded measurements distinguish symptoms without leaking customer data.|Las medidas acotadas distinguen síntomas sin filtrar datos del cliente."),
        Q(language, "observabilidad", 1,
            "Does an ActivitySource alone prove distributed tracing works?|¿Un ActivitySource por sí solo demuestra trazas distribuidas?",
            "No; a collector/exporter and cross-service context still need verification|No; falta verificar exportador y contexto entre servicios",
            "Yes; declaring the source automatically stores traces|Sí; declararlo almacena trazas automáticamente",
            "Yes; metrics replace all span context|Sí; las métricas sustituyen el contexto",
            "The local source emits spans, but this repository configures no exporter or remote service.|La fuente local emite spans, pero aquí no hay exportador ni servicio remoto."),
        Q(language, "runtime-rendimiento", 0,
            "What does awaiting an EF Core I/O call improve?|¿Qué mejora esperar una llamada I/O de EF Core?",
            "It frees the request thread while I/O is pending|Libera el hilo mientras espera I/O",
            "It makes the SQL query intrinsically faster|Acelera por sí mismo la consulta SQL",
            "It permits unbounded parallel database calls|Permite llamadas paralelas sin límite",
            "Async improves thread use during waiting; query shape and database work remain separate concerns.|Async mejora el uso del hilo durante la espera; la consulta sigue siendo otro problema."),
        Q(language, "runtime-rendimiento", 1,
            "A fan-out calls hundreds of dependencies at once. What comes before more parallelism?|Un fan-out llama cientos de dependencias. ¿Qué va antes de más paralelismo?",
            "Measure downstream capacity and apply a justified concurrency bound|Medir capacidad y aplicar un límite justificado",
            "Use Task.WhenAll without a bound|Usar Task.WhenAll sin límite",
            "Replace all async calls with .Result|Reemplazar async con .Result",
            "A measured bound prevents saturation; a local semaphore alone does not coordinate replicas.|Un límite medido previene saturación; un semáforo local no coordina réplicas."),
        Q(language, "resiliencia", 0,
            "The optional AI provider times out after an order is saved. What is safe?|El proveedor IA opcional agota el tiempo tras guardar una orden. ¿Qué es seguro?",
            "Keep the order and return a labeled, reviewable fallback|Conservar la orden y devolver un fallback identificado y revisable",
            "Delete the order because AI failed|Eliminar la orden porque falló IA",
            "Fabricate a successful provider response|Inventar una respuesta exitosa del proveedor",
            "Optional assistance must not acquire authority over durable domain state.|La asistencia opcional no debe controlar el estado durable del dominio."),
        Q(language, "resiliencia", 1,
            "A caller cancels while the provider call is pending. Should that become fallback?|El cliente cancela mientras espera al proveedor. ¿Debe ser fallback?",
            "No; propagate caller cancellation|No; propagar la cancelación del cliente",
            "Yes; hide all cancellation as provider failure|Sí; ocultar toda cancelación como fallo del proveedor",
            "Retry the canceled request forever|Reintentar indefinidamente",
            "Caller cancellation and provider timeout represent different outcomes and must be distinguished.|Cancelación del cliente y timeout del proveedor son resultados distintos."),
        Q(language, "mensajeria-outbox", 0,
            "A process crashes after committing an order but before delivery. What can recover?|El proceso cae tras guardar una orden y antes de entregar. ¿Qué permite recuperarse?",
            "A durable outbox intent saved in the same transaction|Una intención Outbox durable en la misma transacción",
            "A process-local event without storage|Un evento local sin persistencia",
            "A log message without a delivery worker|Un mensaje de log sin worker",
            "The pending intent survives process failure and can be retried later.|La intención pendiente sobrevive al proceso y puede reintentarse."),
        Q(language, "mensajeria-outbox", 1,
            "The worker crashes after delivery but before marking processed. What must the sink tolerate?|El worker cae tras entregar y antes de marcar procesado. ¿Qué debe tolerar el destino?",
            "A repeated delivery of the same message ID|Una entrega repetida del mismo ID",
            "Exactly-once network delivery by assumption|Entrega de red exactamente una vez por suposición",
            "Deleting the pending intent before delivery|Borrar la intención antes de entregar",
            "The local receipt uses a unique message ID; external sinks need their own deduplication contract.|El recibo local usa ID único; destinos externos necesitan deduplicación propia."),
        Q(language, "seguridad-api", 0,
            "A JWT is valid but lacks the operations scope. Which response is correct?|Un JWT es válido pero carece del scope de operaciones. ¿Qué respuesta corresponde?",
            "403 Forbidden|403 Forbidden",
            "401 Unauthorized for every denied caller|401 Unauthorized para todo rechazo",
            "200 because signature grants every operation|200 porque la firma concede todo",
            "Authentication succeeded but the authorization policy denied the missing scope.|La autenticación pasó, pero la política negó el scope faltante."),
        Q(language, "seguridad-api", 1,
            "You add request-timing middleware. Which design captures the protected route safely?|Agregas middleware para medir solicitudes. ¿Qué diseño registra la ruta protegida sin exponer datos?",
            "Run before endpoints, await next, and log bounded elapsed time without tokens or bodies|Ejecutar antes de endpoints, esperar next y registrar duración sin tokens ni cuerpos",
            "Register after endpoints and assume it wraps earlier work|Registrarlo después de endpoints y suponer que envuelve lo anterior",
            "Log the bearer token and full request body to debug every failure|Registrar token bearer y cuerpo completo para depurar cada fallo",
            "Middleware wraps downstream work in registration order. The timing snippet is illustrative; the local API has no custom timing middleware.|El middleware envuelve el trabajo posterior según el orden de registro. El ejemplo de tiempo es ilustrativo; la API local no instala ese middleware."),
        Q(language, "decisiones-arquitectura", 0,
            "When is a separate order service justified?|¿Cuándo se justifica separar órdenes en otro servicio?",
            "When measured capacity or independent ownership requires it|Cuando capacidad medida o propiedad independiente lo requiere",
            "Whenever a diagram has more than three boxes|Cuando un diagrama tiene más de tres cajas",
            "As soon as a single outbox table exists|En cuanto existe una tabla Outbox",
            "A split adds network and consistency costs; first show a pressure it resolves.|Separar agrega costos de red y consistencia; primero demuestra la presión que resuelve."),
        Q(language, "decisiones-arquitectura", 1,
            "What does the local outbox ADR deliberately avoid claiming?|¿Qué evita afirmar el ADR de Outbox local?",
            "That a broker or remote notification is already proven|Que ya se demostró un broker o notificación remota",
            "That local SQLite receipts are testable|Que se prueban recibos SQLite locales",
            "That the decision has revisit triggers|Que la decisión tiene disparadores de revisión",
            "The current evidence covers one application and database, not a distributed topology.|La evidencia actual cubre una app y base, no una topología distribuida."),
        Q(language, "azure-escalabilidad", 0,
            "Will adding HTTP replicas fix this SQLite bottleneck?|¿Agregar réplicas HTTP arregla este cuello de botella SQLite?",
            "No; shared storage and worker ownership need redesign first|No; primero hay que rediseñar almacenamiento y propiedad del worker",
            "Yes; replica count removes database contention|Sí; las réplicas eliminan contención",
            "Yes; a health endpoint makes storage distributed|Sí; health vuelve distribuido el almacenamiento",
            "The current file and worker are local; scale-out cannot be inferred from healthy HTTP processes.|El archivo y worker son locales; procesos saludables no prueban escala horizontal."),
        Q(language, "azure-escalabilidad", 1,
            "What proves a proposed Azure rollout is safe?|¿Qué demuestra que un despliegue Azure propuesto es seguro?",
            "Measured load, migration ownership, rollback, and failover evidence|Carga medida, propiedad de migración, rollback y prueba de failover",
            "A cloud diagram alone|Solo un diagrama de nube",
            "A passing local liveness check alone|Solo liveness local en verde",
            "This repository has local checks; it has not deployed or measured Azure behavior.|Aquí hay pruebas locales; Azure aún no se desplegó ni midió."),
        Q(language, "azure-escalabilidad", 2,
            "Two local runs show similar throughput with one and four clients, but concurrent p95 varies widely. What is the next defensible step?|Dos pruebas locales muestran throughput similar con uno y cuatro clientes, pero p95 concurrente varía mucho. ¿Qué sigue?",
            "Inspect database waits and traces, then repeat a controlled workload before choosing a scaling change|Inspeccionar esperas de la base y trazas, y repetir carga controlada antes de cambiar la escala",
            "Claim SQLite fsync is proven to be the cause|Afirmar que fsync de SQLite ya está probado como causa",
            "Deploy four HTTP replicas and expect four times the throughput|Desplegar cuatro réplicas HTTP y esperar cuatro veces el throughput",
            "The probe verifies local behavior and exposes a latency question; it neither isolates the cause nor measures Azure.|La prueba verifica conducta local y plantea una pregunta de latencia; no aísla la causa ni mide Azure."),
        Q(language, "ia-operacion", 0,
            "What should gate a paid model before production?|¿Qué debe condicionar un modelo de pago antes de producción?",
            "Budget, privacy review, evaluation set, and failure controls|Presupuesto, privacidad, evaluación y controles de fallo",
            "A successful response from one example note|Una respuesta exitosa de una nota",
            "Putting the API key in the browser|Poner la clave en el navegador",
            "One bounded adapter call is not a monetary budget or model-quality evaluation.|Una llamada acotada no es presupuesto monetario ni evaluación de calidad."),
        Q(language, "ia-operacion", 1,
            "The provider fails after the order is saved. Which evidence should be recorded?|El proveedor falla tras guardar. ¿Qué evidencia debe registrarse?",
            "A labeled fallback and unchanged order, without logging customer text|Fallback identificado y orden intacta, sin registrar texto del cliente",
            "A fabricated model success|Un éxito de modelo inventado",
            "The full note and API key in telemetry|La nota y clave completas en telemetría",
            "Provider failure must remain observable while domain state and secrets remain protected.|El fallo debe ser observable sin alterar dominio ni exponer secretos.")
    ];

    private static InterviewQuestion Q(
        AppLanguage language, string slug, int ordinal, string prompt,
        string correct, string wrongOne, string wrongTwo, string explanation)
    {
        var plan = SeniorCurriculum.Get(slug);
        var module = LearningLevelCatalog.Get("senior").Modules
            .First(item => item.Slugs.Contains(slug, StringComparer.OrdinalIgnoreCase));
        var reason = Pair(explanation).Get(language);
        return new(slug, module.Title.Get(language), Pair(prompt).Get(language),
            [new(Pair(correct).Get(language), true, reason),
             new(Pair(wrongOne).Get(language), false, reason),
             new(Pair(wrongTwo).Get(language), false, reason)],
            plan.InterviewQuestions[ordinal].Get(language), plan.Decision.Get(language));
    }

    private static LocalizedText Pair(string value)
    {
        var parts = value.Split('|', 2);
        return new(parts[0], parts[1]);
    }
}
