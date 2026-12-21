namespace Darp.Utils.Avalonia.Controls;

using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.LogicalTree;
using global::Avalonia.VisualTree;

/// <summary>
/// A page in a <see cref="NavigationMenu"/>: an optional icon and the <see cref="ContentControl.Content"/> as label.
/// While the menu is compact, only the icon is shown and the label is the tooltip, unless the app sets one.
/// </summary>
/// <remarks>
/// The label is the tooltip of the template part <c>PART_Root</c>, which takes the placement and delays of the item.
/// <see cref="ToolTip.TipProperty"/>, <see cref="ToolTip.IsOpenProperty"/> and the tooltip events of the item only concern
/// the tooltip of the app.
/// </remarks>
[PseudoClasses(CompactPseudoClass)]
[TemplatePart(LabelTipHostPart, typeof(Control))]
public sealed partial class NavigationMenuItem : ListBoxItem, ICommandSource
{
    private const string CompactPseudoClass = ":compact";

    // The part that shows the label as tooltip while the menu is compact, usually the root of the template
    private const string LabelTipHostPart = "PART_Root";

    private ToolTip? _labelTip;
    private Control? _labelTipHost;
    private IDisposable? _suspendedHotKey;

    /// <summary> The icon shown left of the label, e.g. a <see cref="PathIcon"/> </summary>
    [GeneratedStyledProperty]
    public partial object? Icon { get; set; }

    /// <summary> The window shortcut that invokes this item, like <see cref="Button.HotKey"/> </summary>
    [GeneratedStyledProperty(AddOwnerFrom = typeof(HotKeyManager))]
    public partial KeyGesture? HotKey { get; set; }

    /// <summary> Whether the item is shown at the bottom of the menu, e.g. the settings </summary>
    [GeneratedStyledProperty]
    public partial bool IsFooter { get; set; }

    ICommand ICommandSource.Command => InvokeCommand.Instance;

    object ICommandSource.CommandParameter => this;

    void ICommandSource.CanExecuteChanged(object sender, EventArgs e) { }

    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        _suspendedHotKey?.Dispose();
        _suspendedHotKey = null;
        base.OnAttachedToLogicalTree(e);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        // Like Button, unregister on detach. A temporary override preserves changes to the gesture while detached.
        if (HotKey is not null)
            _suspendedHotKey = SetValue(HotKeyProperty, null, BindingPriority.Animation);
        base.OnDetachedFromLogicalTree(e);
    }

    private sealed class InvokeCommand : ICommand
    {
        public static readonly InvokeCommand Instance = new();

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) =>
            parameter is NavigationMenuItem { IsVisible: true, Parent: NavigationMenu { IsVisible: true } menu }
            && menu.IsAttachedToVisualTree();

        public void Execute(object? parameter)
        {
            if (parameter is NavigationMenuItem { Parent: NavigationMenu menu } item)
                menu.InvokeItem(item);
        }
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        if (_labelTipHost is not null)
        {
            _labelTipHost.RemoveHandler(ToolTip.ToolTipOpeningEvent, OnLabelTipOpening);
            _labelTipHost.ClearValue(ToolTip.TipProperty);
        }
        _labelTipHost = e.NameScope.Find<Control>(LabelTipHostPart);
        _labelTipHost?.AddHandler(ToolTip.ToolTipOpeningEvent, OnLabelTipOpening);
        UpdateLabelTip();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == NavigationMenu.IsCompactProperty)
            PseudoClasses.Set(CompactPseudoClass, change.GetNewValue<bool>());
        if (change.Property == NavigationMenu.IsCompactProperty || change.Property == ToolTip.TipProperty)
            UpdateLabelTip();
    }

    // The label is the tip of a part of the template, not of the item, so that the tip of the app on the item stays as it
    // is and shows like on any other control. Without a tip of the app, also null, a compact item shows its label
    private void UpdateLabelTip() =>
        _labelTipHost?.SetValue(
            ToolTip.TipProperty,
            GetValue(NavigationMenu.IsCompactProperty) && ToolTip.GetTip(this) is null
                ? _labelTip ??= new ToolTip()
                : null
        );

    // The label can change while the menu is compact, e.g. through a binding, so its text is taken when the tip opens
    private void OnLabelTipOpening(object? sender, CancelRoutedEventArgs e)
    {
        string? label = GetLabelText();
        _labelTip?.Content = label;
        if (string.IsNullOrEmpty(label))
            e.Cancel = true;
    }

    /// <summary> The first text of the label, e.g. of a string, a text block or a templated data item </summary>
    private string? GetLabelText() =>
        Presenter
            ?.GetVisualDescendants()
            .OfType<TextBlock>()
            .Select(text => text.Inlines?.Text ?? text.Text)
            .FirstOrDefault(text => !string.IsNullOrEmpty(text))
        ?? Content as string;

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

        protected override string? GetAcceleratorKeyCore()
        {
            string? key = base.GetAcceleratorKeyCore();
            return string.IsNullOrWhiteSpace(key) ? _owner.HotKey?.ToString() : key;
        }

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
