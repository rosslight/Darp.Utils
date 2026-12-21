namespace Darp.Utils.Avalonia.Controls.Tests;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Primitives.PopupPositioning;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class NavigationMenuTests
{
    [AvaloniaFact]
    public void Tab_ShouldEnterAtTheSelectedOrFirstEnabledItem_AndLeaveInOneStep()
    {
        var before = new Button();
        var after = new Button();
        var footer = new NavigationMenuItem { IsFooter = true };
        var first = new NavigationMenuItem();
        var second = new NavigationMenuItem();
        var menu = new NavigationMenu { Items = { footer, first, second } };
        Window window = Show(new StackPanel { Children = { before, menu, after } });

        before.Focus();
        Press(window, Key.Tab, PhysicalKey.Tab);
        first.IsFocused.ShouldBeTrue("without a selection, Tab enters at the top");
        Press(window, Key.Down, PhysicalKey.ArrowDown);
        Press(window, Key.Tab, PhysicalKey.Tab);
        after.IsFocused.ShouldBeTrue("Tab leaves in one step");

        menu.SelectedItem = footer;
        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);
        footer.IsFocused.ShouldBeTrue("Shift+Tab enters at the selected item");
        Press(window, Key.Up, PhysicalKey.ArrowUp);
        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);
        before.IsFocused.ShouldBeTrue("Shift+Tab leaves in one step");
        Press(window, Key.Tab, PhysicalKey.Tab);
        footer.IsFocused.ShouldBeTrue("the item focused last does not move the entry away from the selection");

        before.Focus();
        footer.IsEnabled = false;
        first.IsEnabled = false;
        Press(window, Key.Tab, PhysicalKey.Tab);
        second.IsFocused.ShouldBeTrue("disabled items are skipped, also when they are selected");
    }

    [AvaloniaFact]
    public void Tab_ShouldEnterAtTheSelectedItem_WhenItWrapsAroundIntoTheMenu()
    {
        var first = new NavigationMenuItem();
        var second = new NavigationMenuItem();
        var selected = new NavigationMenuItem();
        var menu = new NavigationMenu { Items = { first, second, selected }, SelectedIndex = 2 };
        Window window = Show(
            new StackPanel
            {
                Children =
                {
                    menu,
                    new TextBlock { Text = "Not focusable" },
                },
            }
        );
        second.Focus();

        Press(window, Key.Tab, PhysicalKey.Tab);

        selected.IsFocused.ShouldBeTrue();

        Press(window, Key.Home, PhysicalKey.Home);
        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);

        selected.IsFocused.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ControlsInsideItems_ShouldNeitherCatchTabNorStopTheArrowKeys()
    {
        var before = new Button();
        var after = new Button();
        var inner = new Button { Content = "Edit" };
        var first = new NavigationMenuItem { Content = "Home" };
        var last = new NavigationMenuItem { Content = inner };
        var menu = new NavigationMenu { Items = { first, last }, SelectedIndex = 0 };
        Window window = Show(new StackPanel { Children = { before, menu, after } });
        after.Focus();

        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);

        first.IsFocused.ShouldBeTrue("Shift+Tab enters at the selected item, not at a control inside the last item");

        inner.Focus();
        Press(window, Key.Up, PhysicalKey.ArrowUp);

        first.IsFocused.ShouldBeTrue("the arrow keys also move the focus from a control inside an item");
    }

    [AvaloniaFact]
    public void Overflow_ShouldScrollFooterWithTheOtherItems()
    {
        var footer = new NavigationMenuItem { IsFooter = true };
        var menu = new NavigationMenu
        {
            Height = 60,
            Items = { footer, new NavigationMenuItem(), new NavigationMenuItem() },
        };
        Window window = Show(menu);
        var viewer = menu.GetVisualDescendants().OfType<ScrollViewer>().Single();
        Center(menu, footer).Y.ShouldBeGreaterThan(menu.Bounds.Height);
        menu.ContainerFromIndex(1).ShouldNotBeNull().Focus();

        Press(window, Key.End, PhysicalKey.End);
        window.UpdateLayout();

        footer.IsFocused.ShouldBeTrue();
        viewer.Offset.Y.ShouldBeGreaterThan(0);
        Center(menu, footer).Y.ShouldBeLessThan(menu.Bounds.Height);
    }

    [AvaloniaFact]
    public void HotKey_ShouldSelectAndInvokeTheItem_WhenFocusIsOutsideTheMenu()
    {
        var other = new Button();
        var item = new NavigationMenuItem { IsFooter = true, HotKey = KeyGesture.Parse("Ctrl+K") };
        var menu = new NavigationMenu { Items = { new NavigationMenuItem(), item }, SelectedIndex = 0 };
        Window window = Show(new StackPanel { Children = { menu, other } });
        other.Focus().ShouldBeTrue();
        var invoked = new List<object?>();
        menu.ItemInvoked += (_, e) => invoked.Add(e.Item);

        Press(window, Key.K, PhysicalKey.K, RawInputModifiers.Control);

        menu.SelectedItem.ShouldBeSameAs(item);
        invoked.ShouldBe([item]);

        Press(window, Key.K, PhysicalKey.K, RawInputModifiers.Control);

        invoked.ShouldBe([item, item]);
    }

    [AvaloniaFact]
    public void HotKey_ShouldLeaveSelectAllToTheFocusedTextBox()
    {
        var text = new TextBox { Text = "Home" };
        var item = new NavigationMenuItem { HotKey = KeyGesture.Parse("Ctrl+A") };
        var menu = new NavigationMenu { Items = { item } };
        Window window = Show(new StackPanel { Children = { menu, text } });
        text.Focus().ShouldBeTrue();

        Press(window, Key.A, PhysicalKey.A, RawInputModifiers.Control);

        text.SelectedText.ShouldBe("Home");
        menu.SelectedItem.ShouldBeNull();
    }

    [AvaloniaFact]
    public void HotKey_ShouldOnlyWorkInTheCurrentWindow()
    {
        var item = new NavigationMenuItem { HotKey = KeyGesture.Parse("Ctrl+K") };
        var menu = new NavigationMenu { Items = { item } };
        var panel = new StackPanel { Children = { menu } };
        Window first = Show(panel);
        panel.Children.Remove(menu);
        Window second = Show(menu);

        Press(first, Key.K, PhysicalKey.K, RawInputModifiers.Control);
        menu.SelectedItem.ShouldBeNull();
        Press(second, Key.K, PhysicalKey.K, RawInputModifiers.Control);
        menu.SelectedItem.ShouldBeSameAs(item);
    }

    [AvaloniaFact]
    public void HotKey_ShouldFollowTheCurrentGestureAndEnabledState()
    {
        string[] pages = ["Home", "Settings"];
        var menu = new NavigationMenu { ItemsSource = pages, SelectedIndex = 0 };
        Window window = Show(menu);
        menu.ContainerFromIndex(0).ShouldNotBeNull().Focus();
        var item = menu.ContainerFromIndex(1).ShouldBeOfType<NavigationMenuItem>();
        var invoked = new List<object?>();
        menu.ItemInvoked += (_, e) => invoked.Add(e.Item);

        item.HotKey = new KeyGesture(Key.K, KeyModifiers.Control);
        item.IsEnabled = false;
        Press(window, Key.K, PhysicalKey.K, RawInputModifiers.Control);
        item.IsEnabled = true;
        item.IsVisible = false;
        Press(window, Key.K, PhysicalKey.K, RawInputModifiers.Control);
        item.IsVisible = true;
        item.HotKey = new KeyGesture(Key.L, KeyModifiers.Control);
        Press(window, Key.K, PhysicalKey.K, RawInputModifiers.Control);
        menu.SelectedIndex.ShouldBe(0);
        invoked.ShouldBeEmpty();

        Press(window, Key.L, PhysicalKey.L, RawInputModifiers.Control);
        menu.SelectedIndex.ShouldBe(1);
        invoked.ShouldBe([pages[1]]);

        item.HotKey = null;
        Press(window, Key.L, PhysicalKey.L, RawInputModifiers.Control);
        invoked.ShouldBe([pages[1]]);
    }

    [AvaloniaFact]
    public void Click_ShouldSelectBeforeInvoking_AndInvokeAgainWithoutChangingSelection()
    {
        var item = new NavigationMenuItem { Content = "Home" };
        var menu = new NavigationMenu { Items = { item } };
        Window window = Show(menu);
        var events = new List<string>();
        menu.SelectionChanged += (_, _) => events.Add("selected");
        menu.ItemInvoked += (_, e) =>
        {
            e.Item.ShouldBeSameAs(item);
            menu.SelectedItem.ShouldBeSameAs(item);
            events.Add("invoked");
        };
        Point point = Center(window, item);
        window.MouseDown(point, MouseButton.Left);
        events.ShouldBeEmpty();
        window.MouseUp(point, MouseButton.Left);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        events.ShouldBe(["selected", "invoked", "invoked"]);
    }

    [AvaloniaFact]
    public void OtherClicks_ShouldNeitherInvokeNorChangeTheSelection()
    {
        var item = new NavigationMenuItem();
        var menu = new NavigationMenu { Items = { new NavigationMenuItem(), item }, SelectedIndex = 0 };
        Window window = Show(menu);
        int invoked = 0;
        menu.ItemInvoked += (_, _) => invoked++;
        Point point = Center(window, item);
        (string Name, Action Click)[] clicks =
        [
            ("released outside", () => Click(window, point, MouseButton.Left, releaseAt: new Point(20, 180))),
            ("right button", () => Click(window, point, MouseButton.Right)),
            ("middle button", () => Click(window, point, MouseButton.Middle)),
            ("Shift+click", () => Click(window, point, MouseButton.Left, RawInputModifiers.Shift)),
            ("Ctrl+click", () => Click(window, point, MouseButton.Left, RawInputModifiers.Control)),
            ("Cmd+click", () => Click(window, point, MouseButton.Left, RawInputModifiers.Meta)),
            (
                "disabled item",
                () =>
                {
                    item.IsEnabled = false;
                    Click(window, point, MouseButton.Left);
                }
            ),
        ];

        foreach ((string name, Action click) in clicks)
        {
            click();

            menu.SelectedIndex.ShouldBe(0, name);
            invoked.ShouldBe(0, name);
        }
    }

    [AvaloniaFact]
    public void Touch_ShouldInvokeOnTap_ButNotWhenPanningTheList()
    {
        NavigationMenuItem[] items = Enumerable
            .Range(0, 20)
            .Select(i => new NavigationMenuItem { Content = $"Page {i}" })
            .ToArray();
        var menu = new NavigationMenu { Height = 200 };
        foreach (NavigationMenuItem item in items)
            menu.Items.Add(item);
        Window window = Show(menu);
        ScrollViewer viewer = menu.GetVisualDescendants().OfType<ScrollViewer>().Single();
        var invoked = new List<object?>();
        menu.ItemInvoked += (_, e) => invoked.Add(e.Item);

        Point point = Center(window, items[2]);
        var tap = window.TouchBegin(point);
        window.TouchEnd(tap, point);

        invoked.ShouldBe([items[2]]);
        menu.SelectedItem.ShouldBeSameAs(items[2]);

        Point start = Center(window, items[3]);
        var pan = window.TouchBegin(start);
        for (int distance = 5; distance <= 60; distance += 5)
            window.TouchMove(pan, start - new Point(0, distance));
        window.TouchEnd(pan, start - new Point(0, 60));
        window.UpdateLayout();

        viewer.Offset.Y.ShouldBeGreaterThan(0);
        invoked.ShouldBe([items[2]]);
        menu.SelectedItem.ShouldBeSameAs(items[2]);
    }

    [AvaloniaFact]
    public void Navigation_ShouldFollowLayoutWithoutSelectingUntilEnterOrSpace()
    {
        var first = new NavigationMenuItem();
        var footer = new NavigationMenuItem { IsFooter = true };
        var last = new NavigationMenuItem { IsFooter = true };
        var second = new NavigationMenuItem();
        var menu = new NavigationMenu
        {
            Items =
            {
                first,
                footer,
                new NavigationMenuItem { IsEnabled = false },
                last,
                new NavigationMenuItem { IsVisible = false },
                second,
            },
            SelectedIndex = 0,
        };
        Window window = Show(menu);
        var invoked = new List<object?>();
        menu.ItemInvoked += (_, e) => invoked.Add(e.Item);
        second.Bounds.Bottom.ShouldBeLessThan(footer.Bounds.Top);
        footer.Bounds.Bottom.ShouldBeLessThan(last.Bounds.Top);
        last.Bounds.Bottom.ShouldBeGreaterThan(menu.Bounds.Height - 5);
        first.Focus();
        Press(window, Key.Down, PhysicalKey.ArrowDown);
        second.IsFocused.ShouldBeTrue();
        Press(window, Key.Down, PhysicalKey.ArrowDown);
        footer.IsFocused.ShouldBeTrue();
        Press(window, Key.Home, PhysicalKey.Home);
        first.IsFocused.ShouldBeTrue();
        Press(window, Key.End, PhysicalKey.End);
        Press(window, Key.Down, PhysicalKey.ArrowDown);
        last.IsFocused.ShouldBeTrue();
        menu.SelectedItem.ShouldBeSameAs(first);
        invoked.ShouldBeEmpty();
        Press(window, Key.Enter, PhysicalKey.Enter);
        Press(window, Key.Up, PhysicalKey.ArrowUp);
        Press(window, Key.Space, PhysicalKey.Space);
        invoked.ShouldBe([last, footer]);
        menu.SelectedItem.ShouldBeSameAs(footer);
    }

    [AvaloniaFact]
    public void DataItems_ShouldInvokeOnlyOnUserInput()
    {
        string[] pages = ["Home", "Settings"];
        var menu = new NavigationMenu { ItemsSource = pages };
        Window window = Show(menu);
        var invoked = new List<object?>();
        menu.ItemInvoked += (_, e) => invoked.Add(e.Item);
        int changes = 0;
        menu.SelectionChanged += (_, _) => changes++;
        menu.SelectedIndex = 0;
        menu.SelectedItem = pages[1];
        menu.SelectedValue = pages[0];
        changes.ShouldBe(3);
        invoked.ShouldBeEmpty();
        var item = menu.ContainerFromIndex(1).ShouldBeOfType<NavigationMenuItem>();
        Point point = Center(window, item);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        invoked.Single().ShouldBeSameAs(pages[1]);
    }

    [AvaloniaFact]
    public void SelectionBoundToTheApp_ShouldStayBound_WhenTheAppRefusesToNavigate()
    {
        var home = new NavigationMenuItem { Tag = "home" };
        var settings = new NavigationMenuItem { Tag = "settings" };
        var app = new Border { Tag = "home" };
        var menu = new NavigationMenu
        {
            SelectedValueBinding = CompiledBinding.Create<NavigationMenuItem, object?>(item => item.Tag),
            Items = { home, settings },
        };
        menu.Bind(
            SelectingItemsControl.SelectedValueProperty,
            CompiledBinding.Create<Border, object?>(source => source.Tag, app, mode: BindingMode.OneWay)
        );
        Window window = Show(menu);
        menu.SelectedItem.ShouldBeSameAs(home);

        menu.ItemInvoked += (_, _) => menu.SelectedValue = app.Tag;
        Click(window, Center(window, settings), MouseButton.Left);
        menu.SelectedItem.ShouldBeSameAs(home);

        app.Tag = "settings";
        menu.SelectedItem.ShouldBeSameAs(settings);
    }

    [AvaloniaFact]
    public void Compact_ShouldShrinkToTheIconRailWithoutMovingTheIcons()
    {
        var icon = new Border { Width = 24, Height = 24 };
        var item = new NavigationMenuItem { Content = "Home", Icon = icon };
        var menu = new NavigationMenu { Items = { item } };
        Window window = Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { menu } });
        ContentPresenter label = item.GetVisualDescendants()
            .OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_ContentPresenter");
        menu.Bounds.Width.ShouldBeGreaterThan(48);
        Center(menu, icon).X.ShouldBe(24);

        menu.IsCompact = true;
        window.UpdateLayout();

        menu.Bounds.Width.ShouldBe(48);
        label.Opacity.ShouldBe(0);
        Center(menu, icon).X.ShouldBe(24);

        menu.IsCompact = false;
        window.UpdateLayout();

        menu.Bounds.Width.ShouldBeGreaterThan(48);
        label.Opacity.ShouldBe(1);
    }

    [AvaloniaFact]
    public void CompactMenu_ShouldShowTheCurrentLabelTextAsTooltip()
    {
        var text = new NavigationMenuItem { Content = "Home" };
        var label = new TextBlock();
        var laterText = new NavigationMenuItem { Content = label };
        var noText = new NavigationMenuItem { Content = new Border() };
        var disabled = new NavigationMenuItem { Content = "Database", IsEnabled = false };
        var disabledWithTip = new NavigationMenuItem
        {
            Content = "Reports",
            IsEnabled = false,
            [ToolTip.TipProperty] = "Not available offline",
        };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { text, laterText, noText, disabled, disabledWithTip },
        };
        Window window = Show(menu);
        label.Text = "Settings";

        OpenToolTip(window, text).ShouldBe("Home");
        ToolTip.GetTip(text).ShouldBeNull("the tip of the item stays to the app");
        OpenToolTip(window, laterText).ShouldBe("Settings");
        OpenToolTip(window, noText).ShouldBeNull("content without text has no tooltip");
        OpenToolTip(window, disabled).ShouldBe("Database", "a disabled item is still labeled");
        OpenToolTip(window, disabledWithTip).ShouldBeNull("a tip of the app shows like on any disabled control");

        menu.IsCompact = false;
        window.UpdateLayout();

        OpenToolTip(window, text).ShouldBeNull("the expanded menu shows the label itself");
    }

    [AvaloniaFact]
    public void CompactMenu_ShouldPlaceTheLabelLikeTheTipsOfTheItem()
    {
        int placed = 0;
        var item = new NavigationMenuItem
        {
            Content = "Home",
            [ToolTip.PlacementProperty] = PlacementMode.Custom,
            [ToolTip.CustomPopupPlacementCallbackProperty] = new CustomPopupPlacementCallback(_ => placed++),
        };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { item },
        };
        Window window = Show(menu);

        OpenToolTip(window, item).ShouldBe("Home");
        placed.ShouldBe(1);
    }

    [AvaloniaFact]
    public void ToolTipOfTheApp_ShouldWinOverTheLabel_AndGiveWayWhenRemoved()
    {
        var local = new NavigationMenuItem { Content = "Settings", [ToolTip.TipProperty] = "Open the settings" };
        var later = new NavigationMenuItem { Content = "Dialogs" };
        var menu = new NavigationMenu { Width = 48, Items = { local, later } };
        // A style without a trigger gives a tip the lowest priority an app can give it
        var styled = new NavigationMenuItem { Content = "Reports" };
        var styledMenu = new NavigationMenu
        {
            Width = 48,
            Items = { styled },
            Styles =
            {
                new Style(x => x.OfType<NavigationMenuItem>())
                {
                    Setters = { new Setter(ToolTip.TipProperty, "Not available offline") },
                },
            },
        };
        Window window = Show(new StackPanel { Children = { menu, styledMenu } });

        foreach (bool isCompact in (bool[])[false, true])
        {
            menu.IsCompact = isCompact;
            styledMenu.IsCompact = isCompact;
            window.UpdateLayout();

            OpenToolTip(window, local).ShouldBe("Open the settings", $"local tip, compact: {isCompact}");
            OpenToolTip(window, styled).ShouldBe("Not available offline", $"styled tip, compact: {isCompact}");
        }

        OpenToolTip(window, later).ShouldBe("Dialogs");
        ToolTip.SetTip(later, "Not available offline");
        OpenToolTip(window, later).ShouldBe("Not available offline");
        later.ClearValue(ToolTip.TipProperty);
        OpenToolTip(window, later).ShouldBe("Dialogs", "the label comes back once the tip of the app is removed");
    }

    [AvaloniaFact]
    public void ControlTipOfTheApp_ShouldShowAgainAfterTheLabel()
    {
        var offline = new TextBlock { Text = "Not available offline" };
        var item = new NavigationMenuItem { Content = "Reports", [ToolTip.TipProperty] = offline };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { item },
        };
        Window window = Show(menu);

        OpenToolTip(window, item).ShouldBe("Not available offline");
        item.ClearValue(ToolTip.TipProperty);
        OpenToolTip(window, item).ShouldBe("Reports");
        ToolTip.SetTip(item, offline);

        OpenToolTip(window, item).ShouldBe("Not available offline");
    }

    [AvaloniaFact]
    public void OpenToolTip_ShouldSwitchBetweenTheLabelAndTheTipOfTheApp()
    {
        var offline = new TextBlock { Text = "Not available offline" };
        var item = new NavigationMenuItem
        {
            Content = "Reports",
            [ToolTip.TipProperty] = offline,
            [ToolTip.ShowDelayProperty] = 0,
        };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { item },
        };
        Window window = Show(menu);
        Hover(window, item);
        ShownToolTip(item).ShouldBe("Not available offline");

        item.ClearValue(ToolTip.TipProperty);
        ShownToolTip(item).ShouldBeNull("a removed tip closes like on any control");
        Hover(window, item);
        ShownToolTip(item).ShouldBe("Reports");

        ToolTip.SetTip(item, offline);
        ShownToolTip(item).ShouldBeNull("the label gives way to the tip of the app");
        Hover(window, item);
        ShownToolTip(item).ShouldBe("Not available offline");
    }

    [AvaloniaFact]
    public void ToolTipOfTheApp_ShouldStayAsSet_WhenTheMenuExpandsOrCollapses()
    {
        var local = new NavigationMenuItem { Content = "Settings", [ToolTip.TipProperty] = "Not available offline" };
        var styled = new NavigationMenuItem { Content = "Reports", Classes = { "offline" } };
        var current = new NavigationMenuItem { Content = "Dialogs" };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { local, styled, current },
            Styles =
            {
                new Style(x => x.OfType<NavigationMenuItem>().Class("offline"))
                {
                    Setters = { new Setter(ToolTip.TipProperty, "Not available offline") },
                },
            },
        };
        Window window = Show(menu);
        local.ClearValue(ToolTip.TipProperty);
        styled.Classes.Remove("offline");
        current.SetCurrentValue(ToolTip.TipProperty, "Not available offline");

        foreach (bool isCompact in (bool[])[false, true])
        {
            menu.IsCompact = isCompact;
            window.UpdateLayout();

            OpenToolTip(window, local)
                .ShouldBe(isCompact ? "Settings" : null, $"removed local tip, compact: {isCompact}");
            OpenToolTip(window, styled)
                .ShouldBe(isCompact ? "Reports" : null, $"removed styled tip, compact: {isCompact}");
            OpenToolTip(window, current).ShouldBe("Not available offline", $"current tip, compact: {isCompact}");
        }
    }

    [AvaloniaFact]
    public void ToolTipInstanceOfTheApp_ShouldKeepItsContent_WhenTheContentWasTheTipInBetween()
    {
        var offline = new TextBlock { Text = "Not available offline" };
        var toolTip = new ToolTip { Content = offline };
        var item = new NavigationMenuItem { Content = "Reports", [ToolTip.TipProperty] = toolTip };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { item },
        };
        Window window = Show(menu);

        OpenToolTip(window, item).ShouldBe("Not available offline");
        item.ClearValue(ToolTip.TipProperty);
        OpenToolTip(window, item).ShouldBe("Reports");
        ToolTip.SetTip(item, offline);
        OpenToolTip(window, item).ShouldBe("Not available offline");
        ToolTip.SetTip(item, toolTip);

        OpenToolTip(window, item).ShouldBe("Not available offline");
    }

    [AvaloniaFact]
    public void EmptyTipOfTheApp_ShouldLeaveTheLabel_AndExpandedItemsTheTipOfTheMenu()
    {
        var item = new NavigationMenuItem { Content = "Reports", [ToolTip.TipProperty] = null };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { item },
            [ToolTip.TipProperty] = "Pages",
            [ToolTip.ShowDelayProperty] = 0,
        };
        Window window = Show(menu);

        OpenToolTip(window, item).ShouldBe("Reports", "a tip of null, e.g. from a binding, leaves the label");

        menu.IsCompact = false;
        window.UpdateLayout();
        Hover(window, item);

        ToolTip.GetIsOpen(menu).ShouldBeTrue("an expanded item has no tip of its own");
    }

    // E.g. a shortcut opens the pane while the pointer rests on an item
    [AvaloniaFact]
    public void ExpandingTheMenu_ShouldCloseTheOpenLabelTip()
    {
        var item = new NavigationMenuItem { Content = "Home" };
        var menu = new NavigationMenu
        {
            Width = 48,
            IsCompact = true,
            Items = { item },
        };
        Window window = Show(menu);
        ToolTip.SetShowDelay(item, 0);
        Hover(window, item);
        ShownToolTip(item).ShouldBe("Home");

        menu.IsCompact = false;

        ShownToolTip(item).ShouldBeNull();
    }

    [AvaloniaFact]
    public void Automation_ShouldNameItemsAfterTheirLabel()
    {
        var explicitName = new NavigationMenuItem { Content = "Home", [AutomationProperties.NameProperty] = "Start" };
        var text = new NavigationMenuItem { Content = "Home" };
        var textBlock = new NavigationMenuItem { Content = new TextBlock { Text = "Settings" } };
        var panel = new NavigationMenuItem
        {
            Content = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "Inbox" },
                    new TextBlock { Text = "3" },
                },
            },
        };
        var inlines = new NavigationMenuItem
        {
            Content = new TextBlock { Inlines = new InlineCollection { new Run("Drafts") } },
        };
        var menu = new NavigationMenu { Items = { explicitName, text, textBlock, panel, inlines } };
        // A pane that starts closed: the labels of a compact menu are not shown, but still name the items
        var dataMenu = new NavigationMenu
        {
            IsCompact = true,
            ItemsSource = new[] { new Page("Dialogs") },
            ItemTemplate = new FuncDataTemplate<Page>(
                (page, _) => new StackPanel { Children = { new TextBlock { Text = page.Title } } }
            ),
        };
        var keyMenu = new NavigationMenu
        {
            ItemsSource = new[] { "settings_title" },
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Text = "Settings" }),
        };
        Show(new StackPanel { Children = { menu, dataMenu, keyMenu } });
        var templated = dataMenu.ContainerFromIndex(0).ShouldBeOfType<NavigationMenuItem>();
        var templatedKey = keyMenu.ContainerFromIndex(0).ShouldBeOfType<NavigationMenuItem>();

        NameOf(explicitName).ShouldBe("Start");
        NameOf(text).ShouldBe("Home");
        NameOf(textBlock).ShouldBe("Settings");
        NameOf(panel).ShouldBe("Inbox");
        NameOf(inlines).ShouldBe("Drafts");
        NameOf(templated).ShouldBe("Dialogs");
        NameOf(templatedKey).ShouldBe("Settings", "a templated string is named after what the template shows");
    }

    [AvaloniaFact]
    public void Automation_ShouldReportTheHotKeyUnlessTheAppNamesAnAccelerator()
    {
        var item = new NavigationMenuItem { HotKey = KeyGesture.Parse("Ctrl+K") };
        Show(new NavigationMenu { Items = { item } });
        AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(item);

        peer.GetAcceleratorKey().ShouldBe(item.HotKey.ToString());
        AutomationProperties.SetAcceleratorKey(item, "Custom");
        peer.GetAcceleratorKey().ShouldBe("Custom");
    }

    [AvaloniaFact]
    public void Automation_ShouldExposeSelectionAndInvokeThroughBothPatterns()
    {
        var item = new NavigationMenuItem { Content = "Home", [AutomationProperties.NameProperty] = "Start" };
        var menu = new NavigationMenu { Items = { item } };
        Show(menu);
        int invoked = 0;
        menu.ItemInvoked += (_, _) => invoked++;
        AutomationPeer list = ControlAutomationPeer.CreatePeerForElement(menu);
        list.GetAutomationControlType().ShouldBe(AutomationControlType.List);
        AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(item);
        peer.GetName().ShouldBe("Start");
        peer.GetAutomationControlType().ShouldBe(AutomationControlType.ListItem);
        var selection = peer.GetProvider<ISelectionItemProvider>().ShouldNotBeNull();
        selection.Select();
        list.GetProvider<ISelectionProvider>().ShouldNotBeNull().GetSelection().Single().ShouldBeSameAs(peer);
        peer.GetProvider<IInvokeProvider>().ShouldNotBeNull().Invoke();
        selection.RemoveFromSelection();
        menu.SelectedItem.ShouldBeSameAs(item);
        invoked.ShouldBe(2);

        item.IsEnabled = false;
        Should.Throw<ElementNotEnabledException>(() => selection.Select());
        invoked.ShouldBe(2);
    }

    private static Point Center(Visual relativeTo, Visual item) =>
        item.TranslatePoint(new Rect(item.Bounds.Size).Center, relativeTo).ShouldNotBeNull();

    private static void Press(
        Window window,
        Key key,
        PhysicalKey physical,
        RawInputModifiers modifiers = RawInputModifiers.None
    )
    {
        window.KeyPress(key, modifiers, physical, null);
        window.KeyRelease(key, modifiers, physical, null);
    }

    private static void Click(
        Window window,
        Point point,
        MouseButton button,
        RawInputModifiers modifiers = RawInputModifiers.None,
        Point? releaseAt = null
    )
    {
        window.MouseDown(point, button, modifiers);
        window.MouseUp(releaseAt ?? point, button, modifiers);
    }

    private static void Hover(Window window, Control control)
    {
        window.MouseMove(Center(window, control));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary> Hovers the item and returns the text of the tooltip that opens, or null when none opens </summary>
    private static object? OpenToolTip(Window window, NavigationMenuItem item)
    {
        ToolTip.SetShowDelay(item, 0);
        Hover(window, item);
        object? tip = ShownToolTip(item);
        Leave(window);
        return tip;
    }

    /// <summary> The text of the tooltip the item shows, its own or its label, or null when it shows none </summary>
    private static object? ShownToolTip(NavigationMenuItem item)
    {
        Control? owner = item.GetSelfAndVisualDescendants().OfType<Control>().FirstOrDefault(ToolTip.GetIsOpen);
        if (owner is null)
            return null;
        object? tip = ToolTip.GetTip(owner);
        if (tip is ToolTip toolTip)
            tip = toolTip.IsAttachedToVisualTree() ? toolTip.Content ?? "(empty tooltip)" : null;
        return tip is TextBlock text ? text.Text : tip;
    }

    private static void Leave(Window window)
    {
        window.MouseMove(new Point(window.Bounds.Width - 1, window.Bounds.Height - 1));
        Dispatcher.UIThread.RunJobs();
    }

    private static string? NameOf(Control item) => ControlAutomationPeer.CreatePeerForElement(item).GetName();

    private sealed record Page(string Title);

    private static Window Show(Control control)
    {
        var window = new Window
        {
            Content = control,
            Width = 240,
            Height = 300,
        };
        window.Show();
        window.UpdateLayout();
        return window;
    }
}
