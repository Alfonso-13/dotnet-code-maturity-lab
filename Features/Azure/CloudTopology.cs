namespace DotnetCodeMaturityLab.Features.Azure;

public sealed record CloudResource(
    string Id, string EnglishName, string SpanishName, string ServiceType,
    string EnglishResponsibility, string SpanishResponsibility,
    string[] Dependencies, string EnglishConcept, string SpanishConcept,
    string? OfficialIcon, string GenericGlyph, int X, int Y);

public sealed record CloudConnection(string Id, string From, string To, string Channel, string Path);

/// <summary>
/// Diagram geometry is shared by the SVG, packet animation, and inspector.
/// Entra ID issues a token to the client; the client then calls the API directly.
/// </summary>
public static class CloudTopology
{
    public static readonly IReadOnlyList<CloudResource> Resources =
    [
        new("web", "Web client", "Cliente web", "Browser", "Starts an order request.", "Inicia una solicitud de orden.", [], "Junior: HTTP request", "Junior: solicitud HTTP", null, "▣", 20, 90),
        new("mobile", "Mobile client", "Cliente móvil", "Mobile app", "Second proposed client; not implemented in this project.", "Segundo cliente propuesto; no está implementado en este proyecto.", [], "Senior: multiple clients", "Senior: varios clientes", null, "▯", 20, 225),
        new("static", "Azure Static Web Apps", "Azure Static Web Apps", "Frontend hosting", "Hosts a proposed web frontend.", "Hospeda un frontend web propuesto.", ["web"], "Junior: web UI", "Junior: interfaz web", "static-web-apps.svg", "", 185, 90),
        new("entra", "Microsoft Entra ID", "Microsoft Entra ID", "Identity", "Issues tokens to clients; the API validates them and applies policy.", "Emite tokens a clientes; la API los valida y aplica políticas.", ["web", "mobile"], "Middle: JWT, claims and authorization", "Middle: JWT, claims y autorización", "entra-id.svg", "", 185, 225),
        new("vault", "Azure Key Vault", "Azure Key Vault", "Secrets", "Provides server-side secrets through managed identity.", "Proporciona secretos al servidor mediante identidad administrada.", ["api"], "Senior: secret management", "Senior: gestión de secretos", "key-vault.svg", "", 185, 360),
        new("api", "Azure App Service", "Azure App Service", "ASP.NET Core · Orders / Operations / AI", "Runs the proposed API replicas; the local project runs one host.", "Ejecuta las réplicas API propuestas; el proyecto local usa un host.", ["static", "entra", "vault", "sql"], "Middle: boundaries; Senior: scaling", "Middle: límites; Senior: escala", "app-service.svg", "", 350, 90),
        new("bus", "Azure Service Bus", "Azure Service Bus", "Message queue", "Buffers delivery intents; duplicate messages remain possible.", "Amortigua intenciones de entrega; siguen siendo posibles mensajes duplicados.", ["outbox"], "Senior: messaging and idempotency", "Senior: mensajería e idempotencia", "service-bus.svg", "", 350, 225),
        new("functions", "Azure Functions", "Azure Functions", "Queue trigger", "Invokes a proposed idempotent consumer.", "Invoca un consumidor idempotente propuesto.", ["bus"], "Senior: retry and recovery", "Senior: reintento y recuperación", "functions.svg", "", 350, 360),
        new("sql", "Azure SQL", "Azure SQL", "Shared database", "Would commit order and Outbox intent together.", "Guardaría orden e intención Outbox en una transacción.", ["api"], "Junior: persistence; Senior: consistency", "Junior: persistencia; Senior: consistencia", "azure-sql.svg", "", 515, 90),
        new("outbox", "Outbox publisher", "Publicador Outbox", "Proposed worker", "Claims committed intents and publishes them to the queue.", "Reclama intenciones guardadas y las publica en la cola.", ["sql", "bus"], "Senior: Outbox", "Senior: Outbox", null, "▤", 515, 225),
        new("insights", "Application Insights", "Application Insights", "Observability", "Would correlate logs, metrics, and traces across the paths.", "Correlacionaría logs, métricas y trazas en ambos recorridos.", ["api", "functions"], "Senior: observability", "Senior: observabilidad", "app-insights.svg", "", 515, 360),
        new("delivery", "Delivery adapter", "Adaptador de entrega", "External integration", "External delivery would need separate proof.", "La entrega externa requeriría una prueba separada.", ["functions"], "Senior: failure handling", "Senior: manejo de fallos", null, "✉", 800, 225),
        new("ai", "AI boundary", "Límite IA", "Proposed provider adapter", "Validates an optional suggestion before human review.", "Valida una sugerencia opcional antes de la revisión humana.", ["api"], "Junior/Middle: safe AI", "Junior/Middle: IA segura", null, "✧", 800, 360)
    ];

    public static readonly IReadOnlyList<CloudConnection> Connections =
    [
        new("web-static", "web", "static", "HTTP", "M145 130 H185"),
        new("mobile-static", "mobile", "static", "HTTP", "M145 265 H165 V130 H185"),
        new("web-entra", "web", "entra", "AUTH", "M145 130 H155 V265 H185"),
        new("entra-web", "entra", "web", "AUTH", "M185 265 H155 V130 H145"),
        new("static-api", "static", "api", "HTTP", "M310 130 H350"),
        new("web-api", "web", "api", "HTTP", "M145 130 H350"),
        new("mobile-api", "mobile", "api", "HTTP", "M145 265 H330 V130 H350"),
        new("api-vault", "api", "vault", "AUTH", "M350 130 H330 V400 H310"),
        new("api-sql", "api", "sql", "STORAGE", "M475 130 H515"),
        new("sql-outbox", "sql", "outbox", "STORAGE", "M575 170 V265"),
        new("outbox-bus", "outbox", "bus", "ASYNC", "M515 265 H475"),
        new("sql-bus", "sql", "bus", "ASYNC", "M515 130 H495 V265 H475"),
        new("bus-functions", "bus", "functions", "ASYNC", "M410 305 V360"),
        new("functions-delivery", "functions", "delivery", "ASYNC", "M475 400 H760 V265 H800"),
        new("api-insights", "api", "insights", "TELEMETRY", "M475 130 H680 V400 H640"),
        new("functions-insights", "functions", "insights", "TELEMETRY", "M475 400 H515"),
        new("api-ai", "api", "ai", "HTTP", "M475 130 H780 V400 H800"),
        new("ai-api", "ai", "api", "HTTP", "M800 400 H780 V130 H475")
    ];

    public static CloudResource Get(string id) => Resources.First(resource => resource.Id == id);
    public static CloudConnection? Link(string from, string to) => Connections.FirstOrDefault(link => link.From == from && link.To == to);
}
