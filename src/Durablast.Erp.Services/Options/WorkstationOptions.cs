namespace Durablast.Erp.Services.Options;

/// <summary>
/// Printer settings. Lives in appsettings.json, overridden per workstation in
/// %LocalAppData%\DurablastERP\appsettings.workstation.json.
/// </summary>
public sealed class PrinterOptions
{
    public const string SectionName = "Printing";

    /// <summary>Logical printer used by Help → Print test label.</summary>
    public string TestLabelPrinter { get; set; } = "Shop Zebra";

    /// <summary>Optional Windows printer used when a logical printer isn't mapped on this PC.</summary>
    public string? DefaultPrinter { get; set; }

    /// <summary>Logical printer name → this PC's Windows printer name, e.g. "Shop Zebra" → "ZDesigner ZD410-203dpi ZPL".</summary>
    public Dictionary<string, string> WorkstationMap { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Keyboard-wedge scanner settings for this workstation.</summary>
public sealed class ScannerOptions
{
    public const string SectionName = "Scanner";

    /// <summary>Characters the scanner adds before each barcode (stripped).</summary>
    public string Prefix { get; set; } = string.Empty;

    /// <summary>Characters the scanner adds after each barcode, before Enter/Tab (stripped).</summary>
    public string Suffix { get; set; } = string.Empty;
}

/// <summary>Scan feedback sounds for this workstation.</summary>
public sealed class SoundOptions
{
    public const string SectionName = "Sounds";

    public bool Enabled { get; set; } = true;

    /// <summary>Folder holding the .wav files. Empty = the Sounds folder next to the app.</summary>
    public string? Folder { get; set; }

    public string Good { get; set; } = "good.wav";
    public string Warning { get; set; } = "warning.wav";
    public string Error { get; set; } = "error.wav";
}
