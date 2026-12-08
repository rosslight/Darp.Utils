namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

/// <summary>
/// A dialog shown over a window with a title, content and up to three buttons, like the WinUI ContentDialog.
/// A button is shown when its text is set. Escape closes the dialog like the close button.
/// Enter clicks the default button, unless the focused control handles it, e.g. another button.
/// </summary>
/// <remarks> Requires <see cref="ControlStyles"/> to be added to the application styles. </remarks>
[TemplatePart(PrimaryButtonPart, typeof(Button))]
[TemplatePart(SecondaryButtonPart, typeof(Button))]
[TemplatePart(CloseButtonPart, typeof(Button))]
[TemplatePart(CommandSpacePart, typeof(UniformGrid))]
public sealed class ContentDialog : ContentControl
{
    private const string PrimaryButtonPart = "PART_PrimaryButton";
    private const string SecondaryButtonPart = "PART_SecondaryButton";
    private const string CloseButtonPart = "PART_CloseButton";
    private const string CommandSpacePart = "PART_CommandSpace";

    /// <summary> Defines the <see cref="Title"/> property. </summary>
    public static readonly StyledProperty<object?> TitleProperty = AvaloniaProperty.Register<ContentDialog, object?>(
        nameof(Title)
    );

    /// <summary> Defines the <see cref="PrimaryButtonText"/> property. </summary>
    public static readonly StyledProperty<string?> PrimaryButtonTextProperty = AvaloniaProperty.Register<
        ContentDialog,
        string?
    >(nameof(PrimaryButtonText));

    /// <summary> Defines the <see cref="SecondaryButtonText"/> property. </summary>
    public static readonly StyledProperty<string?> SecondaryButtonTextProperty = AvaloniaProperty.Register<
        ContentDialog,
        string?
    >(nameof(SecondaryButtonText));

    /// <summary> Defines the <see cref="CloseButtonText"/> property. </summary>
    public static readonly StyledProperty<string?> CloseButtonTextProperty = AvaloniaProperty.Register<
        ContentDialog,
        string?
    >(nameof(CloseButtonText));

    /// <summary> Defines the <see cref="IsPrimaryButtonEnabled"/> property. </summary>
    public static readonly StyledProperty<bool> IsPrimaryButtonEnabledProperty = AvaloniaProperty.Register<
        ContentDialog,
        bool
    >(nameof(IsPrimaryButtonEnabled), defaultValue: true);

    /// <summary> Defines the <see cref="IsSecondaryButtonEnabled"/> property. </summary>
    public static readonly StyledProperty<bool> IsSecondaryButtonEnabledProperty = AvaloniaProperty.Register<
        ContentDialog,
        bool
    >(nameof(IsSecondaryButtonEnabled), defaultValue: true);

    /// <summary> Defines the <see cref="DefaultButton"/> property. </summary>
    public static readonly StyledProperty<ContentDialogButton> DefaultButtonProperty = AvaloniaProperty.Register<
        ContentDialog,
        ContentDialogButton
    >(nameof(DefaultButton));

    private Button? _primaryButton;
    private Button? _secondaryButton;
    private Button? _closeButton;
    private UniformGrid? _commandSpace;
    private TaskCompletionSource<ContentDialogResult>? _showing;
    private TaskCompletionSource<ContentDialogResult>? _submitPendingFor;
    private TaskCompletionSource<ContentDialogResult>? _closePendingFor;
    private TopLevel? _topLevel;
    private IInputElement? _previousFocus;

    static ContentDialog()
    {
        PrimaryButtonTextProperty.Changed.AddClassHandler<ContentDialog>((dialog, _) => dialog.UpdateButtons());
        SecondaryButtonTextProperty.Changed.AddClassHandler<ContentDialog>((dialog, _) => dialog.UpdateButtons());
        CloseButtonTextProperty.Changed.AddClassHandler<ContentDialog>((dialog, _) => dialog.UpdateButtons());
        DefaultButtonProperty.Changed.AddClassHandler<ContentDialog>((dialog, _) => dialog.UpdateButtons());
    }

    /// <summary> The title shown above the content </summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary> The text of the primary button. The button is shown when the text is set </summary>
    public string? PrimaryButtonText
    {
        get => GetValue(PrimaryButtonTextProperty);
        set => SetValue(PrimaryButtonTextProperty, value);
    }

    /// <summary> The text of the secondary button. The button is shown when the text is set </summary>
    public string? SecondaryButtonText
    {
        get => GetValue(SecondaryButtonTextProperty);
        set => SetValue(SecondaryButtonTextProperty, value);
    }

