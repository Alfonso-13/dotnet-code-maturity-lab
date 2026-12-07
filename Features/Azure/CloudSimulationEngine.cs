namespace DotnetCodeMaturityLab.Features.Azure;

public enum CloudScenario
{
    NormalRequest,
    ConcurrentTraffic,
    HorizontalScaling,
    DatabaseFailure,
    DeliveryFailure,
    RetryRecovery,
    UnauthorizedRequest,
    AiIntegration
}

public enum CloudResourceState { Available, Processing, Degraded, Failed }

public sealed record CloudStep(
    string From, string To, string Channel, string English, string Spanish,
    CloudResourceState State = CloudResourceState.Processing,
    int Requests = 0, int Errors = 0, int QueueDelta = 0, int LatencyMs = 0);

public sealed record CloudEvent(int Sequence, DateTimeOffset RecordedAtUtc, CloudStep Step);

/// <summary>
/// A deterministic teaching model. It never calls Azure or the order API, so every
/// metric and status produced here must be presented as simulated evidence.
/// </summary>
public sealed class CloudSimulationEngine
{
    private readonly List<CloudStep> plan = [];
    private readonly List<CloudEvent> events = [];
    private readonly Dictionary<string, CloudResourceState> states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> operations = new(StringComparer.Ordinal);
    private readonly List<int> latencies = [];
    private int cursor;

    public CloudScenario Scenario { get; private set; } = CloudScenario.NormalRequest;
    public int Instances { get; private set; } = 1;
    public int Requests { get; private set; }
    public int Errors { get; private set; }
    public int QueueDepth { get; private set; }
    public int P95LatencyMs => latencies.Count == 0 ? 0 : latencies.Order().ElementAt((int)Math.Ceiling(latencies.Count * .95) - 1);
    public bool CanAdvance => cursor < plan.Count;
    public IReadOnlyList<CloudEvent> Events => events;
    public IReadOnlyDictionary<string, CloudResourceState> States => states;
    public IReadOnlyDictionary<string, int> Operations => operations;
    public CloudStep? CurrentStep => events.Count == 0 ? null : events[^1].Step;

    public CloudSimulationEngine() => Reset(CloudScenario.NormalRequest, 1);

    public void Reset(CloudScenario scenario, int instances)
    {
        Scenario = scenario;
        Instances = Math.Clamp(instances, 1, 3);
        Requests = Errors = QueueDepth = cursor = 0;
        events.Clear();
        states.Clear();
        operations.Clear();
        latencies.Clear();
        plan.Clear();
        plan.AddRange(BuildPlan(scenario, Instances));
    }

    public CloudEvent? Advance()
    {
        if (!CanAdvance) return null;
        var step = plan[cursor++];
        // An earlier failure stays visible until the scenario explicitly recovers it.
        foreach (var key in states.Keys.ToArray())
            if (states[key] == CloudResourceState.Processing) states[key] = CloudResourceState.Available;
        states[step.To] = step.State;
        operations[step.To] = operations.GetValueOrDefault(step.To) + 1;
        Requests += step.Requests;
        Errors += step.Errors;
        QueueDepth = Math.Max(0, QueueDepth + step.QueueDelta);
        if (step.LatencyMs > 0) latencies.Add(step.LatencyMs);
        var result = new CloudEvent(cursor, DateTimeOffset.UtcNow, step);
        events.Add(result);
        return result;
    }

