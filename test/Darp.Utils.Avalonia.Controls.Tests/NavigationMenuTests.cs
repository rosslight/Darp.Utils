namespace Darp.Utils.Avalonia.Controls.Tests;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class NavigationMenuTests
{
    [AvaloniaFact]
    public void Tab_ShouldEnterAtFirstVisualItemOrSelectionAndLeaveInOneStep()
    {
        var before = new Button();
        var after = new Button();
        var footer = new NavigationMenuItem { IsFooter = true };
        var first = new NavigationMenuItem();
        var menu = new NavigationMenu { Items = { footer, first } };
        Window window = Show(new StackPanel { Children = { before, menu, after } });
        before.Focus();
        Press(window, Key.Tab, PhysicalKey.Tab);
        first.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab, PhysicalKey.Tab);
        after.IsFocused.ShouldBeTrue();
        menu.SelectedIndex = 0;
        before.Focus();
        Press(window, Key.Tab, PhysicalKey.Tab);
        footer.IsFocused.ShouldBeTrue();
        menu.SelectedIndex = -1;
        before.Focus();
        Press(window, Key.Tab, PhysicalKey.Tab);
        first.IsFocused.ShouldBeTrue();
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
        footer.IsFocused.ShouldBeTrue();
        viewer.ScrollToEnd();
        window.UpdateLayout();
        Center(menu, footer).Y.ShouldBeLessThan(menu.Bounds.Height);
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
    public void CanceledModifiedAndSecondaryClicks_ShouldLeaveSelectionAlone()
    {
        var item = new NavigationMenuItem();
        var menu = new NavigationMenu { Items = { new NavigationMenuItem(), item }, SelectedIndex = 0 };
        Window window = Show(menu);
        int invoked = 0;
        menu.ItemInvoked += (_, _) => invoked++;
        Point point = Center(window, item);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(new Point(20, 180), MouseButton.Left);
        window.MouseDown(point, MouseButton.Right);
        window.MouseUp(point, MouseButton.Right);
        window.MouseDown(point, MouseButton.Middle);
        window.MouseUp(point, MouseButton.Middle);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.Shift);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.Shift);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.Control);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.Control);
        item.IsEnabled = false;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        menu.SelectedIndex.ShouldBe(0);
        invoked.ShouldBe(0);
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
    public void Compact_ShouldHideLabelsAndUseTextTipsWithoutMovingIcons()
    {
        var icon = new Border { Width = 24, Height = 24 };
        var item = new NavigationMenuItem { Content = "Home", Icon = icon };
        var other = new NavigationMenuItem { Content = new TextBlock { Text = "Settings" } };
        var menu = new NavigationMenu { Width = 48, Items = { item, other } };
        Window window = Show(menu);
        var label = item.GetVisualDescendants()
            .OfType<ContentPresenter>()
            .Single(p => p.Name == "PART_ContentPresenter");
        label.IsVisible.ShouldBeTrue();
        ToolTip.GetTip(item).ShouldBeNull();
        Center(menu, icon).X.ShouldBe(24);
        menu.IsCompact = true;
        window.UpdateLayout();
        label.IsVisible.ShouldBeFalse();
        Center(menu, icon).X.ShouldBe(24);
        ToolTip.GetTip(item).ShouldBe("Home");
        ToolTip.GetTip(other).ShouldBe("Settings");
        menu.IsCompact = false;
        window.UpdateLayout();
        label.IsVisible.ShouldBeTrue();
        ToolTip.GetTip(other).ShouldBeNull();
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
    }

    private static Point Center(Visual relativeTo, Visual item) =>
        item.TranslatePoint(new Rect(item.Bounds.Size).Center, relativeTo).ShouldNotBeNull();

    private static void Press(Window window, Key key, PhysicalKey physical)
    {
        window.KeyPress(key, RawInputModifiers.None, physical, null);
        window.KeyRelease(key, RawInputModifiers.None, physical, null);
    }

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
