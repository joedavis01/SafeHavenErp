using System.Runtime.InteropServices;
using System.Text;
using Durablast.Erp.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Durablast.Erp.Services.Printing;

/// <summary>
/// Raw printing through winspool (port of modPrinter). Runs off the UI thread.
/// Works with local queue names now and \\server\queue share paths after the print-server move.
/// </summary>
public sealed class PrinterService(ILogger<PrinterService> logger) : IPrinterService
{
    public Task<OperationResult> SendRawAsync(string printerName, string payload, string documentName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(printerName);
        ArgumentNullException.ThrowIfNull(payload);
        return Task.Run(() => SendRaw(printerName, payload, documentName), cancellationToken);
    }

    private OperationResult SendRaw(string printerName, string payload, string documentName)
    {
        // ZPL is sent as UTF-8 without a BOM; templates should include ^CI28 for non-ASCII text.
        var bytes = Encoding.UTF8.GetBytes(payload);

        if (!NativeMethods.OpenPrinter(printerName, out var handle, IntPtr.Zero))
        {
            logger.LogWarning("OpenPrinter failed for {Printer} (Win32 error {Error})", printerName, Marshal.GetLastWin32Error());
            return OperationResult.Failure($"Printer \"{printerName}\" wasn't found on this PC. Check the printer name in the workstation settings.");
        }

        try
        {
            var docInfo = new NativeMethods.DocInfo { DocName = documentName, DataType = "RAW" };
            if (NativeMethods.StartDocPrinter(handle, 1, docInfo) == 0)
            {
                return Fail("StartDocPrinter");
            }

            try
            {
                if (!NativeMethods.StartPagePrinter(handle))
                {
                    return Fail("StartPagePrinter");
                }

                try
                {
                    if (!NativeMethods.WritePrinter(handle, bytes, bytes.Length, out var written) || written != bytes.Length)
                    {
                        return Fail("WritePrinter");
                    }
                }
                finally
                {
                    NativeMethods.EndPagePrinter(handle);
                }
            }
            finally
            {
                NativeMethods.EndDocPrinter(handle);
            }

            logger.LogInformation("Sent {Bytes} bytes to {Printer} ({Document})", bytes.Length, printerName, documentName);
            return OperationResult.Success($"Sent to {printerName}.");
        }
        finally
        {
            NativeMethods.ClosePrinter(handle);
        }

        OperationResult Fail(string step)
        {
            logger.LogError("{Step} failed for {Printer} (Win32 error {Error})", step, printerName, Marshal.GetLastWin32Error());
            return OperationResult.Failure($"Printing to \"{printerName}\" failed. Check the printer is on and connected, then try again.");
        }
    }

    private static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal sealed class DocInfo
        {
            [MarshalAs(UnmanagedType.LPWStr)] public string? DocName;
            [MarshalAs(UnmanagedType.LPWStr)] public string? OutputFile;
            [MarshalAs(UnmanagedType.LPWStr)] public string? DataType;
        }

        [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern bool OpenPrinter(string pPrinterName, out IntPtr phPrinter, IntPtr pDefault);

        [DllImport("winspool.drv", SetLastError = true)]
        internal static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern int StartDocPrinter(IntPtr hPrinter, int level, [In, MarshalAs(UnmanagedType.LPStruct)] DocInfo docInfo);

        [DllImport("winspool.drv", SetLastError = true)]
        internal static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        internal static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        internal static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        internal static extern bool WritePrinter(IntPtr hPrinter, byte[] pBytes, int dwCount, out int dwWritten);
    }
}
