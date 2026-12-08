namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Metadata;
using global::Avalonia.Input;
using global::Avalonia.Layout;

/// <summary>
/// A card that shows a single setting with an icon, a header, a description and an action, e.g. a button or toggle.
/// The <see cref="ContentControl.Content"/> is shown as the action right of the header, or below it,
/// see <see cref="ContentOrientation"/>. A card without header, description and icon only shows its content, aligned left.
/// </summary>
/// <remarks>
/// The card is passive by default. Set <see cref="IsClickEnabled"/> to make the whole card behave like a button,
/// e.g. to navigate to a settings page.
/// Requires <see cref="ControlStyles"/> to be added to the application styles.
/// </remarks>
[PseudoClasses(NarrowPseudoClass, VeryNarrowPseudoClass, ContentOnlyPseudoClass)]
public sealed class SettingsCard : Button
{
    private const string NarrowPseudoClass = ":narrow";
    private const string VeryNarrowPseudoClass = ":very-narrow";
    private const string ContentOnlyPseudoClass = ":content-only";

    /// <summary> Below this width the card is <c>:narrow</c> and moves horizontal content below the header </summary>
    public const double NarrowThreshold = 476;

    /// <summary> Below this width the card is <c>:very-narrow</c> and hides the header icon as well </summary>
    public const double VeryNarrowThreshold = 286;

    /// <summary> Defines the <see cref="Header"/> property. </summary>
    public static readonly StyledProperty<object?> HeaderProperty = AvaloniaProperty.Register<SettingsCard, object?>(
        nameof(Header)
    );

    /// <summary> Defines the <see cref="HeaderIcon"/> property. </summary>
    public static readonly StyledProperty<object?> HeaderIconProperty = AvaloniaProperty.Register<
        SettingsCard,
        object?
    >(nameof(HeaderIcon));

    /// <summary> Defines the <see cref="Description"/> property. </summary>
    public static readonly StyledProperty<object?> DescriptionProperty = AvaloniaProperty.Register<
        SettingsCard,
        object?
    >(nameof(Description));

    /// <summary> Defines the <see cref="ActionIcon"/> property. </summary>
    public static readonly StyledProperty<object?> ActionIconProperty = AvaloniaProperty.Register<
        SettingsCard,
        object?
    >(nameof(ActionIcon));

    /// <summary> Defines the <see cref="ActionIconToolTip"/> property. </summary>
    public static readonly StyledProperty<string?> ActionIconToolTipProperty = AvaloniaProperty.Register<
        SettingsCard,
        string?
    >(nameof(ActionIconToolTip));

    /// <summary> Defines the <see cref="IsActionIconVisible"/> property. </summary>
    public static readonly StyledProperty<bool> IsActionIconVisibleProperty = AvaloniaProperty.Register<
        SettingsCard,
        bool
    >(nameof(IsActionIconVisible), defaultValue: true);

    /// <summary> Defines the <see cref="IsClickEnabled"/> property. </summary>
    public static readonly StyledProperty<bool> IsClickEnabledProperty = AvaloniaProperty.Register<SettingsCard, bool>(
        nameof(IsClickEnabled)
    );

    /// <summary> Defines the <see cref="ContentOrientation"/> property. </summary>
    public static readonly StyledProperty<Orientation> ContentOrientationProperty = AvaloniaProperty.Register<
        SettingsCard,
        Orientation
    >(nameof(ContentOrientation));

    static SettingsCard()
    {
        // A passive card must not take focus away from its action
        FocusableProperty.OverrideDefaultValue<SettingsCard>(false);
        IsClickEnabledProperty.Changed.AddClassHandler<SettingsCard>(
            (card, change) => card.SetCurrentValue(FocusableProperty, change.GetNewValue<bool>())
        );
        HeaderProperty.Changed.AddClassHandler<SettingsCard>(
            (card, _) =>
            {
                card.UpdateContentOnly();
                card.UpdateContentLabel();
            }
        );
        ContentProperty.Changed.AddClassHandler<SettingsCard>(
            (card, change) => card.OnContentChanged(change.OldValue as Control)
        );
        DescriptionProperty.Changed.AddClassHandler<SettingsCard>((card, _) => card.UpdateContentOnly());
        HeaderIconProperty.Changed.AddClassHandler<SettingsCard>((card, _) => card.UpdateContentOnly());
    }

    /// <summary> Initializes a new instance of the <see cref="SettingsCard"/> class. </summary>
    public SettingsCard()
    {
        // Toggle switches in cards are compact, as in WinUI: no minimum width, which would leave a gap to the card's edge,
        // and less space around the switch, which would make the card taller than its header
        Resources["ToggleSwitchThemeMinWidth"] = 0d;
        Resources["ToggleSwitchPreContentMargin"] = new GridLength(8);
        Resources["ToggleSwitchPostContentMargin"] = new GridLength(8);
        UpdateContentOnly();
    }

    /// <summary> The title of the setting </summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary> The icon shown left of the header </summary>
    public object? HeaderIcon
    {
        get => GetValue(HeaderIconProperty);
        set => SetValue(HeaderIconProperty, value);
    }

    /// <summary> The description shown below the header </summary>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary> The icon shown on the far right of a clickable card. Defaults to a chevron. </summary>
    public object? ActionIcon
    {
        get => GetValue(ActionIconProperty);
        set => SetValue(ActionIconProperty, value);
    }

