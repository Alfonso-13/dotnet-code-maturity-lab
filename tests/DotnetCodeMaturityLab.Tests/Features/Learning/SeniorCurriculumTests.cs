using DotnetCodeMaturityLab.Features.Learning;
using DotnetCodeMaturityLab.Features.Localization;
using DotnetCodeMaturityLab.Features.Navigation;

namespace DotnetCodeMaturityLab.Tests.Features.Learning;

public sealed class SeniorCurriculumTests
{
    [Fact]
    public void SeniorCurriculum_MatchesAvailableRoutesAndCatalogs()
    {
        var level = LearningLevelCatalog.Get("senior");
        var slugs = level.Modules.SelectMany(module => module.Slugs).ToArray();

        Assert.True(level.IsAvailable);
        Assert.Equal(10, slugs.Length);
        Assert.Equal(slugs, SeniorCurriculum.Modules.Select(module => module.Slug));
        Assert.Equal(slugs, AppRoutes.ModuleSlugs("senior").Keys);
        Assert.True(LearningContentCatalog.TryGet("senior", AppLanguage.English, out var lessons));
        Assert.True(lessons.Definition.IsAvailable);
        Assert.True(InterviewContentCatalog.TryGet("senior", AppLanguage.English, out var interview));
        Assert.True(interview.Definition.IsAvailable);
    }

    [Fact]
    public void PlannedModules_HaveFiveBilingualOutcomesAndMatchingInterviewPrompts()
    {
        foreach (var module in SeniorCurriculum.Modules)
        {
            AssertLocalized(module.Objective);
            AssertLocalized(module.Decision);
            AssertLocalized(module.Hint);
            AssertLocalized(module.FinalExercise);
            Assert.True(module.Concepts.Count >= 3);
            Assert.All(module.Concepts, AssertLocalized);
            Assert.Equal(["understand", "compare", "design", "verify", "integrate"],
                module.Perspectives.Select(perspective => perspective.Key));
            Assert.All(module.Perspectives, perspective =>
            {
                AssertLocalized(perspective.Label);
                AssertLocalized(perspective.Outcome);
            });
            Assert.Equal(module.Slug == "azure-escalabilidad" ? 3 : 2,
                module.InterviewQuestions.Count);
            Assert.All(module.InterviewQuestions, AssertLocalized);
        }
    }

    private static void AssertLocalized(LocalizedText text)
    {
        Assert.False(string.IsNullOrWhiteSpace(text.Get(AppLanguage.English)));
        Assert.False(string.IsNullOrWhiteSpace(text.Get(AppLanguage.Spanish)));
        Assert.NotEqual(text.English, text.Spanish);
    }
}