    private static IEnumerable<CloudStep> BuildPlan(CloudScenario scenario, int instances)
    {
        static CloudStep S(string from, string to, string channel, string en, string es,
            CloudResourceState state = CloudResourceState.Processing, int requests = 0,
            int errors = 0, int queue = 0, int latency = 0) =>
            new(from, to, channel, en, es, state, requests, errors, queue, latency);

        if (scenario == CloudScenario.UnauthorizedRequest)
        {
            yield return S("web", "entra", "AUTH", "Client requests a token.", "El cliente solicita un token.", requests: 1);
            yield return S("entra", "web", "FAILURE", "Invalid credentials: no token is issued; the API is not called.", "Credenciales inválidas: no se emite token y no se llama a la API.", CloudResourceState.Failed, errors: 1, latency: 18);
            yield break;
        }

        yield return S("web", "static", "HTTP", "Web client loads the proposed frontend.", "El cliente web carga el frontend propuesto.", requests: 1);
        yield return S("web", "entra", "AUTH", "Client signs in directly with Entra ID; Entra is not an HTTP proxy.", "El cliente inicia sesión directamente con Entra ID; Entra no es un proxy HTTP.");
        yield return S("entra", "web", "AUTH", "A token returns to the client for API validation.", "El token regresa al cliente para que la API lo valide.");
        yield return S("static", "api", "HTTP", $"Authenticated request reaches one of {instances} simulated API instance(s).", $"La solicitud autenticada llega a una de {instances} instancia(s) API simuladas.");

        if (scenario is CloudScenario.ConcurrentTraffic or CloudScenario.HorizontalScaling)
        {
            var count = scenario == CloudScenario.ConcurrentTraffic ? 6 : 3 * instances;
            for (var i = 1; i <= count; i++)
                yield return S(i % 2 == 0 ? "mobile" : "web", "api", "HTTP",
                    $"Request {i}/{count} assigned to API instance {(i - 1) % instances + 1}.",
                    $"Solicitud {i}/{count} asignada a la instancia API {(i - 1) % instances + 1}.",
                    requests: 1, latency: 36 + (i % instances) * 13);
            yield return S("api", "sql", "STORAGE", $"{count} simulated orders commit; shared storage remains a design assumption.",
                $"Se guardan {count} órdenes simuladas; el almacenamiento compartido sigue siendo supuesto de diseño.", queue: count);
            yield return S("sql", "bus", "ASYNC", $"{count} delivery intents enter the simulated queue.",
                $"{count} intenciones de entrega entran en la cola simulada.");
            yield return S("bus", "functions", "ASYNC", "Consumers drain the queue without claiming real broker delivery.",
                "Los consumidores vacían la cola sin afirmar entrega por un broker real.", queue: -count);
            yield return S("functions", "insights", "TELEMETRY", "Simulated latency and throughput are calculated from this run.",
                "Latencia y rendimiento simulados se calculan a partir de esta ejecución.");
            yield break;
        }

        if (scenario == CloudScenario.DatabaseFailure)
        {
            yield return S("api", "sql", "FAILURE", "Azure SQL is unavailable in this simulation; no order or Outbox intent commits.",
                "Azure SQL no está disponible en esta simulación; no se guarda orden ni intención Outbox.", CloudResourceState.Failed, errors: 1, latency: 110);
            yield return S("api", "insights", "TELEMETRY", "Failure is recorded as simulated telemetry; delivery cannot begin.",
                "El fallo se registra como telemetría simulada; la entrega no puede comenzar.");
            yield break;
        }

        yield return S("api", "vault", "AUTH", "API reads a required server-side secret through managed identity.",
            "La API lee un secreto necesario del servidor mediante identidad administrada.");
        yield return S("api", "sql", "STORAGE", "Order and Outbox intent commit together in the proposed shared database.",
            "Orden e intención Outbox se guardan juntas en la base compartida propuesta.", queue: 1, latency: 62);

        if (scenario == CloudScenario.AiIntegration)
        {
            yield return S("api", "ai", "HTTP", "Only the minimum note reaches a simulated AI boundary.",
                "Solo la nota mínima llega a un límite de IA simulado.");
            yield return S("ai", "api", "HTTP", "Suggestion is validated and held for human review; the saved order is unchanged.",
                "La sugerencia se valida y espera revisión humana; la orden guardada no cambia.");
        }

        yield return S("sql", "outbox", "STORAGE", "Publisher claims the committed delivery intent.",
            "El publicador reclama la intención de entrega guardada.");
        yield return S("outbox", "bus", "ASYNC", "A simulated message is published to Service Bus.",
            "Se publica un mensaje simulado en Service Bus.");
        yield return S("bus", "functions", "ASYNC", "A simulated trigger invokes an idempotent consumer.",
            "Un trigger simulado invoca un consumidor idempotente.", queue: -1);

        if (scenario == CloudScenario.DeliveryFailure)
        {
            yield return S("functions", "delivery", "FAILURE", "External delivery fails; order remains saved and intent remains recoverable.",
                "Falla la entrega externa; la orden permanece guardada y la intención es recuperable.", CloudResourceState.Failed, errors: 1, queue: 1);
        }
        else if (scenario == CloudScenario.RetryRecovery)
        {
            yield return S("functions", "delivery", "FAILURE", "First delivery attempt fails; one intent remains pending.",
                "Falla el primer intento de entrega; una intención queda pendiente.", CloudResourceState.Degraded, errors: 1, queue: 1);
            yield return S("bus", "functions", "ASYNC", "A bounded retry reclaims the same intent; it does not recreate the order.",
                "Un reintento acotado reclama la misma intención; no recrea la orden.", queue: -1);
            yield return S("functions", "delivery", "ASYNC", "Retry completes one simulated delivery receipt.",
                "El reintento completa un recibo de entrega simulado.", CloudResourceState.Available);
        }
        else
        {
            yield return S("functions", "delivery", "ASYNC", "Delivery adapter records one simulated external receipt.",
                "El adaptador de entrega registra un recibo externo simulado.");
        }

        yield return S("api", "insights", "TELEMETRY", "Simulated logs and metrics correlate the scenario; no Azure telemetry was queried.",
            "Logs y métricas simulados correlacionan el escenario; no se consultó telemetría Azure.");
    }
}
