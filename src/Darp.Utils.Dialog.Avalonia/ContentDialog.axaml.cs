namespace Darp.Utils.Dialog.Avalonia;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

/// <summary>
/// A dialog shown over a window with a title, content and up to three buttons, like the WinUI ContentDialog.
/// A button is shown when its text is set. Clicks are reported by <see cref="ButtonClick"/>, which decides whether to close.
/// Escape clicks the close button, or closes the dialog when there is none.
/// Enter clicks the default button, unless the focused control handles it, e.g. another button.
/// </summary>
internal sealed partial class ContentDialog : UserControl
{
    private TaskCompletionSource<ContentDialogResult>? _showing;
    private TopLevel? _topLevel;
    private IInputElement? _previousFocus;

    public ContentDialog()
    {
        InitializeComponent();
        LosingFocus += OnLosingFocus;
        PrimaryButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Primary);
        SecondaryButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Secondary);
        CloseButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Close);
        UpdateButtons();
    }

    /// <summary> Occurs when a button was clicked, also by escape or enter. The dialog stays open </summary>
    public event Action<ContentDialogButton>? ButtonClick;

    public string? Title
    {
        get => TitleBlock.Text;
        set => TitleBlock.Text = value;
    }

    public object? DialogContent
    {
        get => ContentHost.Content;
        set => ContentHost.Content = value;
    }

    /// <summary> The button that is highlighted and clicked by enter </summary>
    public ContentDialogButton DefaultButton
    {
        get;
        set
        {
            field = value;
            UpdateButtons();
        }
    }

    public bool IsClosingOnEscape { get; set; } = true;

    public Button? GetButton(ContentDialogButton button) =>
        button switch
        {
            ContentDialogButton.Primary => PrimaryButton,
            ContentDialogButton.Secondary => SecondaryButton,
            ContentDialogButton.Close => CloseButton,
            _ => null,
        };

    public void SetButtonText(ContentDialogButton button, string? text)
    {
        GetButton(button)?.Content = text;
        UpdateButtons();
    }

    /// <summary> Shows the dialog over a window until <see cref="Close"/> is called or the window closes </summary>
    /// <param name="topLevel"> The window to show the dialog over. Defaults to the active or main window </param>
    /// <returns> The result passed to <see cref="Close"/> </returns>
    public Task<ContentDialogResult> ShowAsync(TopLevel? topLevel)
    {
        if (_showing is not null)
            throw new InvalidOperationException("The dialog is already shown");
        topLevel ??=
            GetDefaultTopLevel() ?? throw new InvalidOperationException("There is no window to show the dialog over");
        OverlayLayer overlayLayer =
            OverlayLayer.GetOverlayLayer(topLevel)
            ?? throw new InvalidOperationException("The window has no overlay layer to show the dialog in");

        // The task is taken first, as the dialog can be closed while it is added
        var showing = new TaskCompletionSource<ContentDialogResult>();
        _showing = showing;
        _topLevel = topLevel;
        _previousFocus = topLevel.FocusManager?.GetFocusedElement();
        topLevel.Closed += OnTopLevelClosed;
        overlayLayer.Children.Add(this);
        return showing.Task;
    }

    public void Close(ContentDialogResult result)
    {
        if (_showing is not { } showing)
            return;
        _showing = null;
        // Focus goes back only if this dialog has it, not e.g. a dialog shown over this one
        var hasFocus =
            _topLevel?.FocusManager?.GetFocusedElement() is not Visual focused
            || focused == this
            || this.IsVisualAncestorOf(focused);
        _topLevel?.Closed -= OnTopLevelClosed;
        _topLevel = null;
        (this.GetVisualParent() as OverlayLayer)?.Children.Remove(this);
        if (hasFocus)
            _previousFocus?.Focus();
        _previousFocus = null;
        showing.SetResult(result);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (_showing is not null)
            GetInitialFocus().Focus();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != IsKeyboardFocusWithinProperty || IsKeyboardFocusWithin)
            return;

        // A detached child can no longer bubble LostFocus to the dialog. Avalonia still reports
        // the old focus here, so only recover if that control can no longer hold focus.
        if (_topLevel?.FocusManager?.GetFocusedElement() is InputElement previous && !CanFocus(previous))
            Dispatcher.Post(RestoreFocusIfMissing);
    }

    private void RestoreFocusIfMissing()
    {
        // Let Avalonia finish moving focus before deciding whether the dialog needs to take it.
        if (_topLevel is null or Window { IsActive: false })
            return;
        if (_topLevel.FocusManager?.GetFocusedElement() is null)
            Focus();
    }

    // The overlay layer places its children like a canvas. The dialog covers all of it
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        return new Size(
            double.IsInfinity(availableSize.Width) ? size.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? size.Height : availableSize.Height
        );
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _showing is null)
            return;
        if (e.Key is Key.Tab && IsFocused)
        {
            // A control may have become focusable since the dialog took focus.
            e.Handled = true;
            IInputElement? target = e.KeyModifiers.HasFlag(KeyModifiers.Shift)
                ? FocusManager.FindLastFocusableElement(DialogBox)
                : FocusManager.FindFirstFocusableElement(DialogBox);
            target?.Focus(NavigationMethod.Tab, e.KeyModifiers);
        }
        else if (e.Key is Key.Escape && IsClosingOnEscape)
        {
            e.Handled = true;
            if (CloseButton.IsVisible)
                OnButtonClick(ContentDialogButton.Close);
            else
                Close(ContentDialogResult.None);
        }
        else if (e.Key is Key.Enter && GetButton(DefaultButton) is { IsEffectivelyEnabled: true, IsVisible: true })
        {
            e.Handled = true;
            OnButtonClick(DefaultButton);
        }
    }

    private static TopLevel? GetDefaultTopLevel() =>
        Application.Current?.ApplicationLifetime switch
        {
            IClassicDesktopStyleApplicationLifetime desktop => desktop.Windows.FirstOrDefault(x => x.IsActive)
                ?? desktop.MainWindow,
            ISingleViewApplicationLifetime singleView => TopLevel.GetTopLevel(singleView.MainView),
            _ => null,
        };

    private void OnTopLevelClosed(object? sender, EventArgs e) => Close(ContentDialogResult.None);

    private void OnLosingFocus(object? sender, FocusChangingEventArgs e)
    {
        // Keep the current tab stop when a backdrop click would focus the dialog itself.
        if (e.NavigationMethod == NavigationMethod.Pointer && e.NewFocusedElement == this)
            e.TryCancel();
    }

    private void OnButtonClick(ContentDialogButton button)
    {
        if (_showing is not null)
            ButtonClick?.Invoke(button);
    }

    private static bool CanFocus(InputElement? element) =>
        element is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true }
        && element.IsAttachedToVisualTree();

    // The content first, then the default button, then the other buttons, then the dialog itself to receive keys
    private InputElement GetInitialFocus()
    {
        return ContentHost.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(CanFocus)
            ?? new[] { GetButton(DefaultButton), PrimaryButton, SecondaryButton, CloseButton }.FirstOrDefault(CanFocus)
            ?? (InputElement)this;
    }

    // Like WinUI, the buttons share the width equally. A single button takes the right half
    private void UpdateButtons()
    {
        var count = 0;
        foreach (
            ContentDialogButton kind in (ContentDialogButton[])
                [ContentDialogButton.Primary, ContentDialogButton.Secondary, ContentDialogButton.Close]
        )
        {
            Button button = GetButton(kind)!;
            button.IsVisible = button.Content is string { Length: > 0 };
            button.Classes.Set("accent", kind == DefaultButton);
            count += button.IsVisible ? 1 : 0;
        }
        CommandSpace.IsVisible = count > 0;
        CommandSpace.Columns = Math.Max(count, 2);
        CommandSpace.FirstColumn = count == 1 ? 1 : 0;
    }
}
