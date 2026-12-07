using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

/// <summary>
/// Defines the learning outcomes shared by Senior lessons and interview cases.
/// Runtime evidence is limited to the implemented local API/SQLite behavior;
/// Pages illustrates the decisions with an explicitly labeled simulation.
/// </summary>
public static class SeniorCurriculum
{
    public static IReadOnlyList<CurriculumModulePlan> Modules { get; } =
    [
        Module("idempotencia",
            T("Make repeated order requests produce one business outcome.", "Haz que solicitudes repetidas de órdenes produzcan un solo resultado de negocio."),
            T("An idempotency key identifies one client intent; a payload fingerprint prevents key reuse for a different order.", "Una clave de idempotencia identifica una intención del cliente; una huella del cuerpo impide reutilizarla para otra orden."),
            ["Trace duplicate POSTs and a lost response|Sigue POST duplicados y una respuesta perdida",
             "Compare request deduplication with business uniqueness|Compara deduplicación de solicitudes con unicidad de negocio",
             "Design a durable key, fingerprint, and response contract|Diseña clave, huella y contrato de respuesta durables",
             "Test same-key replay, mismatched payload, and concurrent arrivals|Prueba repetición de clave, cuerpo distinto y llegadas concurrentes",
             "Create one order and return the original result on a safe replay|Crea una orden y devuelve el resultado original en una repetición segura"],
            "A retry is safe only when its repeated effect is defined and verified.|Un reintento es seguro solo cuando su efecto repetido está definido y comprobado.",
            "Send the same request twice and a changed payload with the same key; inspect durable state and HTTP responses.|Envía dos veces la misma solicitud y un cuerpo distinto con la misma clave; inspecciona estado durable y respuestas HTTP.",
            "How do you prevent two simultaneous requests with the same key from creating two orders?|¿Cómo evitas que dos solicitudes simultáneas con la misma clave creen dos órdenes?",
            "What should happen when a key is reused with a different order body?|¿Qué debe ocurrir cuando se reutiliza una clave con un cuerpo de orden distinto?"),
        Module("concurrencia",
            T("Protect an order update against competing writers and partial commits.", "Protege una actualización de orden ante escrituras competidoras y commits parciales."),
            T("Optimistic concurrency detects a stale write; a transaction protects one consistency boundary.", "La concurrencia optimista detecta una escritura obsoleta; una transacción protege un límite de consistencia."),
            ["Reproduce two readers changing the same order|Reproduce dos lectores que cambian la misma orden",
             "Compare last-write-wins with a concurrency conflict|Compara última escritura ganadora con un conflicto de concurrencia",
             "Use an application-managed token compatible with SQLite|Usa un token gestionado por la aplicación compatible con SQLite",
             "Assert one saved update and one documented conflict|Comprueba una actualización guardada y un conflicto documentado",
             "Keep external calls outside the database transaction|Deja llamadas externas fuera de la transacción de base de datos"],
            "SQLite does not generate SQL Server rowversion values.|SQLite no genera valores rowversion de SQL Server.",
            "Run competing updates and prove which state survived without silently overwriting the other.|Ejecuta actualizaciones competidoras y demuestra qué estado quedó sin sobrescribir silenciosamente el otro.",
            "When should a stale write fail instead of being retried automatically?|¿Cuándo debe fallar una escritura obsoleta en vez de reintentarse automáticamente?",
            "Where must the transaction end before an external notification starts?|¿Dónde debe terminar la transacción antes de iniciar una notificación externa?"),
        Module("observabilidad",
            T("Explain an order failure from correlated evidence instead of guessing.", "Explica un fallo de orden mediante evidencia correlacionada en vez de adivinar."),
            T("Logs describe events, metrics show trends, and traces connect work across boundaries.", "Los logs describen eventos, las métricas muestran tendencias y las trazas conectan trabajo entre límites."),
            ["Trace one request through validation, persistence, and notification|Sigue una solicitud por validación, persistencia y notificación",
             "Compare a useful signal with noisy or sensitive logging|Compara una señal útil con logs ruidosos o sensibles",
             "Design correlation, latency, and failure measurements|Diseña correlación, latencia y mediciones de fallo",
             "Force a failure and locate its cause without logging secrets|Provoca un fallo y encuentra su causa sin registrar secretos",
             "Explain recovery from a trace and durable order state|Explica la recuperación usando una traza y el estado durable de la orden"],
            "An animation or a success message is not operational evidence.|Una animación o un mensaje de éxito no son evidencia operativa.",
            "Correlate a failed request with its order state and distinguish validation from a dependency outage.|Correlaciona una solicitud fallida con el estado de su orden y distingue validación de caída de dependencia.",
            "Which signal tells you whether latency came from the API, database, or notification dependency?|¿Qué señal indica si la latencia vino de la API, base de datos o dependencia de notificación?",
            "How would you correlate a failed order without logging its customer note?|¿Cómo correlacionarías una orden fallida sin registrar su nota del cliente?"),
        Module("runtime-rendimiento",
            T("Diagnose a slow order path before changing concurrency or memory behavior.", "Diagnostica un flujo lento de órdenes antes de cambiar concurrencia o memoria."),
            T("Asynchronous I/O, CPU parallelism, allocation pressure, and resource ownership are different problems.", "I/O asíncrono, paralelismo de CPU, presión de asignaciones y propiedad de recursos son problemas distintos."),
            ["Distinguish pending I/O from a blocked thread|Distingue I/O pendiente de un hilo bloqueado",
             "Compare bounded parallel work with unbounded fan-out|Compara trabajo paralelo acotado con expansión sin límite",
             "Use cancellation and dispose owned resources|Usa cancelación y libera recursos propios",
             "Measure latency, allocation rate, and LOH pressure before pooling|Mide latencia, asignaciones y presión de LOH antes de reutilizar buffers",
             "Choose Span or Memory for synchronous or asynchronous views and release owned resources|Elige Span o Memory para vistas síncronas o asíncronas y libera recursos propios"],
            "A faster-looking implementation needs measurements and a safe load limit.|Una implementación que parece más rápida necesita mediciones y un límite seguro de carga.",
            "Diagnose a controlled slow request and justify one measured improvement without starving other requests.|Diagnostica una solicitud lenta controlada y justifica una mejora medida sin saturar otras solicitudes.",
            "When does Task.Run help CPU work, and why is it not a fix for slow database I/O?|¿Cuándo ayuda Task.Run al trabajo de CPU y por qué no arregla I/O lento de base de datos?",
            "What heap evidence distinguishes allocation pressure from a retained-object leak?|¿Qué evidencia del heap distingue presión de asignaciones de una fuga por objetos retenidos?"),
        Module("resiliencia",
            T("Contain an external failure without multiplying order side effects.", "Contén un fallo externo sin multiplicar efectos de la orden."),
            T("Timeouts, cancellation, retries, and circuit breakers answer different failure modes.", "Timeouts, cancelación, reintentos y circuit breakers responden a fallos distintos."),
            ["Reproduce a slow or failed notification dependency|Reproduce una dependencia de notificación lenta o fallida",
             "Compare fail-fast, retry, and queued recovery|Compara fallo rápido, reintento y recuperación en cola",
             "Bound attempts and preserve the order contract|Acota intentos y conserva el contrato de órdenes",
             "Test timeout, cancellation, and duplicate-safe recovery|Prueba timeout, cancelación y recuperación sin duplicados",
             "Keep a failed notification visible for later action|Mantén visible una notificación fallida para actuar después"],
            "Never retry a side-effecting POST merely because a client library offers retries.|Nunca reintentes un POST con efectos solo porque una biblioteca ofrece reintentos.",
            "Inject a dependency timeout and prove the order and retry records remain consistent.|Inyecta un timeout de dependencia y demuestra que orden y registros de reintento permanecen consistentes.",
            "When does a circuit breaker help more than another retry?|¿Cuándo ayuda más un circuit breaker que otro reintento?",
            "Why would a Polly retry policy still need an idempotent create contract?|¿Por qué una política de reintento con Polly aún necesitaría un contrato de creación idempotente?"),
        Module("mensajeria-outbox",
            T("Deliver order notifications reliably without claiming exactly-once transport.", "Entrega notificaciones de órdenes de forma confiable sin afirmar transporte exactamente una vez."),
            T("An outbox records intent with the order; consumers must tolerate repeated delivery.", "Un outbox registra la intención junto con la orden; los consumidores deben tolerar entregas repetidas."),
            ["Trace a crash between saving an order and notifying|Sigue un fallo entre guardar una orden y notificar",
             "Compare direct HTTP with a durable asynchronous handoff|Compara HTTP directo con entrega asíncrona durable",
             "Design an outbox record and bounded local worker|Diseña un registro outbox y un worker local acotado",
             "Restart a failed consumer and reject duplicate effects|Reinicia un consumidor fallido y evita efectos duplicados",
             "Explain when a real broker is worth its operational cost|Explica cuándo un broker real justifica su costo operativo"],
            "A local background worker proves local recovery, not RabbitMQ or distributed delivery.|Un worker local demuestra recuperación local, no RabbitMQ ni entrega distribuida.",
            "Save an order and outbox entry atomically, stop the worker, then resume and verify one business notification.|Guarda orden y outbox de forma atómica, detén el worker, reanúdalo y comprueba una sola notificación de negocio.",
            "Why can a consumer receive the same message twice even after the publisher succeeded?|¿Por qué un consumidor puede recibir dos veces el mismo mensaje aunque el publicador haya tenido éxito?",
            "When would a broker be preferable to the local outbox worker?|¿Cuándo sería preferible un broker al worker local de outbox?"),
        Module("seguridad-api",
            T("Protect a distinct order operation without breaking the open learning lab.", "Protege una operación de órdenes distinta sin romper el laboratorio abierto."),
            T("Identity, policy authorization, abuse limits, and secret handling require separate controls.", "Identidad, autorización por políticas, límites de abuso y manejo de secretos requieren controles distintos."),
            ["Trace a protected request through authentication and policy|Sigue una solicitud protegida por autenticación y política",
             "Compare auth outcomes and trace custom middleware order|Compara resultados auth y sigue el orden del middleware propio",
             "Design a local credential and permission test boundary|Diseña un límite local para probar credencial y permiso",
             "Assert 401, 403, and rate-limit behavior through HTTP|Comprueba 401, 403 y límites de solicitudes mediante HTTP",
             "Keep credentials out of browser assets and logs|Mantén credenciales fuera de recursos del navegador y logs"],
            "The current open order endpoint is not retroactively protected by a lesson example.|El endpoint abierto actual no queda protegido retroactivamente por un ejemplo educativo.",
            "Exercise a separate protected operation with valid, missing, and insufficient credentials.|Ejecuta una operación protegida distinta con credenciales válidas, ausentes e insuficientes.",
            "Why can a valid token still produce 403 instead of 401?|¿Por qué un token válido puede producir 403 en vez de 401?",
            "How would you time requests without logging credentials or bodies?|¿Cómo medirías solicitudes sin registrar credenciales ni cuerpos?"),
        Module("decisiones-arquitectura",
            T("Record one justified boundary decision for the order flow.", "Registra una decisión de límites justificada para el flujo de órdenes."),
            T("An architecture decision names constraints, alternatives, consequences, and reversal cost.", "Una decisión de arquitectura nombra restricciones, alternativas, consecuencias y costo de revertir."),
            ["Identify the pressure that might justify a service split|Identifica la presión que podría justificar dividir servicios",
             "Compare a modular monolith with a separate notification service|Compara monolito modular con servicio de notificaciones separado",
             "Document the decision and its rejected alternative|Documenta la decisión y la alternativa descartada",
             "Check that code and tests enforce the chosen boundary|Comprueba que código y pruebas sostienen el límite elegido",
             "Explain when the simpler architecture remains sufficient|Explica cuándo la arquitectura más simple sigue siendo suficiente"],
            "Project count is not evidence that a system is well partitioned.|La cantidad de proyectos no demuestra que un sistema esté bien dividido.",
            "Write an ADR for keeping or splitting notifications and connect every claim to observable constraints.|Escribe un ADR para mantener o separar notificaciones y conecta cada afirmación con restricciones observables.",
            "What evidence would make you split this modular monolith into services?|¿Qué evidencia te haría dividir este monolito modular en servicios?",
            "Which constraints would favor REST, gRPC, or a broker after a service split?|¿Qué restricciones favorecerían REST, gRPC o un broker tras dividir servicios?"),
        Module("azure-escalabilidad",
            T("Choose a scaling and deployment path from measured constraints.", "Elige una ruta de escala y despliegue desde restricciones medidas."),
            T("Capacity, availability, cost, and operational ownership constrain cloud choices.", "Capacidad, disponibilidad, costo y responsabilidad operativa limitan las opciones de nube."),
            ["Observe local throughput and resource bottlenecks|Observa rendimiento local y cuellos de botella de recursos",
             "Compare vertical scale, replicas, and queued work|Compara escala vertical, réplicas y trabajo en cola",
             "Design configuration, health checks, and deployment rollback|Diseña configuración, health checks y reversión de despliegue",
             "Test the local behavior that deployment depends on|Prueba la conducta local de la que depende el despliegue",
             "State what Azure behavior has not been deployed or measured|Indica qué conducta Azure no se ha desplegado ni medido"],
            "A cloud diagram is a design artifact, not proof of availability.|Un diagrama de nube es un artefacto de diseño, no prueba de disponibilidad.",
            "Defend one deployment option with measured load, a failure scenario, and an explicit cost assumption.|Defiende una opción de despliegue con carga medida, un fallo y una suposición explícita de costo.",
            "When does adding replicas fail to fix a database bottleneck?|¿Cuándo agregar réplicas no arregla un cuello de botella de base de datos?",
            "Which local measurement supports your proposed scaling choice?|¿Qué medición local respalda la opción de escala propuesta?",
            "What can a small concurrent probe establish, and which cause still needs investigation?|¿Qué demuestra una prueba concurrente pequeña y qué causa aún requiere investigación?"),
        Module("ia-operacion",
            T("Operate optional AI assistance within privacy, reliability, and budget limits.", "Opera asistencia IA opcional con límites de privacidad, confiabilidad y presupuesto."),
            T("Provider latency, invalid output, cost, and data exposure are operational risks around the existing AI boundary.", "Latencia del proveedor, salida inválida, costo y exposición de datos son riesgos operativos alrededor del límite IA existente."),
            ["Trace one suggestion without granting the model domain authority|Sigue una sugerencia sin dar autoridad de dominio al modelo",
             "Compare deterministic fallback with an external provider result|Compara fallback determinista con resultado de proveedor externo",
             "Design budget, rate, privacy, and review gates|Diseña límites de presupuesto, tasa, privacidad y revisión",
             "Force timeout, invalid output, and cancellation in tests|Provoca timeout, salida inválida y cancelación en pruebas",
             "Preserve the order when the provider is unavailable|Conserva la orden cuando el proveedor no está disponible"],
            "AI operational evidence must distinguish a fake, a Pages simulation, and a configured provider call.|La evidencia operativa IA debe distinguir fake, simulación Pages y llamada a proveedor configurado.",
            "Apply safe provider limits and prove a failed suggestion cannot change the saved order.|Aplica límites seguros al proveedor y demuestra que una sugerencia fallida no cambia la orden guardada.",
            "Which measurements and safeguards justify enabling a paid model in production?|¿Qué mediciones y protecciones justifican habilitar un modelo de pago en producción?",
            "What should the order flow do when the provider times out after consuming its budget?|¿Qué debe hacer el flujo de órdenes cuando el proveedor excede el tiempo tras consumir su presupuesto?")
    ];

