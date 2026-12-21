namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

/// <summary>
/// The pages of an app as a vertical list of icons and labels, e.g. in the pane of a SplitView.
/// The arrow keys only move the focus. A click, tap, Enter, Space, a <see cref="NavigationMenuItem.HotKey"/> or
/// a screen reader invokes an item. The menu selects the item and then raises <see cref="ItemInvoked"/>.
/// </summary>
/// <remarks>
/// An app with its own navigation state navigates on <see cref="ItemInvoked"/> and sets the selection from that state.
/// A simple app binds to the selection.
/// Requires <see cref="ControlStyles"/> to be added to the application styles.
/// </remarks>
[PseudoClasses(CompactPseudoClass)]
public sealed partial class NavigationMenu : SelectingItemsControl, ICustomKeyboardNavigation
{
    private const string CompactPseudoClass = ":compact";

    private TopLevel? _topLevel;

    /// <summary> Defines the <see cref="ItemInvoked"/> event. </summary>
    public static readonly RoutedEvent<NavigationMenuItemInvokedEventArgs> ItemInvokedEvent = RoutedEvent.Register<
        NavigationMenu,
        NavigationMenuItemInvokedEventArgs
    >(nameof(ItemInvoked), RoutingStrategies.Bubble);

    /// <summary>
    /// Whether only the icons are shown, with the labels as tooltips. A <see cref="NavigationSplitView"/> sets this for the
    /// menu in its pane.
    /// </summary>
    [GeneratedStyledProperty(Inherits = true)]
    public partial bool IsCompact { get; set; }

    /// <summary>
    /// Raised when the user invokes an item, also when it is already selected. Setting the selection from code never raises it.
    /// </summary>
    /// <remarks>
    /// The item is selected before the event. An app that can refuse to navigate, e.g. because of unsaved changes, has to put
    /// the selection back. A binding of the selection does not do that, as its source did not change.
    /// </remarks>
    public event EventHandler<NavigationMenuItemInvokedEventArgs>? ItemInvoked
    {
        add => AddHandler(ItemInvokedEvent, value);
        remove => RemoveHandler(ItemInvokedEvent, value);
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
        base.OnDetachedFromVisualTree(e);
    }

    // Let the focused control handle its own shortcuts first. A closed pane hides the menu but leaves
    // its shortcuts available, so check the visibility of the item itself.
    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsVisible)
            return;
        // A menu added to a closed pane has not had a layout pass to create its item containers.
        if (ItemsPanelRoot is null)
        {
            ApplyStyling();
            ApplyTemplate();
            Presenter?.ApplyTemplate();
        }
        if (ItemsPanelRoot is not { } panel)
            return;
        foreach (Control child in panel.Children)
        {
            if (child is NavigationMenuItem { IsVisible: true, HotKey: { } key } && key.Matches(e) && InvokeItem(child))
            {
                e.Handled = true;
                return;
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsCompactProperty)
            PseudoClasses.Set(CompactPseudoClass, IsCompact);
    }

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new NavigationMenuItem();

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<NavigationMenuItem>(item, out recycleKey);

    /// <inheritdoc/>
    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(eventArgs);
        // Like a button, an item reacts to the release, so that a pan can still take the press to scroll the list
        bool invoke = eventArgs switch
        {
            PointerReleasedEventArgs e => e.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased
                && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Meta)) == 0
                && new Rect(container.Bounds.Size).Contains(e.GetPosition(container)),
            KeyEventArgs e => ShouldTriggerSelection(container, e),
            _ => false,
        };
        if (eventArgs.Handled || !invoke || !InvokeItem(container))
            return false;
        eventArgs.Handled = true;
        return true;
    }

    /// <summary> Selects the item of the container and raises <see cref="ItemInvoked"/> </summary>
    /// <returns> Whether the item was invoked, which a disabled item is not </returns>
    internal bool InvokeItem(Control container)
    {
        int index = IndexFromContainer(container);
        if (index < 0 || !container.IsEffectivelyEnabled)
            return false;
        object? item = ItemsView[index];
        SelectedIndex = index;
        RaiseEvent(new NavigationMenuItemInvokedEventArgs(item));
        return true;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key is not (Key.Up or Key.Down or Key.Home or Key.End) || ItemsPanelRoot is not NavigationMenuPanel panel)
        {
            base.OnKeyDown(e);
            return;
        }

        IEnumerable<NavigationMenuItem> items = panel.InVisualOrder();
        if (e.Key is Key.Up or Key.End)
            items = items.Reverse();
        if (e.Key is Key.Up or Key.Down)
        {
            // The key can come from a control inside the item
            NavigationMenuItem? current = (e.Source as Visual)?.FindAncestorOfType<NavigationMenuItem>(
                includeSelf: true
            );
            items = items.SkipWhile(item => item != current).Skip(1);
        }
        items.FirstOrDefault(CanFocus)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    // The menu is a single tab stop. Tab leaves it in one step and enters it at the selected item, otherwise at the first
    // item. The entry is looked up when Tab is pressed, so it follows the selection and items that became disabled.
    (bool handled, IInputElement? next) ICustomKeyboardNavigation.GetNext(
        IInputElement element,
        NavigationDirection direction
    )
    {
        if (direction is not (NavigationDirection.Next or NavigationDirection.Previous))
            return (false, null);
        if (IsInside(element))
            return (true, null);
        NavigationMenuItem? entry = GetTabEntry();
        return (entry is not null, entry);
    }

    /// <inheritdoc/>
    protected override void OnGettingFocus(FocusChangingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnGettingFocus(e);
        // Tab can also reach the menu without asking it, e.g. by wrapping around from inside or from a control with its
        // own Tab handling, and can land on a control inside an item. It still enters at the entry.
        if (
            e.NavigationMethod == NavigationMethod.Tab
            && IsInside(e.NewFocusedElement)
            && GetTabEntry() is { } entry
            && e.NewFocusedElement != entry
        )
            e.TrySetNewFocusedElement(entry);
    }

    private NavigationMenuItem? GetTabEntry() =>
        ContainerFromIndex(SelectedIndex) is NavigationMenuItem selected && CanFocus(selected)
            ? selected
            : (ItemsPanelRoot as NavigationMenuPanel)?.InVisualOrder().FirstOrDefault(CanFocus);

    private bool IsInside(IInputElement? element) => element is Visual visual && this.IsVisualAncestorOf(visual);

    private static bool CanFocus(NavigationMenuItem item) =>
        item.IsVisible && item.IsEffectivelyEnabled && item.Focusable;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new NavigationMenuAutomationPeer(this);

    private sealed class NavigationMenuAutomationPeer(NavigationMenu owner) : SelectingItemsControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
    }
}

/// <summary> The item that the user invoked in a <see cref="NavigationMenu"/> </summary>
public sealed class NavigationMenuItemInvokedEventArgs : RoutedEventArgs
{
    internal NavigationMenuItemInvokedEventArgs(object? item)
        : base(NavigationMenu.ItemInvokedEvent) => Item = item;

    /// <summary> The data item, or the <see cref="NavigationMenuItem"/> itself when it is declared directly </summary>
    public object? Item { get; }
}
