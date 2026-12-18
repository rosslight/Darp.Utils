namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Data;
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
    private (ToolTip Holder, Control Tip)? _takenTip;
    private int _openings;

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
            // Once the app removed all its tips, Avalonia would coerce the last one again. Setting and removing a value
            // makes it forget that tip
            if (GetBaseValue(ToolTip.TipProperty).HasValue)
                CoerceValue(ToolTip.TipProperty);
            else
                SetValue(ToolTip.TipProperty, null, BindingPriority.Template)?.Dispose();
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

    // Works around two gaps of Avalonia's tooltips, which the label tip coming and going makes likely.
    // Avalonia shows a control tip in a new tooltip unless the last one held it, but leaves it in the tooltip that held it,
    // which would give it a second parent. So the control leaves that tooltip, and goes back once the app sets it again.
    // And Avalonia keeps an open tooltip when the tip changes to a tooltip, like the label. So the label is reopened.
    private void OnTipChanged(object? tip)
    {
        if (tip is Control { Parent: ToolTip holder } control and not ToolTip)
        {
            holder.Content = null;
            _takenTip = holder == _labelTip ? null : (holder, control);
        }
        else if (tip is ToolTip { Content: null } emptied && _takenTip is { } taken && taken.Holder == emptied)
        {
            _takenTip = null;
            if (taken.Tip.Parent is ToolTip current)
                current.Content = null;
            if (taken.Tip.Parent is null)
                emptied.Content = taken.Tip;
        }
        if (tip != _labelTip || _labelTip is null)
            return;
        _labelTip.Content = GetLabelText();
        if (!ToolTip.GetIsOpen(this))
            return;
        // Not right away, which could interrupt a tooltip that is opening, e.g. when an opening handler removed the tip.
        // A tooltip that opened in the meantime shows the label already
        int openings = _openings;
        Dispatcher.UIThread.Post(() =>
        {
            if (openings != _openings || !ToolTip.GetIsOpen(this))
                return;
            ToolTip.SetIsOpen(this, false);
            ToolTip.SetIsOpen(this, true);
        });
    }

    /// <summary> The first text of the label, e.g. of a string, a text block or a templated data item </summary>
    private string? GetLabelText() =>
        Presenter
            ?.GetVisualDescendants()
            .OfType<TextBlock>()
            .Select(text => text.Inlines?.Text ?? text.Text)
            .FirstOrDefault(text => !string.IsNullOrEmpty(text))
        ?? Content as string;

    // The label can change while the menu is compact, e.g. through a binding, so its text is taken when the tip opens
    private void OnToolTipOpening(CancelRoutedEventArgs e)
    {
        _openings++;
        if (_labelTip is null || ToolTip.GetTip(this) != _labelTip)
            return;
        string? label = GetLabelText();
        _labelTip.Content = label;
        if (string.IsNullOrEmpty(label))
            e.Cancel = true;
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
