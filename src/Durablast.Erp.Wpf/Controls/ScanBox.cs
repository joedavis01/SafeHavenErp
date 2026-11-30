using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Durablast.Erp.Domain.Scanning;

namespace Durablast.Erp.Wpf.Controls;

/// <summary>A new value each time feedback is shown, so the same feedback twice in a row still flashes.</summary>
public sealed record ScanFeedbackSignal(ScanFeedback Feedback, long Sequence);

/// <summary>
/// The shared scan box (CLAUDE.md §5.2). Keyboard-wedge friendly:
/// Enter or Tab submits; the text is selected after every submit and on focus so the next scan replaces it;
/// a click while unfocused selects everything instead of placing the caret; the background flashes
/// green / amber / red with each <see cref="FeedbackSignal"/>.
/// </summary>
public sealed class ScanBox : TextBox
{
    public static readonly DependencyProperty SubmitCommandProperty = DependencyProperty.Register(
        nameof(SubmitCommand), typeof(ICommand), typeof(ScanBox));

    public static readonly DependencyProperty FeedbackSignalProperty = DependencyProperty.Register(
        nameof(FeedbackSignal), typeof(ScanFeedbackSignal), typeof(ScanBox),
        new PropertyMetadata(null, OnFeedbackSignalChanged));

    private readonly DispatcherTimer _flashTimer;

    public ScanBox()
    {
        _flashTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
        _flashTimer.Tick += (_, _) =>
        {
            _flashTimer.Stop();
            ClearValue(BackgroundProperty);
        };
    }

    public ICommand? SubmitCommand
    {
        get => (ICommand?)GetValue(SubmitCommandProperty);
        set => SetValue(SubmitCommandProperty, value);
    }

    public ScanFeedbackSignal? FeedbackSignal
    {
        get => (ScanFeedbackSignal?)GetValue(FeedbackSignalProperty);
        set => SetValue(FeedbackSignalProperty, value);
    }

    /// <summary>Puts the caret here with the text selected. Called after every completed action.</summary>
    public void FocusAndSelectAll()
    {
        Focus();
        Keyboard.Focus(this);
        SelectAll();
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        SelectAll();
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!IsKeyboardFocusWithin)
        {
            e.Handled = true;
            FocusAndSelectAll();
            return;
        }

        base.OnPreviewMouseLeftButtonDown(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Tab && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            Submit();
            return;
        }

        base.OnPreviewKeyDown(e);
    }

    private void Submit()
    {
        // Make sure the bound property has the scanned text before the command runs.
        GetBindingExpression(TextProperty)?.UpdateSource();

        var command = SubmitCommand;
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }

        SelectAll();
    }

    private static void OnFeedbackSignalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScanBox box && e.NewValue is ScanFeedbackSignal signal)
        {
            box.Flash(signal.Feedback);
        }
    }

    private void Flash(ScanFeedback feedback)
    {
        var key = feedback switch
        {
            ScanFeedback.Good => "ScanGoodBrush",
            ScanFeedback.Warning => "ScanWarningBrush",
            ScanFeedback.Error => "ScanErrorBrush",
            _ => null,
        };

        _flashTimer.Stop();
        if (key is null || TryFindResource(key) is not Brush brush)
        {
            ClearValue(BackgroundProperty);
            return;
        }

        Background = brush;
        _flashTimer.Start();
    }
}
