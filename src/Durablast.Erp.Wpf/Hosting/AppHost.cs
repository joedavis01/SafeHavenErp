using Durablast.Erp.Data;
using Durablast.Erp.Services.Database;
using Durablast.Erp.Services.Options;
using Durablast.Erp.Services.Printing;
using Durablast.Erp.Services.Scanning;
using Durablast.Erp.Services.Settings;
using Durablast.Erp.Services.Sounds;
using Durablast.Erp.Wpf.Infrastructure;
using Durablast.Erp.Wpf.Infrastructure.Logging;
using Durablast.Erp.Wpf.ViewModels;
using Durablast.Erp.Wpf.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace Durablast.Erp.Wpf.Hosting;

/// <summary>Builds the generic host: configuration, Serilog, EF Core, services, view models and windows.</summary>
internal static class AppHost
{
    public const string ConnectionStringName = "Erp";

    /// <summary>appsettings switch for the tblErrorLog sink (on by default).</summary>
    public const string ErrorLogToDatabaseSetting = "ErrorLog:WriteToDatabase";

    public static IHost Build(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
        });

        // appsettings.json (+ appsettings.{Environment}.json) ship with the app. The per-workstation override is
        // outside the ClickOnce folder so updates never replace it (CLAUDE.md §6).
        builder.Configuration.AddJsonFile(WorkstationPaths.WorkstationSettingsFile, optional: true, reloadOnChange: false);

        var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Contains("<server>", StringComparison.OrdinalIgnoreCase))
        {
            throw new StartupException(
                $"No database connection is set up for this PC. Add ConnectionStrings:{ConnectionStringName} to {WorkstationPaths.WorkstationSettingsFile}.");
        }

        ConfigureLogging(builder);
        ConfigureServices(builder.Services, builder.Configuration, connectionString);

        return builder.Build();
    }

    private static void ConfigureLogging(HostApplicationBuilder builder)
    {
        var writeErrorsToDatabase = builder.Configuration.GetValue(ErrorLogToDatabaseSetting, true);

        builder.Services.AddSerilog((services, logger) =>
        {
            logger
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Workstation", Environment.MachineName)
                .Enrich.WithProperty("WindowsUser", Environment.UserName)
                .WriteTo.File(
                    Path.Combine(WorkstationPaths.LogFolder, "erp-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Workstation} {WindowsUser} {SourceContext}: {Message:lj}{NewLine}{Exception}");

            // Errors also go to tblErrorLog, next to the Access front end's entries (CLAUDE.md §3 Logging).
            if (writeErrorsToDatabase)
            {
                logger.WriteTo.Sink(
                    new ErrorLogDatabaseSink(
                        services.GetRequiredService<IDbContextFactory<ErpDbContext>>(),
                        services.GetRequiredService<IAppInfo>().Version),
                    LogEventLevel.Error);
            }
        });
    }

    private static void ConfigureServices(IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        // Data: a short-lived context per user action. No auto-migrate, ever.
        services.AddDbContextFactory<ErpDbContext>(options => options.UseSqlServer(connectionString));

        // Workstation options
        services.Configure<PrinterOptions>(configuration.GetSection(PrinterOptions.SectionName));
        services.Configure<ScannerOptions>(configuration.GetSection(ScannerOptions.SectionName));
        services.Configure<SoundOptions>(configuration.GetSection(SoundOptions.SectionName));

        // Services
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IDatabaseStatusService, DatabaseStatusService>();
        services.AddSingleton<IPrinterService, PrinterService>();
        services.AddSingleton<IPrinterResolver, PrinterResolver>();
        services.AddSingleton<ScanInputNormalizer>();

        // WPF infrastructure
        services.AddSingleton<IAppInfo, AppInfo>();
        services.AddSingleton<IWindowsPrinterCatalog, WpfPrinterCatalog>();
        services.AddSingleton<ISoundService, SoundService>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IDialogService, DialogService>();

        // View models and windows (one view model per view)
        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();
    }
}

/// <summary>A configuration problem the user or administrator can fix; its message is shown as-is.</summary>
internal sealed class StartupException(string message) : Exception(message);
