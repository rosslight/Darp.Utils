namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

/// <summary>
/// The shell of an app: a <see cref="NavigationMenu"/> in the pane and the page as content. The pane follows the width of
/// the control. It is open beside the page, shows only the icons, or is hidden. In the last two cases it opens over the page.
/// </summary>
/// <remarks>
/// The control sets <see cref="SplitView.DisplayMode"/> to <see cref="SplitViewDisplayMode.CompactInline"/>,
/// <see cref="SplitViewDisplayMode.CompactOverlay"/> or <see cref="SplitViewDisplayMode.Overlay"/>.
/// The button that opens the pane belongs to the app, e.g. in its title bar, and calls <see cref="TogglePane"/>.
/// A pane over the page closes when the menu in it navigates, on Escape and on a click on the page.
/// The background, border and corners of the control are those of the page.
/// <see cref="SplitView.PanePlacement"/> has no effect: the pane is on the left, or on the right in a right-to-left layout.
/// Requires <see cref="ControlStyles"/> to be added to the application styles.
/// </remarks>
[TemplatePart(PaneRootPart, typeof(Panel))]
public sealed partial class NavigationSplitView : SplitView
{
    private const string PaneRootPart = "PART_PaneRoot";

    private Panel? _paneRoot;
    private TopLevel? _topLevel;
    private IInputElement? _focusedBeforeOpening;

    // Whether the user wants the pane open while there is room for it, kept while the control is too narrow
    private bool _isOpenBesidePage = true;

    static NavigationSplitView()
    {
        DisplayModeProperty.OverrideDefaultValue<NavigationSplitView>(SplitViewDisplayMode.CompactInline);
        IsPaneOpenProperty.OverrideDefaultValue<NavigationSplitView>(true);
        NavigationMenu.ItemInvokedEvent.AddClassHandler<NavigationSplitView>((view, e) => view.OnNavigated(e));
        SelectingItemsControl.SelectionChangedEvent.AddClassHandler<NavigationSplitView>(
            (view, e) => view.OnNavigated(e)
        );
    }

    /// <summary> The width from which the closed pane shows the icons. It is hidden below, so never with 0. </summary>
    [GeneratedStyledProperty(DefaultValue = 641d)]
    public partial double CompactModeThresholdWidth { get; set; }

    /// <summary> The width from which the pane is open beside the page </summary>
    [GeneratedStyledProperty(DefaultValue = 1008d)]
    public partial double ExpandedModeThresholdWidth { get; set; }

    private bool IsPaneOverPage => IsPaneOpen && DisplayMode is not SplitViewDisplayMode.CompactInline;

    /// <summary> Opens or closes the pane, e.g. as command of a button </summary>
    public void TogglePane() => SetCurrentValue(IsPaneOpenProperty, !IsPaneOpen);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _paneRoot = e.NameScope.Find<Panel>(PaneRootPart);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        _topLevel?.KeyDown += OnTopLevelKeyDown;
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevel?.KeyDown -= OnTopLevelKeyDown;
        _topLevel = null;
        _focusedBeforeOpening = null;
        // The base stops listening for clicks outside the pane and does not start again for a pane that is still open
        ClosePaneOverPage();
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateDisplayMode();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        // The base hides the pane, which takes the focus from it
        IInputElement? focused =
            change.Property == IsPaneOpenProperty ? _topLevel?.FocusManager?.GetFocusedElement() : null;
        base.OnPropertyChanged(change);
        if (
            change.Property == CompactModeThresholdWidthProperty
            || change.Property == ExpandedModeThresholdWidthProperty
        )
            UpdateDisplayMode();
        else if (change.Property == IsPaneOpenProperty)
            OnIsPaneOpenChanged(focused);
    }

    private void OnIsPaneOpenChanged(IInputElement? focused)
    {
        if (DisplayMode is SplitViewDisplayMode.CompactInline)
            _isOpenBesidePage = IsPaneOpen;
        if (IsPaneOpen)
        {
            _focusedBeforeOpening = focused;
            return;
        }
        // The focus goes back to the button that opened the pane instead of getting lost with the hidden item
        if (DisplayMode is SplitViewDisplayMode.Overlay && IsInPane(focused))
            _focusedBeforeOpening?.Focus();
        _focusedBeforeOpening = null;
    }

    private void UpdateDisplayMode()
    {
        // Not laid out yet
        if (Bounds.Width == 0)
            return;
        SplitViewDisplayMode mode =
            Bounds.Width >= ExpandedModeThresholdWidth ? SplitViewDisplayMode.CompactInline
            : Bounds.Width >= CompactModeThresholdWidth ? SplitViewDisplayMode.CompactOverlay
            : SplitViewDisplayMode.Overlay;
        if (mode == DisplayMode)
            return;
        SetCurrentValue(DisplayModeProperty, mode);
        bool isOpen = mode is SplitViewDisplayMode.CompactInline && _isOpenBesidePage;
        if (isOpen != IsPaneOpen)
            SetCurrentValue(IsPaneOpenProperty, isOpen);
    }

    // The selection also moves without the user picking an item, e.g. with the back button of the app
    private void OnNavigated(RoutedEventArgs e)
    {
        if (e.Source is NavigationMenu menu && IsInPane(menu))
            ClosePaneOverPage();
    }

    // The base only sees Escape with the focus inside, but the button that opened the pane is outside
    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Escape && ClosePaneOverPage())
            e.Handled = true;
    }

    private bool ClosePaneOverPage()
    {
        if (!IsPaneOverPage)
            return false;
        SetCurrentValue(IsPaneOpenProperty, false);
        return true;
    }

    private bool IsInPane(IInputElement? element) =>
        element is Visual visual && _paneRoot is not null && _paneRoot.IsVisualAncestorOf(visual);
}
