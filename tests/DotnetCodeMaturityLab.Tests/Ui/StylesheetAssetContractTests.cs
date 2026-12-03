using System.Text.RegularExpressions;

namespace DotnetCodeMaturityLab.Tests.Ui;

public sealed class StylesheetAssetContractTests
{
    private static readonly string RepositoryRoot = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "../../../../.."));

    [Fact]
    public void BothHostsLoadTheSameStylesheetsInTheSameCascadeOrder()
    {
        string serverHost = File.ReadAllText(Path.Combine(RepositoryRoot, "Components", "App.razor"));
        string pagesHost = File.ReadAllText(Path.Combine(RepositoryRoot, "GitHubPages", "wwwroot", "index.html"));

        string[] serverStyles = Regex.Matches(serverHost, "@Assets\\[\"(?<path>(?:app|styles/[^\"]+)\\.css)\"\\]")
            .Select(match => match.Groups["path"].Value)
            .ToArray();
        string[] pagesStyles = Regex.Matches(pagesHost, "<link rel=\"stylesheet\" href=\"(?<path>[^\"]+\\.css)\"")
            .Select(match => match.Groups["path"].Value)
            .ToArray();

        Assert.NotEmpty(serverStyles);
        Assert.Equal("app.css", serverStyles[0]);
        Assert.Equal(serverStyles, pagesStyles);
        Assert.Equal(serverStyles.Length, serverStyles.Distinct(StringComparer.Ordinal).Count());

        foreach (string stylesheet in serverStyles)
        {
            Assert.True(File.Exists(Path.Combine(RepositoryRoot, "wwwroot", stylesheet)),
                $"Missing shared stylesheet: {stylesheet}");
        }
    }
}
