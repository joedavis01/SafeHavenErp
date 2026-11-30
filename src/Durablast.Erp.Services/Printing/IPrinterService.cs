using Durablast.Erp.Domain.Common;

namespace Durablast.Erp.Services.Printing;

/// <summary>Sends raw data (ZPL) straight to a Windows printer queue, bypassing the driver's rendering.</summary>
public interface IPrinterService
{
    /// <param name="printerName">Windows printer name or share path (\\server\queue).</param>
    Task<OperationResult> SendRawAsync(string printerName, string payload, string documentName, CancellationToken cancellationToken = default);
}

/// <summary>Reads the printers installed on this PC. Implemented in the WPF host (System.Printing).</summary>
public interface IWindowsPrinterCatalog
{
    IReadOnlyList<string> GetInstalledPrinters();

    string? GetDefaultPrinter();
}

/// <summary>Turns a logical printer name ("Shop Zebra") into the Windows printer to send to.</summary>
public interface IPrinterResolver
{
    PrinterResolution Resolve(string? logicalPrinter);
}

/// <param name="IsResolved">True when <paramref name="PrinterName"/> can be used.</param>
/// <param name="Source">Where the name came from, shown in the status bar.</param>
/// <param name="Message">Plain sentence for the status bar.</param>
public sealed record PrinterResolution(bool IsResolved, string? PrinterName, string Source, string Message);
