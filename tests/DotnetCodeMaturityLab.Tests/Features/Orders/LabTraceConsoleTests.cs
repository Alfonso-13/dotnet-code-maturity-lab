using DotnetCodeMaturityLab.Components.Orders;
using DotnetCodeMaturityLab.Features.Orders;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class LabTraceConsoleTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(1000)]
    public async Task RendersChronologicalEventsWithoutDroppingEntries(int count)
    {
        var services = new ServiceCollection().AddSingleton<IJSRuntime, NoOpJsRuntime>().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        var events = Enumerable.Range(0, count)
            .Select(index => new LabTraceEvent("HTTP", $"event {index:D4}", $"evento {index:D4}"))
            .ToArray();

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<LabTraceConsole>(ParameterView.FromDictionary(
                new Dictionary<string, object?> { ["Events"] = events, ["IsStaticDemo"] = false }));
            return result.ToHtmlString();
        });

        Assert.Equal(count, System.Text.RegularExpressions.Regex.Matches(html, "lab-trace-message").Count);
        Assert.True(html.IndexOf("event 0000", StringComparison.Ordinal) < html.IndexOf($"event {count - 1:D4}", StringComparison.Ordinal));
    }

    private sealed class NoOpJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => ValueTask.FromResult(default(TValue)!);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => ValueTask.FromResult(default(TValue)!);
    }
}
