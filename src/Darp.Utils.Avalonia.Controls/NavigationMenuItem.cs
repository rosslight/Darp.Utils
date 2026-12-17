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
    }

    /// <summary> The first text of the label, e.g. a string, the text of a text block or of a templated data item </summary>
    private string? GetLabelText() =>
        Content as string
        ?? Presenter
            ?.GetVisualDescendants()
            .OfType<TextBlock>()
            .Select(text => text.Text)
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));

    // While the menu is compact, the theme sets the tip to a NavigationMenuItemToolTip, so that a tip of the app wins.
    // The label can change while the menu is compact, e.g. through a binding, so the text is taken when the tip opens.
    private void OnToolTipOpening(CancelRoutedEventArgs e)
    {
        if (ToolTip.GetTip(this) is not NavigationMenuItemToolTip tip)
            return;
        tip.Text = ControlAutomationPeer.CreatePeerForElement(this).GetName();
        e.Cancel = string.IsNullOrEmpty(tip.Text);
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

/// <summary> The tooltip of a compact <see cref="NavigationMenuItem"/>, which shows the label of the item </summary>
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the template"
)]
internal sealed class NavigationMenuItemToolTip : TextBlock
{
    protected override Type StyleKeyOverride => typeof(TextBlock);
}
