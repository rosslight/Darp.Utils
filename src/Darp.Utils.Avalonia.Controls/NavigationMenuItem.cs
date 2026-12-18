namespace Darp.Utils.Avalonia.Controls;

using System.Diagnostics.CodeAnalysis;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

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
        if (change.Property == NavigationMenu.IsCompactProperty)
            PseudoClasses.Set(CompactPseudoClass, change.GetNewValue<bool>());
        // An open tip would keep showing what it showed before: the label after the menu expanded, or a tip of the app
        // that was removed. Avalonia does not close a tip that falls back to a tooltip, so the item closes it.
        if (
            (change.Property == NavigationMenu.IsCompactProperty || change.Property == ToolTip.TipProperty)
            && ToolTip.GetTip(this) is NavigationMenuItemToolTip
            && ToolTip.GetIsOpen(this)
        )
            ToolTip.SetIsOpen(this, false);
    }

    /// <summary> The first text of the label, e.g. a string, the text of a text block or of a templated data item </summary>
    private string? GetLabelText() =>
        Content as string
        ?? Presenter
            ?.GetVisualDescendants()
            .OfType<TextBlock>()
            .Select(text => text.Inlines?.Text ?? text.Text)
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));

    // The theme gives every item a NavigationMenuItemToolTip at the lowest priority, so that a tip of the app wins, also
    // one from a style. It shows the label while the menu is compact. The label can change in the meantime, e.g. through
    // a binding, so its text is taken when the tooltip opens.
    private void OnToolTipOpening(CancelRoutedEventArgs e)
    {
        object? appTip = ToolTip.GetTip(this);
        // Avalonia wraps a control tip of the app in a new tooltip whenever the label was shown in between, but leaves the
        // control in its previous wrapper, so it would get a second parent
        if (appTip is Control { Parent: ToolTip previous } and not ToolTip)
            previous.Content = null;
        if (appTip is not NavigationMenuItemToolTip tip)
            return;
        string? label = GetValue(NavigationMenu.IsCompactProperty) ? GetLabelText() : null;
        tip.Content = label;
        e.Cancel = string.IsNullOrEmpty(label);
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

        // The base names a control after its type and some data items after ToString, so the item is named after its label
        protected override string? GetNameCore() => SettingsCard.GetAutomationName(_owner, _owner.GetLabelText());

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

/// <summary> The tooltip of a <see cref="NavigationMenuItem"/>, which shows its label while the menu is compact </summary>
/// <remarks>
/// A tooltip itself, not its content: Avalonia wraps other tips in a new tooltip whenever the tip changes, which would
/// give the same content a second parent.
/// </remarks>
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the template"
)]
internal sealed class NavigationMenuItemToolTip : ToolTip
{
    protected override Type StyleKeyOverride => typeof(ToolTip);
}
