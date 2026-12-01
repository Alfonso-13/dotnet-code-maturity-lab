using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace DotnetCodeMaturityLab.Features.Orders;

public static class OrderTelemetry
{
    public const string Name = "DotnetCodeMaturityLab.Orders";
    public static readonly ActivitySource Activities = new(Name);
    private static readonly Meter Meter = new(Name);
    private static readonly Counter<long> Operations = Meter.CreateCounter<long>("orders.operations");
    private static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>("orders.operation.duration", unit: "ms");

    public static void Record(string operation, string outcome, long startedTimestamp)
    {
        Activity.Current?.SetTag("orders.outcome", outcome);
        var tags = new TagList
        {
            { "operation", operation },
            { "outcome", outcome }
        };
        Operations.Add(1, tags);
        Duration.Record(Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds, tags);
    }
}
