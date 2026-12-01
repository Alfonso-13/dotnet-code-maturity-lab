using DotnetCodeMaturityLab.Features.Learning;
using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Tests.Features.Learning;

public sealed class SeniorLessonCatalogTests
{
    [Fact]
    public void ImplementedLessons_HaveFiveUsefulBilingualPerspectives()
    {
        Assert.Equal(
            ["idempotencia", "concurrencia", "observabilidad", "runtime-rendimiento", "resiliencia", "mensajeria-outbox", "seguridad-api", "decisiones-arquitectura", "azure-escalabilidad", "ia-operacion"],
            SeniorLessonCatalog.ImplementedSlugs);

        foreach (var slug in SeniorLessonCatalog.ImplementedSlugs)
        {
            var english = SeniorLessonCatalog.Get(slug, AppLanguage.English);
            var spanish = SeniorLessonCatalog.Get(slug, AppLanguage.Spanish);
            Assert.Equal(5, english.Steps.Length);
            Assert.Equal(5, spanish.Steps.Length);
            for (var index = 0; index < 5; index++)
            {
                var first = english.Steps[index];
                var second = spanish.Steps[index];
                Assert.NotEqual(first.Name, second.Name);
                Assert.NotEqual(first.Caption, second.Caption);
                Assert.NotEqual(first.HintBody, second.HintBody);
                Assert.False(string.IsNullOrWhiteSpace(first.Left.Code));
                Assert.False(string.IsNullOrWhiteSpace(first.Left.FileName));
            }
        }
    }

    [Fact]
    public void SharedPlayer_ResolvesTenSeniorModules()
    {
        foreach (var language in new[] { AppLanguage.English, AppLanguage.Spanish })
        {
            var content = LearningContentCatalog.Get("senior", language);
            Assert.Equal(10, content.Modules.Count);
            Assert.True(content.Definition.IsAvailable);
            Assert.All(content.Modules, module => Assert.Equal(5, module.Lesson.Steps.Length));
        }
    }
}
