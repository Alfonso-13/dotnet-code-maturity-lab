using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

/// <summary>Short navigation labels and full headings for the shared player.</summary>
public static class SeniorModuleMetadataCatalog
{
    private static readonly IReadOnlyDictionary<string, LocalizedText> Headings =
        new Dictionary<string, LocalizedText>(StringComparer.OrdinalIgnoreCase)
        {
            ["idempotencia"] = new("Idempotency: one intent, one outcome", "Idempotencia: una intención, un resultado"),
            ["concurrencia"] = new("Concurrency: reject stale writes", "Concurrencia: rechazar escrituras obsoletas"),
            ["observabilidad"] = new("Observability: measure before deciding", "Observabilidad: medir antes de decidir"),
            ["runtime-rendimiento"] = new("Runtime: capacity and resource ownership", "Runtime: capacidad y propiedad de recursos"),
            ["resiliencia"] = new("Resilience: contain optional failures", "Resiliencia: contener fallos opcionales"),
            ["mensajeria-outbox"] = new("Outbox: preserve delivery intent", "Outbox: conservar la intención de entrega"),
            ["seguridad-api"] = new("API security: identity, policy, and limits", "Seguridad de API: identidad, políticas y límites"),
            ["decisiones-arquitectura"] = new("Architecture: justify the boundary", "Arquitectura: justificar el límite"),
            ["azure-escalabilidad"] = new("Azure: scale from evidence", "Azure: escalar con evidencia"),
            ["ia-operacion"] = new("AI operations: protect cost and domain", "Operación de IA: proteger costo y dominio")
        };

    public static ModuleMetadata Get(string slug, AppLanguage language)
    {
        var module = LearningLevelCatalog.Get("senior").Modules
            .First(item => item.Slugs.Contains(slug, StringComparer.OrdinalIgnoreCase));
        return new(module.Title.Get(language), Headings[slug].Get(language),
            language == AppLanguage.Spanish ? "PRODUCCIÓN SENIOR" : "SENIOR PRODUCTION");
    }
}
