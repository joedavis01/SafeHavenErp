namespace Durablast.Erp.Domain.Constants;

/// <summary>
/// Command barcodes recognised in every scan window (same set as the Access forms).
/// Matching is case-insensitive. Printed command sheets live in docs\.
/// </summary>
public static class CommandBarcodes
{
    /// <summary>Quantity commands are QTY1 … QTY1000.</summary>
    public const string QuantityPrefix = "QTY";
    public const int MinQuantity = 1;
    public const int MaxQuantity = 1000;

    public static readonly IReadOnlyList<string> Add = ["ADD", "ASSIGN", "+"];
    public static readonly IReadOnlyList<string> Return = ["RETURN", "REMOVE", "-"];
    public static readonly IReadOnlyList<string> Accept = ["SAVE", "ACCEPT", "ENTER"];
    public static readonly IReadOnlyList<string> Clear = ["CLEAR", "RESET", "CANCEL"];
}
