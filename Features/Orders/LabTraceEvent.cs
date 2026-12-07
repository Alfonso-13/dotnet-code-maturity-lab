namespace DotnetCodeMaturityLab.Features.Orders;

/// <summary>A checkpoint reported after an actual lab operation, or an explicitly labeled simulation step.</summary>
public sealed record LabTraceEvent(string Source, string English, string Spanish, bool IsError = false)
{
    public DateTimeOffset RecordedAtUtc { get; } = DateTimeOffset.UtcNow;

    public string Kind => Source.ToUpperInvariant() switch
    {
        "SIMULATION" => "SIMULATION",
        "DESIGN" or "PROGRESS" => "EDUCATIONAL",
        "AI PROVIDER" or "HTTP" or "SQLITE" or "LOCAL" => "REAL",
        _ => "RESULT"
    };
}
