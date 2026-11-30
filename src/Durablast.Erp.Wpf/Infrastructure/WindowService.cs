using System.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace Durablast.Erp.Wpf.Infrastructure;

/// <summary>
/// Opens area windows: one instance per area, brought to the front if it's already open (CLAUDE.md §2.5).
/// View models use this instead of creating windows themselves.
/// </summary>
public interface IWindowService
{
    TWindow ShowSingle<TWindow>() where TWindow : Window;

    void ShutdownApplication();
}

internal sealed class WindowService(IServiceProvider services) : IWindowService
{
    private readonly Dictionary<Type, Window> _openWindows = [];

    public TWindow ShowSingle<TWindow>() where TWindow : Window
    {
        if (_openWindows.TryGetValue(typeof(TWindow), out var existing))
        {
            if (existing.WindowState == WindowState.Minimized)
            {
                existing.WindowState = WindowState.Normal;
            }

            existing.Activate();
            return (TWindow)existing;
        }

        var window = services.GetRequiredService<TWindow>();
        _openWindows[typeof(TWindow)] = window;
        window.Closed += (_, _) => _openWindows.Remove(typeof(TWindow));
        window.Show();
        return window;
    }

    public void ShutdownApplication() => Application.Current.Shutdown();
}
