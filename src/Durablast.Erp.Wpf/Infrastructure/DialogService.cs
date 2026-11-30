using System.Windows;

namespace Durablast.Erp.Wpf.Infrastructure;

/// <summary>
/// Message boxes for errors, confirmations of deletes/bulk actions, and information like About.
/// Never for reporting success: use the status bar, the sound and the log line (CLAUDE.md §5.4).
/// </summary>
public interface IDialogService
{
    void ShowError(string message);

    void ShowInformation(string title, string message);

    bool Confirm(string message);
}

internal sealed class DialogService : IDialogService
{
    private const string Caption = "Durablast ERP";

    public void ShowError(string message) => Show(message, Caption, MessageBoxButton.OK, MessageBoxImage.Error);

    public void ShowInformation(string title, string message) => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public bool Confirm(string message) =>
        Show(message, Caption, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private static MessageBoxResult Show(string message, string title, MessageBoxButton buttons, MessageBoxImage image)
    {
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
                    ?? Application.Current?.MainWindow;

        return owner is not null
            ? MessageBox.Show(owner, message, title, buttons, image)
            : MessageBox.Show(message, title, buttons, image);
    }
}
