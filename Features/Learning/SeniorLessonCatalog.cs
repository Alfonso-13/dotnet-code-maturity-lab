using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

/// <summary>
/// Senior examples stay separate from the shared player and from route names.
/// Examples distinguish running local code from design-only alternatives.
/// </summary>
public static partial class SeniorLessonCatalog
{
    public static IReadOnlyList<string> ImplementedSlugs { get; } =
        ["idempotencia", "concurrencia", "observabilidad", "runtime-rendimiento", "resiliencia", "mensajeria-outbox", "seguridad-api", "decisiones-arquitectura", "azure-escalabilidad", "ia-operacion"];

    public static bool TryGet(string slug, AppLanguage language, out ModuleLesson lesson)
    {
        lesson = slug.ToLowerInvariant() switch
        {
            "idempotencia" => Idempotency(language),
            "concurrencia" => Concurrency(language),
            "observabilidad" => Observability(language),
            "runtime-rendimiento" => RuntimePerformance(language),
            "resiliencia" => Resilience(language),
            "mensajeria-outbox" => MessagingOutbox(language),
            "seguridad-api" => ApiSecurity(language),
            "decisiones-arquitectura" => ArchitectureDecision(language),
            "azure-escalabilidad" => AzureScaling(language),
            "ia-operacion" => AiOperations(language),
            _ => null!
        };
        return lesson is not null;
    }

    public static ModuleLesson Get(string slug, AppLanguage language) =>
        TryGet(slug, language, out var lesson)
            ? lesson
            : throw new KeyNotFoundException($"Senior lesson '{slug}' has not been implemented.");

    private static ModuleLesson Module(string slug, params LessonPerspective[] steps) => new(slug, steps);

    private static LessonPerspective Step(
        string slug,
        int index,
        AppLanguage language,
        LessonCodePane left,
        LessonCodePane? right,
        string hintEnglish,
        string hintSpanish)
    {
        var plan = SeniorCurriculum.Get(slug);
        var perspective = plan.Perspectives[index];
        return new(
            perspective.Label.Get(language),
            perspective.Label.Get(language),
            perspective.Outcome.Get(language),
            left,
            right,
            plan.Decision.Get(language),
            language == AppLanguage.Spanish ? hintSpanish : hintEnglish,
            plan.FinalExercise.Get(language));
    }

    private static LessonCodePane Code(string file, string label, string code, string css = "") =>
        new(file, label, code, css);

    private static string T(AppLanguage language, string english, string spanish) =>
        language == AppLanguage.Spanish ? spanish : english;
}
