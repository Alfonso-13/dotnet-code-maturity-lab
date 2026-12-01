using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Learning;

public static partial class SeniorLessonCatalog
{
    private static ModuleLesson AiOperations(AppLanguage language) => Module("ia-operacion",
        Step("ia-operacion", 0, language,
            Code("GeminiAiOrderSuggestionService.cs", T(language, "SERVER ADAPTER · RUNNING CODE", "ADAPTADOR SERVIDOR · CÓDIGO REAL"), """
                var note = customerNote.Trim();
                if (note.Length is 0 or > 500)
                    return Fallback(language);
                // Only the note crosses the provider boundary.
                """, "good-practice"),
            Code("OrderFlow.md", T(language, "DOMAIN AUTHORITY · DESIGN", "AUTORIDAD DEL DOMINIO · DISEÑO"), """
                The order is validated and stored without a model decision.
                A suggestion is optional, constrained, and reviewable.
                The model cannot set price, order ID, or persistence state.
                """),
            "Trace the exact outbound field and the immutable domain decision. A short input limit is not a complete privacy policy.",
            "Rastrea el dato enviado y la decisión del dominio. Limitar tamaño no equivale a una política completa de privacidad."),
        Step("ia-operacion", 1, language,
            Code("Program.cs", T(language, "CONFIGURED LOCAL PROVIDER · RUNNING CODE", "PROVEEDOR LOCAL CONFIGURADO · CÓDIGO REAL"), """
                var aiProvider = builder.Configuration["AI:Provider"] ?? "Simulated";
                if (realAi && string.IsNullOrWhiteSpace(
                    builder.Configuration["AI:ApiKey"]))
                    throw new InvalidOperationException("AI:ApiKey is required");
                """, "good-practice"),
            Code("GitHubPages/Program.cs", T(language, "PAGES · DETERMINISTIC SIMULATION", "PAGES · SIMULACIÓN DETERMINISTA"), """
                // Pages has no server-side secret boundary or running API.
                // It uses the local deterministic suggestion service.
                // No visitor key is accepted and no provider is contacted.
                """),
            "Name the execution mode in the result: configured provider, local deterministic fallback, or Pages simulation.",
            "Nombra el modo en el resultado: proveedor configurado, fallback local determinista o simulación Pages."),
        Step("ia-operacion", 2, language,
            Code("GeminiAiOrderSuggestionService.cs", T(language, "BOUNDED CALL · RUNNING CODE", "LLAMADA ACOTADA · CÓDIGO REAL"), """
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                // The request limits generation to 256 output tokens.
                // The response body is buffered with a 16 KiB cap.
                await response.Content.LoadIntoBufferAsync(
                    16 * 1024, timeout.Token);
                """, "good-practice"),
            Code("ProductionBudget.md", T(language, "BUDGET GATE · PROPOSED", "LÍMITE DE COSTO · PROPUESTO"), """
                Estimate input/output tokens per request and expected volume.
                Define monthly spend, per-user limits, and rejection behavior.
                Enforce centrally across replicas before a paid public rollout.
                """),
            "The current adapter bounds one call but does not enforce a monetary budget or distributed rate limit. Do not claim it does.",
            "El adaptador limita una llamada, pero no aplica un presupuesto monetario ni tasa distribuida. No afirmes que sí."),
        Step("ia-operacion", 3, language,
            Code("GeminiAiOrderSuggestionServiceTests.cs", T(language, "FAILURE EVIDENCE · FAKE HANDLER", "EVIDENCIA DE FALLO · HANDLER FALSO"), """
                // Inject a fake HTTP handler: timeout, malformed JSON,
                // rejected output, and caller cancellation are testable
                // without a paid provider or network dependency.
                Assert.True(result.IsFallback);
                """, "good-practice"),
            Code("EvaluationGate.md", T(language, "RELEASE GATE · PROPOSED", "CONDICIÓN DE PUBLICACIÓN · PROPUESTA"), """
                Pin a safe set of representative notes.
                Check category validity, review language, latency, and cost.
                Compare provider/model changes before promoting them.
                Never use customer notes as unreviewed CI fixtures.
                """),
            "Fake handlers prove adapter behavior, not model quality. An evaluation set and privacy review are still required for production.",
            "Los handlers falsos prueban el adaptador, no calidad del modelo. Producción requiere evaluación y revisión de privacidad."),
        Step("ia-operacion", 4, language,
            Code("GeminiAiOrderSuggestionService.cs", T(language, "REVIEWABLE FALLBACK · RUNNING CODE", "FALLBACK REVISABLE · CÓDIGO REAL"), """
                return new AiOrderSuggestion(
                    "other",
                    "No automated suggestion was applied.",
                    "The provider did not return valid output; review manually.",
                    IsFallback: true);
                """, "good-practice"),
            Code("IncidentDecision.md", T(language, "PROVIDER OUTAGE · DESIGN", "CAÍDA DEL PROVEEDOR · DISEÑO"), """
                Keep the saved order and its revision unchanged.
                Label the AI result as fallback and require human review.
                Measure fallback frequency without logging customer text.
                Disable provider calls if cost or failure gates are exceeded.
                """),
            "Optional AI must fail independently of order persistence. A fallback is a different result, never a fabricated provider success.",
            "La IA opcional debe fallar sin afectar persistencia. Un fallback es otro resultado, nunca un éxito inventado del proveedor."));
}
