using System.Windows;
using System.Windows.Input;
using Durablast.Erp.Wpf.ViewModels;

namespace Durablast.Erp.Wpf.Views;

/// <summary>Home window. Code-behind is limited to focus handling (a view-only concern).</summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        viewModel.ScanFocusRequested += (_, _) => ScanInput.FocusAndSelectAll();

        Loaded += async (_, _) =>
        {
            ScanInput.FocusAndSelectAll();
            await viewModel.InitializeAsync();
        };
    }

    /// <summary>F2 or Esc returns to the scan box from anywhere in the window.</summary>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.F2 or Key.Escape)
        {
            ScanInput.FocusAndSelectAll();
            e.Handled = true;
            return;
        }

        base.OnPreviewKeyDown(e);
    }
}
