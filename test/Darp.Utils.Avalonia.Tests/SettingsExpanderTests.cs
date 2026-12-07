namespace Darp.Utils.Avalonia.Tests;

using global::Avalonia;
using Darp.Utils.Avalonia.Controls;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.LogicalTree;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class SettingsExpanderTests
{
    [AvaloniaFact]
    public void Header_ShouldShowSettingsCardWithAllHeaderParts()
    {
        var action = new Button();
        var expander = new SettingsExpander
        {
            Header = "Header",
            Description = "Description",
            ActionButton = action,
        };

        Show(expander);

        SettingsCard card = expander.GetVisualDescendants().OfType<SettingsCard>().Single();
        card.Header.ShouldBe("Header");
        card.Description.ShouldBe("Description");
        card.GetVisualDescendants().OfType<TextBlock>().ShouldContain(x => x.Text == "Header");
        action.GetVisualAncestors().ShouldContain(card);
        action.GetLogicalParent().ShouldBe(card);
    }

    [AvaloniaFact]
    public void ClickingHeaderCard_ShouldExpandAndShowItems()
    {
        var expander = new SettingsExpander { Header = "Header", ItemsSource = new[] { "Item" } };
        Window window = Show(expander);
        SettingsCard headerCard = expander.GetVisualDescendants().OfType<SettingsCard>().Single();

        Click(window, headerCard);

        expander.IsExpanded.ShouldBeTrue();
        expander.ContainerFromIndex(0).ShouldNotBeNull().IsEffectivelyVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ClickableCard_ShouldBeFocusableAndRaiseClick()
    {
        var card = new SettingsCard { Header = "Header", IsClickEnabled = true };
        var clicks = 0;
        card.Click += (_, _) => clicks++;
        Window window = Show(card);

        Click(window, card);

        clicks.ShouldBe(1);
        card.Focusable.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void PassiveCard_ShouldNotBeFocusableOrRaiseClick()
    {
        var card = new SettingsCard { Header = "Header" };
        var clicks = 0;
        card.Click += (_, _) => clicks++;
        Window window = Show(card);

        Click(window, card);

        clicks.ShouldBe(0);
        card.Focusable.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void CardItems_ShouldBeShownAsRows()
    {
        var directCard = new SettingsCard { Header = "Direct" };
        var expander = new SettingsExpander { IsExpanded = true, Items = { directCard } };
        var templatedExpander = new SettingsExpander
        {
            IsExpanded = true,
            ItemsSource = new[] { "Templated" },
            ItemTemplate = new FuncDataTemplate<string>((header, _) => new SettingsCard { Header = header }),
        };
        var standaloneCard = new SettingsCard { Header = "Standalone" };
        Show(new StackPanel { Children = { expander, templatedExpander, standaloneCard } });

        SettingsCard templatedCard = templatedExpander
            .GetVisualDescendants()
            .OfType<SettingsCard>()
            .Single(x => Equals(x.Header, "Templated"));
        SettingsCard headerCard = expander.GetVisualDescendants().OfType<SettingsCard>().First();
        directCard.CornerRadius.ShouldBe(new CornerRadius(0));
        directCard.BorderThickness.ShouldBe(new Thickness(0, 1, 0, 0));
        templatedCard.CornerRadius.ShouldBe(new CornerRadius(0));
        headerCard.BorderThickness.ShouldBe(new Thickness(0));
        standaloneCard.BorderThickness.ShouldBe(new Thickness(1));
    }

    [AvaloniaTheory]
    [InlineData(Key.Enter, PhysicalKey.Enter)]
    [InlineData(Key.Space, PhysicalKey.Space)]
    public void KeyInHeaderAction_ShouldNotToggle(Key key, PhysicalKey physicalKey)
    {
        var textBox = new TextBox();
        var expander = new SettingsExpander { Header = "Header", ActionButton = textBox };
        Window window = Show(expander);
        textBox.Focus();

        window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
        window.KeyRelease(key, RawInputModifiers.None, physicalKey, null);

        expander.IsExpanded.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void EnterInClickableCardContent_ShouldNotClickCard()
    {
        var textBox = new TextBox();
        var card = new SettingsCard { IsClickEnabled = true, Content = textBox };
        var clicks = 0;
        card.Click += (_, _) => clicks++;
        Window window = Show(card);
        textBox.Focus();

        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);

        clicks.ShouldBe(0);
    }

    [AvaloniaFact]
    public void CardContent_ShouldBeNamedAfterHeaderUnlessItHasItsOwnText()
    {
        var comboBox = new ComboBox();
        var checkBox = new CheckBox { Content = "Own text" };
        var label = new TextBlock { Text = "Label" };
        var labeledBox = new TextBox { [AutomationProperties.LabeledByProperty] = label };
        var iconButton = new Button { Content = new PathIcon() };
        var namedButton = new Button { Content = new PathIcon(), [AutomationProperties.NameProperty] = "Named" };
        var card = new SettingsCard { Header = "Header", Content = comboBox };
        Show(
            new StackPanel
            {
                Children =
                {
                    card,
                    new SettingsCard { Header = "Header", Content = checkBox },
                    label,
                    new SettingsCard { Header = "Header", Content = labeledBox },
                    new SettingsCard { Header = "Icon", Content = iconButton },
                    new SettingsCard { Header = "Icon", Content = namedButton },
                },
            }
        );

        GetName(comboBox).ShouldBe("Header");
        GetName(checkBox).ShouldBe("Own text");
        GetName(labeledBox).ShouldBe("Label");
        GetName(iconButton).ShouldBe("Icon");
        GetName(namedButton).ShouldBe("Named");

        card.Header = "Changed";
        GetName(comboBox).ShouldBe("Changed");
        card.Header = null;
        AutomationProperties.GetLabeledBy(comboBox).ShouldBeNull();
        card.Header = "Header";
        card.Content = null;
        AutomationProperties.GetLabeledBy(comboBox).ShouldBeNull();
    }

    [AvaloniaFact]
    public void CardContent_ShouldKeepTextThatArrivesLater()
    {
        var checkBox = new CheckBox();
        var card = new SettingsCard { Header = "Header", Content = checkBox };
        Show(card);
        GetName(checkBox).ShouldBe("Header");

        checkBox.Content = "Own text";
        GetName(checkBox).ShouldBe("Own text");
        checkBox.Content = null;
        card.Header = null;
        AutomationProperties.GetLabeledBy(checkBox).ShouldBeNull();
    }

    [AvaloniaFact]
    public void CardPeer_ShouldBeNamedAfterVisibleText()
    {
        var inlineHeader = new TextBlock { Inlines = [new Run("Inline "), new Run("header")] };
        var inlineCard = new SettingsCard { Header = inlineHeader };
        var textCard = new SettingsCard { IsClickEnabled = true, Content = "Reset" };
        Show(new StackPanel { Children = { inlineCard, textCard } });

        GetName(inlineCard).ShouldBe("Inline header");
        GetName(textCard).ShouldBe("Reset");
    }

    [AvaloniaFact]
    public void ExpanderPeer_ShouldExpandAndCollapse()
    {
        var expander = new SettingsExpander { Header = "Header" };
        Show(expander);
        AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(expander);
        IExpandCollapseProvider provider = peer.GetProvider<IExpandCollapseProvider>().ShouldNotBeNull();

        provider.Expand();
        expander.IsExpanded.ShouldBeTrue();
        provider.ExpandCollapseState.ShouldBe(ExpandCollapseState.Expanded);
        provider.Collapse();
        expander.IsExpanded.ShouldBeFalse();
        ControlAutomationPeer
            .CreatePeerForElement(expander.GetVisualDescendants().OfType<Expander>().Single())
            .IsControlElement()
            .ShouldBeFalse();
    }

    [AvaloniaFact]
    public void Peers_ShouldBeNamedAfterHeaderUnlessNamedExplicitly()
    {
        var header = new TextBlock { Text = "Header" };
        var expander = new SettingsExpander { Header = header };
        var namedExpander = new SettingsExpander { Header = "Name", [AutomationProperties.NameProperty] = "Name" };
        var label = new TextBlock { Text = "Label" };
        var labeledExpander = new SettingsExpander
        {
            Header = "Header",
            [AutomationProperties.LabeledByProperty] = label,
        };
        Show(new StackPanel { Children = { expander, namedExpander, label, labeledExpander } });
        ToggleButton toggle = expander.GetVisualDescendants().OfType<ToggleButton>().Single();
        ToggleButton namedToggle = namedExpander.GetVisualDescendants().OfType<ToggleButton>().Single();

        GetName(expander).ShouldBe("Header");
        GetName(toggle).ShouldBe("Header");
        ControlAutomationPeer
            .CreatePeerForElement(expander)
            .GetAutomationControlType()
            .ShouldBe(AutomationControlType.Group);

        header.Text = "Changed";
        namedExpander.Header = "Other";

        GetName(expander).ShouldBe("Changed");
        GetName(toggle).ShouldBe("Changed");
        GetName(namedExpander).ShouldBe("Name");
        GetName(namedToggle).ShouldBe("Name");
        GetName(labeledExpander).ShouldBe("Label");
        GetName(labeledExpander.GetVisualDescendants().OfType<ToggleButton>().Single()).ShouldBe("Label");
    }

    [AvaloniaFact]
    public void CardPeer_ShouldBeInvokableAndNamedOnlyWhenClickable()
    {
        var passiveCard = new SettingsCard { Header = "Passive" };
        var clickableCard = new SettingsCard
        {
            Header = new TextBlock { Text = "Clickable" },
            IsClickEnabled = true,
        };
        Show(new StackPanel { Children = { passiveCard, clickableCard } });

        ControlAutomationPeer.CreatePeerForElement(passiveCard).GetProvider<IInvokeProvider>().ShouldBeNull();
        AutomationPeer clickablePeer = ControlAutomationPeer.CreatePeerForElement(clickableCard);
        clickablePeer.GetProvider<IInvokeProvider>().ShouldNotBeNull();
        clickablePeer.GetName().ShouldBe("Clickable");
    }

    private static string GetName(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    private static void Click(Window window, Visual target)
    {
        Point center = target.TranslatePoint(target.Bounds.Center - target.Bounds.Position, window).ShouldNotBeNull();
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        window.UpdateLayout();
    }

    private static Window Show(Control control)
    {
        var window = new Window
        {
            Width = 800,
            Height = 600,
            Content = control,
        };
        window.Show();
        window.UpdateLayout();
        return window;
    }
}
