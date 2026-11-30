using System.Printing;
using Durablast.Erp.Services.Printing;
using Microsoft.Extensions.Logging;

namespace Durablast.Erp.Wpf.Infrastructure;

/// <summary>Lists this PC's printers (local and connected network queues) through System.Printing.</summary>
internal sealed class WpfPrinterCatalog(ILogger<WpfPrinterCatalog> logger) : IWindowsPrinterCatalog
{
    public IReadOnlyList<string> GetInstalledPrinters()
    {
        try
        {
            using var server = new LocalPrintServer();
            using var queues = server.GetPrintQueues([EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections]);
            return queues.Cast<PrintQueue>().Select(q => q.FullName).Order(StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (PrintSystemException ex)
        {
            logger.LogWarning(ex, "Could not list installed printers");
            return [];
        }
    }

    public string? GetDefaultPrinter()
    {
        try
        {
            using var server = new LocalPrintServer();
            using var queue = server.DefaultPrintQueue;
            return queue?.FullName;
        }
        catch (PrintSystemException ex)
        {
            logger.LogWarning(ex, "Could not read the default printer");
            return null;
        }
    }
}
