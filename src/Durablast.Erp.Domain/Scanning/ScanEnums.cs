namespace Durablast.Erp.Domain.Scanning;

/// <summary>What a single scan turned out to be.</summary>
public enum ScanCommandKind
{
    /// <summary>Not a command: an item, location, project or other code.</summary>
    Data,
    Quantity,
    /// <summary>Looked like QTYn but n is outside 1–1000.</summary>
    InvalidQuantity,
    Add,
    Return,
    Accept,
    Clear,
}

/// <summary>ASSIGN/ADD adds stock to the target; RETURN/REMOVE takes it away.</summary>
public enum ScanMode
{
    Add,
    Return,
}

/// <summary>Sound + colour shown after every scan, so users don't have to look at the screen.</summary>
public enum ScanFeedback
{
    None,
    Good,
    Warning,
    Error,
}
