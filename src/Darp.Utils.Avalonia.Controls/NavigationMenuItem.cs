namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;

/// <summary> A page in a <see cref="NavigationMenu"/> with an optional icon and its label as content. </summary>
public sealed class NavigationMenuItem : ListBoxItem
{
    /// <summary> Defines the <see cref="Icon"/> property. </summary>
    public static readonly StyledProperty<object?> IconProperty = AvaloniaProperty.Register<
        NavigationMenuItem,
        object?
    >(nameof(Icon));

    /// <summary> Defines the <see cref="IsFooter"/> property. </summary>
    public static readonly StyledProperty<bool> IsFooterProperty = AvaloniaProperty.Register<NavigationMenuItem, bool>(
        nameof(IsFooter)
    );

    /// <summary> Gets or sets the icon shown next to the label. </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary> Gets or sets whether this item belongs at the bottom of the menu. </summary>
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
        if (
            change.Property == NavigationMenu.IsCompactProperty
            || change.Property == ContentProperty
            || change.Property == AutomationProperties.NameProperty
        )
        {
            string? tip = GetValue(NavigationMenu.IsCompactProperty)
                ? Content as string ?? SettingsCard.GetAutomationName(this, Content)
                : null;
            ToolTip.SetTip(this, tip);
        }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new NavigationMenuItemAutomationPeer(this);

    private sealed class NavigationMenuItemAutomationPeer(NavigationMenuItem owner)
        : ListItemAutomationPeer(owner),
            ISelectionItemProvider,
            IInvokeProvider
    {
        private readonly NavigationMenuItem _owner = owner;

        protected override string? GetNameCore() => SettingsCard.GetAutomationName(_owner, _owner.Content);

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
            // Only the app can clear the selection.
        }
    }
}