    /// <summary> The text of the close button. The button is shown when the text is set </summary>
    public string? CloseButtonText
    {
        get => GetValue(CloseButtonTextProperty);
        set => SetValue(CloseButtonTextProperty, value);
    }

    /// <summary> Whether the primary button can be clicked </summary>
    public bool IsPrimaryButtonEnabled
    {
        get => GetValue(IsPrimaryButtonEnabledProperty);
        set => SetValue(IsPrimaryButtonEnabledProperty, value);
    }

    /// <summary> Whether the secondary button can be clicked </summary>
    public bool IsSecondaryButtonEnabled
    {
        get => GetValue(IsSecondaryButtonEnabledProperty);
        set => SetValue(IsSecondaryButtonEnabledProperty, value);
    }

    /// <summary> The button that is highlighted and clicked by Enter, unless the focused control handles it </summary>
    public ContentDialogButton DefaultButton
    {
        get => GetValue(DefaultButtonProperty);
        set => SetValue(DefaultButtonProperty, value);
    }

    /// <summary> Occurs when the primary button was clicked. Cancel the event to keep the dialog open </summary>
    public event EventHandler<ContentDialogButtonClickEventArgs>? PrimaryButtonClick;

    /// <summary> Occurs when the secondary button was clicked. Cancel the event to keep the dialog open </summary>
    public event EventHandler<ContentDialogButtonClickEventArgs>? SecondaryButtonClick;

    /// <summary> Occurs when the close button was clicked or escape was pressed. Cancel the event to keep the dialog open </summary>
    public event EventHandler<ContentDialogButtonClickEventArgs>? CloseButtonClick;

    /// <summary> Occurs when the dialog is shown and laid out </summary>
    public event EventHandler? Opened;

    /// <summary>
    /// Shows the dialog over a window until a button closes it, <see cref="Hide"/> is called or the window closes
    /// </summary>
    /// <param name="topLevel"> The window to show the dialog over. Defaults to the active or main window </param>
    /// <returns> The button that closed the dialog </returns>
    /// <exception cref="InvalidOperationException">
    /// The dialog is already shown, there is no window to show it over or <see cref="ControlStyles"/> are missing
    /// </exception>
    public Task<ContentDialogResult> ShowAsync(TopLevel? topLevel = null)
    {
        if (_showing is not null)
            throw new InvalidOperationException("The dialog is already shown");
        topLevel ??=
            GetDefaultTopLevel() ?? throw new InvalidOperationException("There is no window to show the dialog over");
        OverlayLayer overlayLayer =
            OverlayLayer.GetOverlayLayer(topLevel)
            ?? throw new InvalidOperationException("The window has no overlay layer to show the dialog in");

        // Without its theme the dialog has no buttons and could not be closed
        if (Theme is null && !topLevel.TryFindResource(typeof(ContentDialog), out _))
        {
            throw new InvalidOperationException(
                "The dialog has no theme. Add the ControlStyles of Darp.Utils.Avalonia.Controls to the application styles"
            );
        }

        // The task is taken first, as the dialog can be hidden while it is added
        var showing = new TaskCompletionSource<ContentDialogResult>();
        _showing = showing;
        _topLevel = topLevel;
        _previousFocus = topLevel.FocusManager?.GetFocusedElement();
        topLevel.Closed += OnTopLevelClosed;
        overlayLayer.Children.Add(this);
        return showing.Task;
    }

