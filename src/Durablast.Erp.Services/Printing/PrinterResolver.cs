using Durablast.Erp.Services.Options;
using Microsoft.Extensions.Options;

namespace Durablast.Erp.Services.Printing;

/// <summary>
/// Resolution order (plan §6): workstation map → tblPrinters.SharePath (Phase 1) → configured default → Windows default.
/// Nothing is sent to another printer silently: the result always says which printer and why.
/// </summary>
public sealed class PrinterResolver(IOptions<PrinterOptions> options, IWindowsPrinterCatalog catalog) : IPrinterResolver
{
    public PrinterResolution Resolve(string? logicalPrinter)
    {
        var settings = options.Value;

        if (!string.IsNullOrWhiteSpace(logicalPrinter)
            && settings.WorkstationMap.TryGetValue(logicalPrinter, out var mapped)
            && !string.IsNullOrWhiteSpace(mapped))
        {
            return new PrinterResolution(true, mapped, "Workstation map", $"{logicalPrinter} → {mapped}");
        }

        // Phase 1: look up tblPrinters.SharePath for logicalPrinter here (print-server move).

        if (!string.IsNullOrWhiteSpace(settings.DefaultPrinter))
        {
            return new PrinterResolution(true, settings.DefaultPrinter, "Configured default", $"Using configured default printer {settings.DefaultPrinter}.");
        }

        var windowsDefault = catalog.GetDefaultPrinter();
        if (!string.IsNullOrWhiteSpace(windowsDefault))
        {
            return new PrinterResolution(true, windowsDefault, "Windows default", $"Using this PC's default printer {windowsDefault}.");
        }

        var message = string.IsNullOrWhiteSpace(logicalPrinter)
            ? "No printer is set up on this PC. Add one to the workstation settings."
            : $"Printer \"{logicalPrinter}\" isn't set up on this PC. Map it in the workstation settings.";
        return new PrinterResolution(false, null, "None", message);
    }
}
