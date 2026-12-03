using DotnetCodeMaturityLab.Features.Glossary;
using DotnetCodeMaturityLab.Features.Navigation;

namespace DotnetCodeMaturityLab.Tests.Features.Learning;

public sealed class GlossaryCatalogTests
{
    [Fact]
    public void EveryTerm_HasBothLanguagesAndAPublishedLesson()
    {
        Assert.True(GlossaryCatalog.Terms.Count >= 30);
        Assert.Equal(GlossaryCatalog.Terms.Count,
            GlossaryCatalog.Terms.Select(term => term.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var term in GlossaryCatalog.Terms)
        {
            Assert.False(string.IsNullOrWhiteSpace(term.Expansion.English));
            Assert.False(string.IsNullOrWhiteSpace(term.Expansion.Spanish));
            Assert.False(string.IsNullOrWhiteSpace(term.Definition.English));
            Assert.False(string.IsNullOrWhiteSpace(term.Definition.Spanish));
            Assert.False(string.IsNullOrWhiteSpace(term.OrderExample.English));
            Assert.False(string.IsNullOrWhiteSpace(term.OrderExample.Spanish));
            Assert.True(AppRoutes.ModuleSlugs(term.Level).ContainsKey(term.ModuleSlug),
                $"{term.Name} must link to a published {term.Level} lesson.");
            Assert.Equal(AppRoutes.LearnModule(term.Level, term.ModuleSlug), term.LessonRoute);
        }
    }
}
