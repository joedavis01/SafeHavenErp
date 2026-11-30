namespace Durablast.Erp.Wpf.Infrastructure;

/// <summary>
/// Per-workstation files. All of them live under %LocalAppData%\DurablastERP\, outside the ClickOnce install
/// folder, because ClickOnce replaces its own folder on every update.
/// </summary>
public static class WorkstationPaths
{
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DurablastERP");

    public static string WorkstationSettingsFile { get; } = Path.Combine(DataFolder, "appsettings.workstation.json");

    public static string LogFolder { get; } = Path.Combine(DataFolder, "logs");
}
