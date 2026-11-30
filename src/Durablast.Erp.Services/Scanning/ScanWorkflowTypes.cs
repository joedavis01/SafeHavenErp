using Durablast.Erp.Domain.Scanning;

namespace Durablast.Erp.Services.Scanning;

public enum ScanStepStatus
{
    /// <summary>The scan belongs to this step and is valid.</summary>
    Accepted,

    /// <summary>The scan isn't this kind of code; the engine tries the other steps.</summary>
    NotRecognized,

    /// <summary>The scan is this kind of code but can't be used (e.g. inactive location). The engine stops.</summary>
    Rejected,
}

/// <param name="Message">For Accepted: short display text ("Bolt 3/8 x 1"). Otherwise one plain sentence for the user.</param>
public sealed record ScanStepResult(ScanStepStatus Status, string Message, object? Value = null)
{
    public static ScanStepResult Accepted(object? value, string display) => new(ScanStepStatus.Accepted, display, value);

    public static ScanStepResult NotRecognized(string message) => new(ScanStepStatus.NotRecognized, message);

    public static ScanStepResult Rejected(string message) => new(ScanStepStatus.Rejected, message);
}

/// <summary>One thing a scan window needs captured before it can commit (Item, Location, …).</summary>
public sealed class ScanStep
{
    public required string Key { get; init; }

    /// <summary>Shown as the big prompt while this step is waiting, e.g. "Scan an item".</summary>
    public required string Prompt { get; init; }

    /// <summary>Sticky values survive a commit (Bin Count keeps the location for the next item).</summary>
    public bool IsSticky { get; init; }

    /// <summary>Decides whether a scanned code belongs to this step. Should be fast (in-memory lists where possible).</summary>
    public required Func<string, CancellationToken, Task<ScanStepResult>> ResolveAsync { get; init; }
}

public sealed record ScanCapture(string ScannedText, string Display, object? Value);

public sealed record ScanCommit(IReadOnlyDictionary<string, ScanCapture> Captures, int Quantity, ScanMode Mode);

public sealed record ScanOutcome(ScanFeedback Feedback, string Message, bool Committed = false);

public enum CommitPolicy
{
    /// <summary>Wait for an ACCEPT/SAVE scan once every step is captured (Bin Count).</summary>
    OnAccept,

    /// <summary>Commit as soon as the last step is captured, using the current qty (BOM ASSIGN, 1 scan).</summary>
    OnLastStep,
}

public sealed class ScanWorkflowOptions
{
    public CommitPolicy CommitPolicy { get; init; } = CommitPolicy.OnAccept;

    public int DefaultQuantity { get; init; } = 1;

    public ScanMode InitialMode { get; init; } = ScanMode.Add;
}
