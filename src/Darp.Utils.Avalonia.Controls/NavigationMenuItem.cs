namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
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

    private ToolTip? _labelTip;

    static NavigationMenuItem()
    {
        ToolTip.TipProperty.OverrideMetadata<NavigationMenuItem>(
            new StyledPropertyMetadata<object?>(coerce: CoerceTip)
        );
        ToolTip.ToolTipOpeningEvent.AddClassHandler<NavigationMenuItem>((item, e) => item.OnToolTipOpening(e));
    }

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
        {
            PseudoClasses.Set(CompactPseudoClass, change.GetNewValue<bool>());
            CoerceValue(ToolTip.TipProperty);
        }
        else if (change.Property == ToolTip.TipProperty)
        {
            OnTipChanged(change.NewValue);
        }
    }

    // A tip of the app wins, also null. Without one, a compact item shows its label, and an expanded one has no tip, so
    // that Avalonia closes the label when the menu expands and shows the tip of an ancestor instead.
    private static object? CoerceTip(AvaloniaObject sender, object? tip) =>
        tip
        ?? (
            sender is NavigationMenuItem item && item.GetValue(NavigationMenu.IsCompactProperty)
                ? item._labelTip ??= new ToolTip()
                : null
        );

    // Works around two gaps of Avalonia's tooltips, which the label tip coming and going makes likely. Avalonia wraps a
    // control tip in a new tooltip but leaves it in the tooltip that showed it before, which would give it a second
    // parent. And it keeps an open tooltip of the app when the tip falls back to the label, which is a tooltip itself.
    private void OnTipChanged(object? tip)
    {
        if (tip is Control { Parent: ToolTip previous } and not ToolTip)
            previous.Content = null;
        if (tip != _labelTip || _labelTip is null)
            return;
        _labelTip.Content = GetLabelText();
        // Closing right away could interrupt a tooltip that is opening, e.g. when an opening handler removed the tip
        if (ToolTip.GetIsOpen(this))
            Dispatcher.UIThread.Post(() => ToolTip.SetIsOpen(this, false));
    }

    /// <summary> The first text of the label, e.g. a string, the text of a text block or of a templated data item </summary>
    private string? GetLabelText() =>
        Content as string
        ?? Presenter
            ?.GetVisualDescendants()
            .OfType<TextBlock>()
            .Select(text => text.Inlines?.Text ?? text.Text)
            .FirstOrDefault(text => !string.IsNullOrEmpty(text));

    // The label can change while the menu is compact, e.g. through a binding, so its text is taken when the tip opens
    private void OnToolTipOpening(CancelRoutedEventArgs e)
    {
        if (_labelTip is null || ToolTip.GetTip(this) != _labelTip)
            return;
        string? label = GetLabelText();
        _labelTip.Content = label;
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