    public static CurriculumModulePlan Get(string slug) =>
        Modules.First(module => module.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    private static CurriculumModulePlan Module(
        string slug, LocalizedText objective, LocalizedText decision,
        IReadOnlyList<string> perspectivePairs, string hintPair,
        string exercisePair, string firstInterviewPair, string secondInterviewPair,
        string? thirdInterviewPair = null) =>
        new(slug, objective, perspectivePairs.Take(3).Select(Pair).ToArray(), decision,
            perspectivePairs.Select((pair, index) =>
                new CurriculumPerspectiveDefinition(
                    new[] { "understand", "compare", "design", "verify", "integrate" }[index],
                    Pair(new[] { "Understand|Entiende", "Compare|Compara", "Design|Diseña", "Verify|Comprueba", "Integrate|Integra" }[index]),
                    Pair(pair))).ToArray(),
            Pair(hintPair), Pair(exercisePair), thirdInterviewPair is null
                ? [Pair(firstInterviewPair), Pair(secondInterviewPair)]
                : [Pair(firstInterviewPair), Pair(secondInterviewPair), Pair(thirdInterviewPair)]);

    private static LocalizedText Pair(string pair)
    {
        var parts = pair.Split('|', 2);
        return new(parts[0], parts[1]);
    }

    private static LocalizedText T(string english, string spanish) => new(english, spanish);
}