    /// <summary> Closes the dialog with <see cref="ContentDialogResult.None"/> </summary>
    public void Hide() => Close(ContentDialogResult.None);

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        SetButton(ref _primaryButton, e.NameScope.Find<Button>(PrimaryButtonPart), OnPrimaryButtonClick);
        SetButton(ref _secondaryButton, e.NameScope.Find<Button>(SecondaryButtonPart), OnSecondaryButtonClick);
        SetButton(ref _closeButton, e.NameScope.Find<Button>(CloseButtonPart), OnCloseButtonClick);
        _commandSpace = e.NameScope.Find<UniformGrid>(CommandSpacePart);
        UpdateButtons();
    }

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (_showing is null)
            return;
        GetInitialFocus().Focus();
        Opened?.Invoke(this, EventArgs.Empty);
    }

    // The overlay layer places its children like a canvas. The dialog covers all of it
    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        return new Size(
            double.IsInfinity(availableSize.Width) ? size.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? size.Height : availableSize.Height
        );
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is null || e.Handled || _showing is null)
            return;
        if (e.Key is Key.Escape)
        {
            e.Handled = true;
            if (string.IsNullOrEmpty(CloseButtonText))
                Hide();
            else
                OnButtonClick(ContentDialogButton.Close);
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

    private static void SetButton(ref Button? field, Button? button, EventHandler<RoutedEventArgs> onClick)
    {
        field?.Click -= onClick;
        field = button;
        field?.Click += onClick;
    }

    private void OnTopLevelClosed(object? sender, EventArgs e) => Hide();

    private void OnPrimaryButtonClick(object? sender, RoutedEventArgs e) => OnButtonClick(ContentDialogButton.Primary);

    private void OnSecondaryButtonClick(object? sender, RoutedEventArgs e) =>
        OnButtonClick(ContentDialogButton.Secondary);

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e) => OnButtonClick(ContentDialogButton.Close);

    private ref TaskCompletionSource<ContentDialogResult>? PendingFor(bool isClose) =>
        ref isClose ? ref _closePendingFor : ref _submitPendingFor;

    // A click handler can keep the dialog open, also after asynchronous work with a deferral
    private async void OnButtonClick(ContentDialogButton button)
    {
        // A pending click of the same showing blocks clicks of its kind. A pending primary or secondary click
        // does not block the close button, so the user can cancel its work. A click of an earlier showing does not block
        var isClose = button is not (ContentDialogButton.Primary or ContentDialogButton.Secondary);
        if (_showing is not { } showing || PendingFor(isClose) == showing)
            return;
        var args = new ContentDialogButtonClickEventArgs();
        EventHandler<ContentDialogButtonClickEventArgs>? handler = button switch
        {
            ContentDialogButton.Primary => PrimaryButtonClick,
            ContentDialogButton.Secondary => SecondaryButtonClick,
            _ => CloseButtonClick,
        };
        PendingFor(isClose) = showing;
        try
        {
            handler?.Invoke(this, args);
            await args.WaitForDeferralsAsync().ConfigureAwait(true);
        }
        finally
        {
            if (PendingFor(isClose) == showing)
                PendingFor(isClose) = null;
        }
        // The dialog might have been hidden while waiting
        if (args.Cancel || showing != _showing)
            return;
        Close(
            button switch
            {
                ContentDialogButton.Primary => ContentDialogResult.Primary,
                ContentDialogButton.Secondary => ContentDialogResult.Secondary,
                _ => ContentDialogResult.None,
            }
        );
    }

    private void Close(ContentDialogResult result)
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

    private Button? GetButton(ContentDialogButton button) =>
        button switch
        {
            ContentDialogButton.Primary => _primaryButton,
            ContentDialogButton.Secondary => _secondaryButton,
            ContentDialogButton.Close => _closeButton,
            _ => null,
        };

    // The content first, then the default button, then the other buttons, then the dialog itself to receive keys
    private InputElement GetInitialFocus()
    {
        static bool CanFocus(InputElement element) =>
            element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible;

        InputElement? content = (Presenter as Visual)
            ?.GetVisualDescendants()
            .OfType<InputElement>()
            .FirstOrDefault(CanFocus);
        if (content is not null)
            return content;
        if (GetButton(DefaultButton) is { } defaultButton && CanFocus(defaultButton))
            return defaultButton;
        return (InputElement?)
                new[] { _primaryButton, _secondaryButton, _closeButton }.FirstOrDefault(x =>
                    x is not null && CanFocus(x)
                )
            ?? this;
    }

    // Like WinUI, the buttons share the width equally. A single button takes the right half
    private void UpdateButtons()
    {
        var count = 0;
        count += UpdateButton(_primaryButton, PrimaryButtonText, ContentDialogButton.Primary);
        count += UpdateButton(_secondaryButton, SecondaryButtonText, ContentDialogButton.Secondary);
        count += UpdateButton(_closeButton, CloseButtonText, ContentDialogButton.Close);
        if (_commandSpace is null)
            return;
        _commandSpace.IsVisible = count > 0;
        _commandSpace.Columns = Math.Max(count, 2);
        _commandSpace.FirstColumn = count == 1 ? 1 : 0;
    }

    private int UpdateButton(Button? button, string? text, ContentDialogButton kind)
    {
        var isVisible = !string.IsNullOrEmpty(text);
        if (button is null)
            return isVisible ? 1 : 0;
        button.IsVisible = isVisible;
        button.Classes.Set("accent", kind == DefaultButton);
        return isVisible ? 1 : 0;
    }
}
