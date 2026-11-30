using System.Windows;
using System.Windows.Threading;
using Durablast.Erp.Services.Database;
using Durablast.Erp.Wpf.Hosting;
using Durablast.Erp.Wpf.Infrastructure;
using Durablast.Erp.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Durablast.Erp.Wpf;

public partial class App : Application
{
    private static readonly TimeSpan StartupCheckTimeout = TimeSpan.FromSeconds(20);
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        Directory.CreateDirectory(WorkstationPaths.LogFolder);
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File(Path.Combine(WorkstationPaths.LogFolder, "startup-.log"),
                rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
            .CreateBootstrapLogger();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Log.Fatal(args.ExceptionObject as Exception, "Unhandled exception");
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log.Error(args.Exception, "Unobserved task exception");
            args.SetObserved();
        };

        try
        {
            _host = AppHost.Build(e.Args);
            await _host.StartAsync();

            using var timeout = new CancellationTokenSource(StartupCheckTimeout);
            var status = await _host.Services.GetRequiredService<IDatabaseStatusService>().CheckAsync(timeout.Token);
            var problem = DescribeStartupProblem(status);
            if (problem is not null)
            {
                ShowStartupError(problem);
                Shutdown(1);
                return;
            }

            var windows = _host.Services.GetRequiredService<IWindowService>();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow = windows.ShowSingle<MainWindow>();
        }
        catch (StartupException ex)
        {
            Log.Error(ex, "Startup configuration problem");
            ShowStartupError(ex.Message);
            Shutdown(1);
        }
        catch (OperationCanceledException ex)
        {
            Log.Error(ex, "Startup database check timed out");
            ShowStartupError("The database didn't answer in time. Check the network connection, then start the app again.");
            Shutdown(1);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Startup failed");
            ShowStartupError($"Durablast ERP couldn't start. Details were written to {WorkstationPaths.LogFolder}.");
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            try
            {
                Task.Run(() => _host.StopAsync(TimeSpan.FromSeconds(5))).Wait(TimeSpan.FromSeconds(6));
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Host did not stop cleanly");
            }

            _host.Dispose();
        }

        Log.CloseAndFlush();
        base.OnExit(e);
    }

    /// <summary>One plain sentence per problem; null when the app can start.</summary>
    private static string? DescribeStartupProblem(DatabaseStatus status)
    {
        if (!status.CanConnect)
        {
            return $"Durablast ERP can't reach the database on {status.Server}. Check the network connection, then start the app again.";
        }

        if (!status.SchemaIsCurrent)
        {
            return "The database needs an update before this version can run. Ask the administrator to run the latest database script.";
        }

        if (status.MaintenanceMode == true)
        {
            return "Durablast ERP is in maintenance mode. Try again later.";
        }

        return null;
    }

    private static void ShowStartupError(string message) =>
        MessageBox.Show(message, "Durablast ERP", MessageBoxButton.OK, MessageBoxImage.Error);

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled UI exception");
        MessageBox.Show(
            $"Something went wrong and the last action didn't finish. Details were written to {WorkstationPaths.LogFolder}.",
            "Durablast ERP", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
