namespace Darp.Utils.Dialog.Avalonia;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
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
    // The resource keys and defaults of the WinUI ContentDialog for the size of the dialog box.
    // XAML has no default for a missing resource, so the sizes are bound here
    private static readonly (StyledProperty<double> Property, string Key, double Default)[] SizeResources =
    [
        (MinWidthProperty, "ContentDialogMinWidth", 320),
        (MaxWidthProperty, "ContentDialogMaxWidth", 548),
        (MinHeightProperty, "ContentDialogMinHeight", 184),
        (MaxHeightProperty, "ContentDialogMaxHeight", 756),
    ];

    private TaskCompletionSource<ContentDialogResult>? _showing;
    private TopLevel? _topLevel;
    private IInputElement? _previousFocus;

    public ContentDialog()
    {
        InitializeComponent();
        PrimaryButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Primary);
        SecondaryButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Secondary);
        CloseButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Close);
        // The sizes are template values, like in the template of the WinUI ContentDialog.
        // So an application style with a class overrides them, e.g. '.wide Border#DialogBox'
        foreach ((StyledProperty<double> property, var key, var defaultValue) in SizeResources)
        {
            IObservable<object?> value = DialogBox.GetResourceObservable(key, x => x is double ? x : defaultValue);
            DialogBox.Bind(property, value, BindingPriority.Template);
        }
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
        if (e.Key is Key.Escape && IsClosingOnEscape)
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

    private void OnButtonClick(ContentDialogButton button)
    {
        if (_showing is not null)
            ButtonClick?.Invoke(button);
    }

    // The content first, then the default button, then the other buttons, then the dialog itself to receive keys
    private InputElement GetInitialFocus()
    {
        static bool CanFocus(InputElement? element) =>
            element is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true };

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
