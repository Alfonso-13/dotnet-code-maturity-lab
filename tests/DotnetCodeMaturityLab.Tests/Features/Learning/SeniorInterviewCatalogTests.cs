using DotnetCodeMaturityLab.Features.Learning;
using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Tests.Features.Learning;

public sealed class SeniorInterviewCatalogTests
{
    [Fact]
    public void Questions_CoverEveryModuleAndOneMeasuredCase_WithBilingualDecisionFeedback()
    {
        var english = SeniorInterviewCatalog.Get(AppLanguage.English);
        var spanish = SeniorInterviewCatalog.Get(AppLanguage.Spanish);

        Assert.Equal(21, english.Count);
        Assert.Equal(english.Select(question => question.ModuleSlug),
            spanish.Select(question => question.ModuleSlug));

        foreach (var module in SeniorCurriculum.Modules)
            Assert.Equal(module.Slug == "azure-escalabilidad" ? 3 : 2,
                english.Count(question => question.ModuleSlug == module.Slug));

        for (var index = 0; index < english.Count; index++)
        {
            Assert.Equal(3, english[index].Options.Length);
            Assert.Single(english[index].Options, option => option.IsCorrect);
            Assert.NotEqual(english[index].Prompt, spanish[index].Prompt);
            Assert.NotEqual(english[index].ExpectedAnswer, spanish[index].ExpectedAnswer);
            Assert.All(english[index].Options, option => Assert.False(string.IsNullOrWhiteSpace(option.Feedback)));
        }
    }
}
