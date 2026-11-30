using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Durablast.Erp.Domain.Constants;
using Durablast.Erp.Domain.Scanning;
using Durablast.Erp.Services.Database;
using Durablast.Erp.Services.Options;
using Durablast.Erp.Services.Printing;
using Durablast.Erp.Services.Scanning;
using Durablast.Erp.Services.Sounds;
using Durablast.Erp.Wpf.Controls;
using Durablast.Erp.Wpf.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Durablast.Erp.Wpf.ViewModels;

/// <summary>
/// Home window (Item Scan &amp; Lookup). Phase 0: scanner check, test label, sounds, database status.
/// Phase 1 adds the item grid, filters, print controls and right-click commands here.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly IDatabaseStatusService _databaseStatus;
    private readonly IPrinterResolver _printerResolver;
    private readonly IPrinterService _printer;
    private readonly ISoundService _sounds;
    private readonly ScanInputNormalizer _normalizer;
    private readonly IAppInfo _appInfo;
    private readonly IDialogService _dialogs;
    private readonly IWindowService _windows;
    private readonly IOptions<PrinterOptions> _printerOptions;
    private readonly ILogger<MainViewModel> _logger;
    private long _feedbackSequence;

    [ObservableProperty]
    private string _scanText = string.Empty;

    [ObservableProperty]
    private ScanFeedbackSignal? _feedbackSignal;

    [ObservableProperty]
    private string _lastScanDescription = "Scan anything to check the scanner.";

    [ObservableProperty]
    private string _statusMessage = "Ready.";

    [ObservableProperty]
    private string _connectionText = "Checking database…";

    [ObservableProperty]
    private string _versionText = string.Empty;

    [ObservableProperty]
    private string _printerText = string.Empty;

    [ObservableProperty]
    private bool _isMaintenanceMode;

    public MainViewModel(
        IDatabaseStatusService databaseStatus,
        IPrinterResolver printerResolver,
        IPrinterService printer,
        ISoundService sounds,
        ScanInputNormalizer normalizer,
        IAppInfo appInfo,
        IDialogService dialogs,
        IWindowService windows,
        IOptions<PrinterOptions> printerOptions,
        ILogger<MainViewModel> logger)
    {
        _databaseStatus = databaseStatus;
        _printerResolver = printerResolver;
        _printer = printer;
        _sounds = sounds;
        _normalizer = normalizer;
        _appInfo = appInfo;
        _dialogs = dialogs;
        _windows = windows;
        _printerOptions = printerOptions;
        _logger = logger;

        VersionText = $"v{appInfo.Version}";
    }

    /// <summary>Raised after an action finishes so the view puts the caret back in the scan box.</summary>
    public event EventHandler? ScanFocusRequested;

    private string TestLabelPrinter => _printerOptions.Value.TestLabelPrinter;

    public Task InitializeAsync() => RefreshStatusCommand.ExecuteAsync(null);

    /// <summary>Phase 0: shows how the scan was read, to check the scanner and its prefix/suffix settings.</summary>
    [RelayCommand]
    private void SubmitScan()
    {
        var raw = ScanText;
        var normalized = _normalizer.Normalize(raw);
        if (normalized.Length == 0)
        {
            return;
        }

        var token = ScanCommandParser.Parse(normalized);
        var (feedback, description) = token.Kind switch
        {
            ScanCommandKind.Data => (ScanFeedback.Good, $"Code: {token.Text}"),
            ScanCommandKind.Quantity => (ScanFeedback.Good, $"Command: QTY {token.Quantity}"),
            ScanCommandKind.InvalidQuantity => (ScanFeedback.Error,
                $"\"{token.Text}\" is outside QTY{CommandBarcodes.MinQuantity}–QTY{CommandBarcodes.MaxQuantity}."),
            _ => (ScanFeedback.Good, $"Command: {token.Kind.ToString().ToUpperInvariant()}"),
        };

        LastScanDescription = description;
        StatusMessage = string.Equals(raw.Trim(), normalized, StringComparison.Ordinal)
            ? $"Scanned \"{normalized}\"."
            : $"Scanned \"{normalized}\" (scanner prefix/suffix removed).";
        Signal(feedback);
    }

    [RelayCommand]
    private async Task PrintTestLabelAsync(CancellationToken cancellationToken)
    {
        var resolution = _printerResolver.Resolve(TestLabelPrinter);
        PrinterText = DescribePrinter(resolution);

        if (!resolution.IsResolved || resolution.PrinterName is null)
        {
            StatusMessage = resolution.Message;
            Signal(ScanFeedback.Error);
            return;
        }

        try
        {
            var zpl = ZplTemplate.Render(ZplTestLabel.Template, new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["Workstation"] = _appInfo.Workstation,
                ["Printer"] = TestLabelPrinter,
                ["Timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            });

            StatusMessage = $"Printing a test label to {resolution.PrinterName}…";
            var result = await _printer.SendRawAsync(resolution.PrinterName, zpl, "Durablast ERP test label", cancellationToken);

            StatusMessage = result.Succeeded
                ? $"Test label sent to {resolution.PrinterName} ({resolution.Source})."
                : result.Message;
            Signal(result.Succeeded ? ScanFeedback.Good : ScanFeedback.Error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Test label print failed");
            StatusMessage = "The test label couldn't be printed. Details were written to the log.";
            Signal(ScanFeedback.Error);
        }
        finally
        {
            ScanFocusRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private async Task RefreshStatusAsync(CancellationToken cancellationToken)
    {
        ConnectionText = "Checking database…";
        try
        {
            var status = await _databaseStatus.CheckAsync(cancellationToken);
            IsMaintenanceMode = status.MaintenanceMode == true;
            ConnectionText = status.CanConnect
                ? $"{status.Server} / {status.Database}"
                : $"Not connected ({status.Server})";

            StatusMessage = !status.CanConnect
                ? "Can't reach the database. Check the network connection, then press F5."
                : !status.SchemaIsCurrent
                    ? "The database needs an update. Ask the administrator to run the latest database script."
                    : "Connected.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Database status check failed");
            ConnectionText = "Not connected";
            StatusMessage = "The database check failed. Details were written to the log.";
        }

        PrinterText = DescribePrinter(_printerResolver.Resolve(TestLabelPrinter));
    }

    [RelayCommand]
    private async Task TestSoundsAsync()
    {
        foreach (var feedback in new[] { ScanFeedback.Good, ScanFeedback.Warning, ScanFeedback.Error })
        {
            Signal(feedback);
            await Task.Delay(700);
        }

        StatusMessage = "Played the good, warning and error sounds.";
        ScanFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Diagnostic: logs one Error so the log file and tblErrorLog can be checked on a workstation.
    /// The database write happens in the background a moment later.
    /// </summary>
    [RelayCommand]
    private void WriteTestError()
    {
        _logger.LogError(
            new InvalidOperationException("Test error requested from Help → Write test error."),
            "Test error written from Help menu on {Workstation}", _appInfo.Workstation);
        StatusMessage = "A test error was written to the log file and tblErrorLog.";
        Signal(ScanFeedback.Warning);
        ScanFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void About()
    {
        var deployment = _appInfo.IsNetworkDeployed ? "Installed from the network share (ClickOnce)" : "Running outside ClickOnce";
        _dialogs.ShowInformation("About Durablast ERP",
            $"Durablast ERP {_appInfo.Version}\n{deployment}\n\n" +
            $"Workstation: {_appInfo.Workstation}\nUser: {_appInfo.WindowsUser}\n\n" +
            $"Workstation settings:\n{WorkstationPaths.WorkstationSettingsFile}\n\nLogs:\n{WorkstationPaths.LogFolder}");
        ScanFocusRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Exit() => _windows.ShutdownApplication();

    private void Signal(ScanFeedback feedback)
    {
        _sounds.Play(feedback);
        FeedbackSignal = new ScanFeedbackSignal(feedback, ++_feedbackSequence);
    }

    private string DescribePrinter(PrinterResolution resolution) =>
        resolution.IsResolved
            ? $"{TestLabelPrinter}: {resolution.PrinterName}"
            : $"{TestLabelPrinter}: not set up on this PC";
}