    /// <summary> The tooltip of the <see cref="ActionIcon"/> </summary>
    public string? ActionIconToolTip
    {
        get => GetValue(ActionIconToolTipProperty);
        set => SetValue(ActionIconToolTipProperty, value);
    }

    /// <summary> Whether the <see cref="ActionIcon"/> is shown when <see cref="IsClickEnabled"/> is set </summary>
    public bool IsActionIconVisible
    {
        get => GetValue(IsActionIconVisibleProperty);
        set => SetValue(IsActionIconVisibleProperty, value);
    }

    /// <summary> Whether the whole card can be clicked and focused like a button </summary>
    public bool IsClickEnabled
    {
        get => GetValue(IsClickEnabledProperty);
        set => SetValue(IsClickEnabledProperty, value);
    }

    /// <summary>
    /// <see cref="Orientation.Horizontal"/> shows the content right of the header. Below a card width of
    /// <see cref="NarrowThreshold"/> it moves below the header, below <see cref="VeryNarrowThreshold"/> the header icon is hidden as well.
    /// <see cref="Orientation.Vertical"/> always shows the content below the header.
    /// </summary>
    public Orientation ContentOrientation
    {
        get => GetValue(ContentOrientationProperty);
        set => SetValue(ContentOrientationProperty, value);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        // The layout only changes the card's height, so switching the layout cannot change these states again
        double width = Bounds.Width;
        PseudoClasses.Set(NarrowPseudoClass, width < NarrowThreshold);
        PseudoClasses.Set(VeryNarrowPseudoClass, width < VeryNarrowThreshold);
    }

    /// <summary> The name a screen reader announces: an explicit name or label, otherwise the header </summary>
    internal static string? GetAutomationName(Control owner, object? header)
    {
        string? name = AutomationProperties.GetName(owner);
        if (string.IsNullOrEmpty(name) && AutomationProperties.GetLabeledBy(owner) is { } label)
            name = ControlAutomationPeer.CreatePeerForElement(label).GetName();
        return string.IsNullOrEmpty(name) ? GetHeaderName(header) : name;
    }

    /// <summary> The text a screen reader announces for a header, e.g. a string or the text of a text block </summary>
    private static string? GetHeaderName(object? header) =>
        header switch
        {
            string text => text,
            Control control => ControlAutomationPeer.CreatePeerForElement(control).GetName(),
            _ => null,
        };

    private void OnContentChanged(Control? oldContent)
    {
        if (oldContent is not null)
        {
            oldContent.PropertyChanged -= OnContentPropertyChanged;
            if (AutomationProperties.GetLabeledBy(oldContent) == this)
                oldContent.ClearValue(AutomationProperties.LabeledByProperty);
        }
        if (Content is Control content)
            content.PropertyChanged += OnContentPropertyChanged;
        UpdateContentLabel();
    }

    // The content can get its own text later, e.g. through a binding
    private void OnContentPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentProperty)
            UpdateContentLabel();
    }

    /// <summary>
    /// Lets screen readers name the content, e.g. a combo box or an icon button, after the card.
    /// Content with its own text, e.g. a check box, and content that is labeled otherwise keep their name
    /// </summary>
    private void UpdateContentLabel()
    {
        if (Content is not Control content)
            return;
        bool labelContent = Header is not null && content is not ContentControl { Content: string or TextBlock };
        Control? label = AutomationProperties.GetLabeledBy(content);
        if (labelContent && label is null)
            content.SetCurrentValue(AutomationProperties.LabeledByProperty, this);
        else if (!labelContent && label == this)
            content.ClearValue(AutomationProperties.LabeledByProperty);
    }

    private void UpdateContentOnly() =>
        PseudoClasses.Set(ContentOnlyPseudoClass, Header is null && Description is null && HeaderIcon is null);

    /// <inheritdoc />
    protected override void OnClick()
    {
        if (IsClickEnabled)
            base.OnClick();
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        // Leave the event unhandled so a parent, e.g. the expander header, can react to it
        if (IsClickEnabled)
            base.OnPointerPressed(e);
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (IsClickEnabled)
            base.OnPointerReleased(e);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Keys that the content, e.g. a text box, does not handle must not click the card
        if (IsClickEnabled && e?.Source == this)
            base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (IsClickEnabled && e?.Source == this)
            base.OnKeyUp(e);
    }

    /// <inheritdoc />
    protected override AutomationPeer OnCreateAutomationPeer() => new SettingsCardAutomationPeer(this);
}

/// <summary> Exposes a <see cref="SettingsCard"/> as a button when it is clickable and as a group otherwise </summary>
/// <param name="owner"> The card </param>
internal sealed class SettingsCardAutomationPeer(SettingsCard owner) : ButtonAutomationPeer(owner)
{
    private readonly SettingsCard _owner = owner;

    /// <inheritdoc />
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        _owner.IsClickEnabled ? AutomationControlType.Button : AutomationControlType.Group;

    // The base would fall back to the content, which gives the name of its type for a control
    /// <inheritdoc />
    protected override string? GetNameCore()
    {
        string? name = SettingsCard.GetAutomationName(_owner, _owner.Header);
        return string.IsNullOrEmpty(name) ? _owner.Content as string : name;
    }

    /// <inheritdoc />
    protected override object? GetProviderCore(Type providerType) =>
        providerType == typeof(IInvokeProvider) && !_owner.IsClickEnabled ? null : base.GetProviderCore(providerType);
}
