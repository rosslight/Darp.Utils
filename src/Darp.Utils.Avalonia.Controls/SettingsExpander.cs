namespace Darp.Utils.Avalonia.Controls;

using System.Diagnostics.CodeAnalysis;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;

/// <summary>
/// An expander whose header looks like a <see cref="SettingsCard"/>. The items are shown when the expander is expanded.
/// <see cref="SettingsCard"/> items are shown as rows separated by dividers.
/// </summary>
/// <remarks> Requires <see cref="ControlStyles"/> to be added to the application styles. </remarks>
public sealed class SettingsExpander : ItemsControl
{
    /// <summary> Defines the <see cref="Header"/> property. </summary>
    public static readonly StyledProperty<object?> HeaderProperty =
        SettingsCard.HeaderProperty.AddOwner<SettingsExpander>();

    /// <summary> Defines the <see cref="HeaderIcon"/> property. </summary>
    public static readonly StyledProperty<object?> HeaderIconProperty =
        SettingsCard.HeaderIconProperty.AddOwner<SettingsExpander>();

    /// <summary> Defines the <see cref="Description"/> property. </summary>
    public static readonly StyledProperty<object?> DescriptionProperty =
        SettingsCard.DescriptionProperty.AddOwner<SettingsExpander>();

    /// <summary> Defines the <see cref="ActionButton"/> property. </summary>
    public static readonly StyledProperty<object?> ActionButtonProperty = AvaloniaProperty.Register<
        SettingsExpander,
        object?
    >(nameof(ActionButton));

    /// <summary> Defines the <see cref="IsExpanded"/> property. </summary>
    public static readonly StyledProperty<bool> IsExpandedProperty =
        Expander.IsExpandedProperty.AddOwner<SettingsExpander>(
            new StyledPropertyMetadata<bool>(defaultBindingMode: BindingMode.TwoWay)
        );

    /// <inheritdoc cref="SettingsCard.Header"/>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc cref="SettingsCard.HeaderIcon"/>
    public object? HeaderIcon
    {
        get => GetValue(HeaderIconProperty);
        set => SetValue(HeaderIconProperty, value);
    }

    /// <inheritdoc cref="SettingsCard.Description"/>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary> The action shown in the header, e.g. a button or toggle </summary>
    public object? ActionButton
    {
        get => GetValue(ActionButtonProperty);
        set => SetValue(ActionButtonProperty, value);
    }

    /// <summary> Whether the items are shown </summary>
    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new SettingsExpanderAutomationPeer(this);
}

/// <summary> The toggle in the header of a <see cref="SettingsExpander"/> </summary>
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the template"
)]
internal sealed class SettingsExpanderToggle : ToggleButton
{
    // Keys that the header's action, e.g. a text box, does not handle must not toggle the expander
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Source == this)
            base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Source == this)
            base.OnKeyUp(e);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SettingsExpanderToggleAutomationPeer(this);

    // The toggle is named like its expander. Its content, the header card, would only give the name of its type
    private sealed class SettingsExpanderToggleAutomationPeer(SettingsExpanderToggle owner)
        : ToggleButtonAutomationPeer(owner)
    {
        protected override string? GetNameCore()
        {
            string? name = AutomationProperties.GetName(Owner);
            return string.IsNullOrEmpty(name) && Owner.FindAncestorOfType<SettingsExpander>() is { } expander
                ? ControlAutomationPeer.CreatePeerForElement(expander).GetName()
                : name;
        }
    }
}

/// <summary> Exposes a <see cref="SettingsExpander"/> as an expandable group named after its header </summary>
internal sealed class SettingsExpanderAutomationPeer : ControlAutomationPeer, IExpandCollapseProvider
{
    private readonly SettingsExpander _owner;

    /// <summary> Initializes a new instance of the <see cref="SettingsExpanderAutomationPeer"/> class. </summary>
    /// <param name="owner"> The expander </param>
    public SettingsExpanderAutomationPeer(SettingsExpander owner)
        : base(owner)
    {
        _owner = owner;
        Owner.PropertyChanged += (_, change) =>
        {
            if (change.Property == SettingsExpander.IsExpandedProperty)
            {
                RaisePropertyChangedEvent(
                    ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                    ToState(change.GetOldValue<bool>()),
                    ToState(change.GetNewValue<bool>())
                );
            }
        };
    }

    /// <inheritdoc />
    public ExpandCollapseState ExpandCollapseState => ToState(_owner.IsExpanded);

    /// <inheritdoc />
    public bool ShowsMenu => false;

    /// <inheritdoc />
    public void Expand() => _owner.SetCurrentValue(SettingsExpander.IsExpandedProperty, true);

    /// <inheritdoc />
    public void Collapse() => _owner.SetCurrentValue(SettingsExpander.IsExpandedProperty, false);

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc />
    protected override string? GetNameCore() => SettingsCard.GetAutomationName(_owner, _owner.Header);

    private static ExpandCollapseState ToState(bool isExpanded) =>
        isExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
}
