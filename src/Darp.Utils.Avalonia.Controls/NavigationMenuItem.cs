namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Interactivity;

/// <summary>
/// A page in a <see cref="NavigationMenu"/>: an optional icon and the <see cref="ContentControl.Content"/> as label.
/// While the menu is compact, only the icon is shown and the label is the tooltip.
/// </summary>
[PseudoClasses(CompactPseudoClass)]
public sealed class NavigationMenuItem : ListBoxItem
{
    private const string CompactPseudoClass = ":compact";

    /// <summary> Defines the <see cref="Icon"/> property. </summary>
    public static readonly StyledProperty<object?> IconProperty = AvaloniaProperty.Register<
        NavigationMenuItem,
        object?
    >(nameof(Icon));

    /// <summary> Defines the <see cref="IsFooter"/> property. </summary>
    public static readonly StyledProperty<bool> IsFooterProperty = AvaloniaProperty.Register<NavigationMenuItem, bool>(
        nameof(IsFooter)
    );

    static NavigationMenuItem() =>
        ToolTip.ToolTipOpeningEvent.AddClassHandler<NavigationMenuItem>((item, e) => item.OnToolTipOpening(e));

    /// <summary> The icon shown left of the label, e.g. a <see cref="PathIcon"/> </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary> Whether the item is shown at the bottom of the menu, e.g. the settings </summary>
    public bool IsFooter
    {
        get => GetValue(IsFooterProperty);
        set => SetValue(IsFooterProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property != NavigationMenu.IsCompactProperty)
            return;
        bool isCompact = change.GetNewValue<bool>();
        PseudoClasses.Set(CompactPseudoClass, isCompact);
        // A tooltip opens only when there is a tip. Its text is taken when it opens, see OnToolTipOpening
        if (isCompact)
            ToolTip.SetTip(this, string.Empty);
        else
            ClearValue(ToolTip.TipProperty);
    }

    // The label can change while the menu is compact, e.g. through a binding or a template, so the tip is the name of
    // the item at the moment the tooltip opens. Content without text gets no tooltip.
    private void OnToolTipOpening(CancelRoutedEventArgs e)
    {
        string? name = ControlAutomationPeer.CreatePeerForElement(this).GetName();
        if (string.IsNullOrEmpty(name))
            e.Cancel = true;
        else
            ToolTip.SetTip(this, name);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new NavigationMenuItemAutomationPeer(this);

    /// <summary> Selecting or invoking the item from a screen reader invokes it like a click </summary>
    private sealed class NavigationMenuItemAutomationPeer(NavigationMenuItem owner)
        : ListItemAutomationPeer(owner),
            ISelectionItemProvider,
            IInvokeProvider
    {
        private readonly NavigationMenuItem _owner = owner;

        // The base names a data item after its template and a control after its type, so a control is named after its text
        protected override string? GetNameCore() =>
            _owner.Content is Control content ? SettingsCard.GetAutomationName(_owner, content) : base.GetNameCore();

        public void Invoke()
        {
            EnsureEnabled();
            if (_owner.Parent is NavigationMenu menu)
                menu.InvokeItem(_owner);
        }

        void ISelectionItemProvider.Select() => Invoke();

        void ISelectionItemProvider.AddToSelection() => Invoke();

        void ISelectionItemProvider.RemoveFromSelection()
        {
            // Only the app can clear the selection
        }
    }
}
