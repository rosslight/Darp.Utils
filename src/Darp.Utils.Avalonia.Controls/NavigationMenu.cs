namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;

/// <summary>
/// The pages of an app as a vertical list of icons and labels, e.g. in the pane of a SplitView.
/// Arrow keys move focus. A click, tap, Enter, Space or a screen reader selects and invokes an item.
/// Requires <see cref="ControlStyles"/>.
/// </summary>
[PseudoClasses(CompactPseudoClass)]
public sealed class NavigationMenu : SelectingItemsControl
{
    private const string CompactPseudoClass = ":compact";

    /// <summary> Defines the <see cref="IsCompact"/> property. </summary>
    public static readonly StyledProperty<bool> IsCompactProperty = AvaloniaProperty.Register<NavigationMenu, bool>(
        nameof(IsCompact),
        inherits: true
    );

    /// <summary> Defines the <see cref="ItemInvoked"/> event. </summary>
    public static readonly RoutedEvent<NavigationMenuItemInvokedEventArgs> ItemInvokedEvent = RoutedEvent.Register<
        NavigationMenu,
        NavigationMenuItemInvokedEventArgs
    >(nameof(ItemInvoked), RoutingStrategies.Bubble);

    /// <summary> Gets or sets whether to show only icons, with labels as tooltips. </summary>
    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    /// <summary> Raised after user invocation, even when the item was already selected. </summary>
    public event EventHandler<NavigationMenuItemInvokedEventArgs>? ItemInvoked
    {
        add => AddHandler(ItemInvokedEvent, value);
        remove => RemoveHandler(ItemInvokedEvent, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsCompactProperty)
            PseudoClasses.Set(CompactPseudoClass, IsCompact);
        else if (
            change.Property == SelectedIndexProperty
            && SelectedIndex < 0
            && ItemsPanelRoot is NavigationMenuPanel panel
        )
        {
            // The selection anchor can still point at the previous item after clearing selection.
            if (panel.InVisualOrder().FirstOrDefault(item => item.IsVisible && item.IsEffectivelyEnabled) is { } first)
                KeyboardNavigation.SetTabOnceActiveElement(this, first);
        }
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
        // Leave the press to the scroll viewer so a pan can take capture before release.
        bool invoke = eventArgs switch
        {
            PointerReleasedEventArgs e => e.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased
                && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) == 0
                && new Rect(container.Bounds.Size).Contains(e.GetPosition(container)),
            KeyEventArgs e => ShouldTriggerSelection(container, e),
            _ => false,
        };
        if (eventArgs.Handled || !invoke || !InvokeItem(container))
            return false;
        eventArgs.Handled = true;
        return true;
    }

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
            items = items.SkipWhile(item => item != e.Source).Skip(1);
        items.FirstOrDefault(item => item.IsVisible && item.IsEffectivelyEnabled)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new NavigationMenuAutomationPeer(this);

    private sealed class NavigationMenuAutomationPeer(NavigationMenu owner) : SelectingItemsControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
    }
}

/// <summary> The item invoked by the user in a <see cref="NavigationMenu"/>. </summary>
public sealed class NavigationMenuItemInvokedEventArgs : RoutedEventArgs
{
    internal NavigationMenuItemInvokedEventArgs(object? item)
        : base(NavigationMenu.ItemInvokedEvent) => Item = item;

    /// <summary> Gets the data item or the directly declared <see cref="NavigationMenuItem"/>. </summary>
    public object? Item { get; }
}
