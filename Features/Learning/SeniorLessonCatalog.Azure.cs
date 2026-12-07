using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson AzureScaling(AppLanguage language) => Module("azure-escalabilidad",
        Step("azure-escalabilidad", 0, language,
            Code("OrderTelemetry.cs", T(language, "LOCAL SIGNAL · RUNNING CODE", "SEÑAL LOCAL · CÓDIGO REAL"), """
                Duration.Record(
                    Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds,
                    tags);
                // Bound tags to operation and outcome; do not record order data.
                """, "good-practice"),
            Code("ScalingDecision.md", T(language, "BEFORE CHOOSING AZURE · DESIGN", "ANTES DE ELEGIR AZURE · DISEÑO"), """
                Local probe: 20 verified scenarios with 1 vs 4 clients.
                Throughput stayed near 4.4 scenarios/s; concurrent p95 varied.
                Next: inspect DB waits, CPU, and traces before choosing Azure.
                Define an availability target and a monthly cost ceiling.
                """),
            "Two small local runs show similar throughput with one and four clients, but variable tail latency. They do not identify a cause or measure Azure.",
            "Dos pruebas locales pequeñas muestran throughput similar con uno y cuatro clientes, pero latencia extrema variable. No identifican la causa ni miden Azure."),
        Step("azure-escalabilidad", 1, language,
            Code("ScalingOptions.md", T(language, "OPTIONS · DESIGN", "OPCIONES · DISEÑO"), """
                Larger instance: simple, but one failure domain remains.
                More replicas: HTTP capacity rises; SQLite file contention does not vanish.
                Queue: absorbs bursts; adds delay, retry, and ownership costs.
                """),
            Code("SqliteBoundary.md", T(language, "CURRENT STORAGE · RUNNING LIMIT", "ALMACENAMIENTO ACTUAL · LÍMITE REAL"), """
                One local SQLite file serves the teaching application.
                The outbox processor has no cross-instance lease.
                Do not share this file or run the worker across replicas.
                """),
            "Replicas can increase request capacity while leaving the database as the bottleneck. Choose storage and worker ownership before scaling out.",
            "Las réplicas pueden aumentar capacidad HTTP sin resolver el cuello de botella de la base. Decide almacenamiento y propiedad del worker antes de escalar."),
        Step("azure-escalabilidad", 2, language,
            Code("Program.cs", T(language, "CONFIGURED WORKER · RUNNING CODE", "WORKER CONFIGURADO · CÓDIGO REAL"), """
                if (builder.Configuration.GetValue("OrderOutbox:WorkerEnabled", false))
                    builder.Services.AddHostedService<OrderOutboxWorker>();
                """, "good-practice"),
            Code("DeploymentPlan.md", T(language, "DEPLOYMENT GATE · DESIGN", "CONDICIÓN DE DESPLIEGUE · DISEÑO"), """
                Build once; promote the same artifact.
                Keep secrets in server-side configuration.
                Apply migrations once before serving traffic.
                Give a distributed worker a lease before replicas start.
                Roll back application code without losing committed orders.
                """),
            "A cloud resource diagram cannot prove a safe rollout. State who runs migrations and who owns each background task.",
            "Un diagrama de nube no demuestra un despliegue seguro. Indica quién ejecuta migraciones y quién controla cada tarea en segundo plano."),
        Step("azure-escalabilidad", 3, language,
            Code("Program.cs", T(language, "LIVENESS · RUNNING CODE", "PROCESO VIVO · CÓDIGO REAL"), """
                app.MapHealthChecks("/health/live",
                    new HealthCheckOptions { Predicate = _ => false });
                """, "good-practice"),
            Code("Program.cs", T(language, "READINESS · RUNNING CODE", "PREPARACIÓN · CÓDIGO REAL"), """
                app.MapHealthChecks("/health/ready", new HealthCheckOptions {
                    Predicate = registration => registration.Tags.Contains("ready")
                });
                // The ready check verifies the local SQLite connection.
                """, "good-practice"),
            "Liveness answers whether the process runs; readiness checks whether this instance can reach its local database. Neither proves end-to-end availability.",
            "Liveness indica si el proceso vive; readiness comprueba acceso a la base local. Ninguno demuestra disponibilidad integral."),
        Step("azure-escalabilidad", 4, language,
            Code("OrderEndpointsTests.cs", T(language, "LOCAL HTTP EVIDENCE · RUNNING TEST", "EVIDENCIA HTTP LOCAL · PRUEBA REAL"), """
                Assert.Equal(HttpStatusCode.OK,
                    (await client.GetAsync("/health/live")).StatusCode);
                Assert.Equal(HttpStatusCode.OK,
                    (await client.GetAsync("/health/ready")).StatusCode);
                """, "good-practice"),
            Code("AzureEvidence.md", T(language, "NOT YET DEMONSTRATED", "AÚN NO DEMOSTRADO"), """
                Local HTTP/SQLite: sequential and concurrent probes recorded.
                No Azure deployment, load balancer, shared database,
                distributed lease, rollout, rollback, or failover test exists.
                GitHub Pages runs a static browser simulation only.
                """),
            "Defend a deployment option with measured limits and a failure scenario; label all Azure behavior as a proposal until it is exercised.",
            "Defiende una opción con límites medidos y un fallo previsto; marca la conducta Azure como propuesta hasta probarla."));
}
