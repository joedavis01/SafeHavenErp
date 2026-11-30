using System.Reflection;

namespace Durablast.Erp.Wpf.Infrastructure;

public interface IAppInfo
{
    /// <summary>ClickOnce version when network-deployed, otherwise the assembly version.</summary>
    string Version { get; }

    bool IsNetworkDeployed { get; }

    string Workstation { get; }

    string WindowsUser { get; }
}

internal sealed class AppInfo : IAppInfo
{
    public AppInfo()
    {
        // .NET ClickOnce passes deployment details to the app through environment variables.
        IsNetworkDeployed = string.Equals(
            Environment.GetEnvironmentVariable("ClickOnce_IsNetworkDeployed"), "true", StringComparison.OrdinalIgnoreCase);

        var clickOnceVersion = Environment.GetEnvironmentVariable("ClickOnce_CurrentVersion");
        Version = !string.IsNullOrWhiteSpace(clickOnceVersion) ? clickOnceVersion : GetAssemblyVersion();
    }

    public string Version { get; }

    public bool IsNetworkDeployed { get; }

    public string Workstation { get; } = Environment.MachineName;

    public string WindowsUser { get; } = Environment.UserName;

    private static string GetAssemblyVersion()
    {
        var assembly = typeof(AppInfo).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus > 0 ? informational[..plus] : informational;
        }

        return assembly.GetName().Version?.ToString() ?? "dev";
    }
}
