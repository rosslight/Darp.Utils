namespace Darp.Utils.Avalonia.Controls.Tests;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using Shouldly;

public sealed class NavigationSplitViewTests
{
    private const double Expanded = 1100;
    private const double Compact = 800;
    private const double Minimal = 500;

    [AvaloniaFact]
    public void Pane_ShouldFollowTheWidth_AlsoWhenItComesBackToAMode()
    {
        var shell = new Shell(Expanded);
        foreach (double width in (double[])[Expanded, Compact, Minimal, Expanded, Minimal, Compact, Expanded])
        {
            shell.Resize(width);
            (SplitViewDisplayMode mode, bool isOpen, double pageLeft) = width switch
            {
                Expanded => (SplitViewDisplayMode.CompactInline, true, 220),
                Compact => (SplitViewDisplayMode.CompactOverlay, false, 48),
                _ => (SplitViewDisplayMode.Overlay, false, 0),
            };
            shell.View.DisplayMode.ShouldBe(mode);
            shell.View.IsPaneOpen.ShouldBe(isOpen);
            shell.PageLeft.ShouldBe(pageLeft);
            shell.Menu.IsEffectivelyVisible.ShouldBe(width != Minimal);
            if (width != Minimal)
                shell.Menu.Bounds.Width.ShouldBe(pageLeft);
            shell.Menu.IsCompact.ShouldBe(!isOpen);
        }
    }

    [AvaloniaFact]
    public void Thresholds_ShouldSetWhenThePaneOpensAndHides()
    {
        var shell = new Shell(Minimal);
        shell.View.CompactModeThresholdWidth = 0;
        shell.View.DisplayMode.ShouldBe(SplitViewDisplayMode.CompactOverlay, "with 0 the icons never hide");
        shell.View.ExpandedModeThresholdWidth = Minimal;
        shell.View.DisplayMode.ShouldBe(SplitViewDisplayMode.CompactInline);
        shell.View.IsPaneOpen.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void Pane_ShouldStayClosedBesideThePage_WhenTheUserClosedItThere()
    {
        var shell = new Shell(Expanded);
        shell.Click(shell.Toggle);
        shell.View.IsPaneOpen.ShouldBeFalse();
        shell.PageLeft.ShouldBe(48);

        shell.Resize(Minimal);
        shell.Click(shell.Toggle);
        shell.View.IsPaneOpen.ShouldBeTrue();
        shell.Resize(Expanded);
        shell.View.IsPaneOpen.ShouldBeFalse("opening it over the page says nothing about the wide window");

        shell.Click(shell.Toggle);
        shell.Resize(Compact);
        shell.Resize(Expanded);
        shell.View.IsPaneOpen.ShouldBeTrue();
    }

    [AvaloniaTheory]
    [InlineData(Compact)]
    [InlineData(Minimal)]
    public void PaneOverThePage_ShouldCloseOnceTheUserNavigates(double width)
    {
        var shell = new Shell(width);
        shell.Open();
        shell.Click(shell.Settings);
        shell.View.IsPaneOpen.ShouldBeFalse();
        shell.Menu.SelectedItem.ShouldBeSameAs(shell.Settings);

        shell.Open();
        shell.Click(shell.Settings);
        shell.View.IsPaneOpen.ShouldBeFalse("picking the current page again also closes it");

        shell.Open();
        shell.Menu.SelectedItem = shell.Home;
        shell.View.IsPaneOpen.ShouldBeFalse("the app navigated, e.g. with its back button");
    }

    [AvaloniaFact]
    public void HotKey_ShouldWorkWhenTheMenuWasAddedWhileThePaneWasHidden()
    {
        var shell = new Shell(Minimal);
        var item = new NavigationMenuItem { HotKey = new KeyGesture(Key.F2) };
        var menu = new NavigationMenu { Items = { item } };
        shell.View.Pane = menu;
        shell.Resize(Minimal);
        shell.PageButton.Focus().ShouldBeTrue();

        shell.Press(Key.F2, PhysicalKey.F2);

        menu.SelectedItem.ShouldBeSameAs(item);
        shell.View.IsPaneOpen.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void HotKey_ShouldWorkWithThePaneHidden_AndCloseItWhenOpenOverThePage()
    {
        var shell = new Shell(Minimal);
        shell.Settings.HotKey = new KeyGesture(Key.F2);
        shell.PageButton.Focus().ShouldBeTrue();

        shell.Press(Key.F2, PhysicalKey.F2);

        shell.Menu.SelectedItem.ShouldBeSameAs(shell.Settings);
        shell.PageButton.IsFocused.ShouldBeTrue();
        shell.View.IsPaneOpen.ShouldBeFalse();

        shell.Open();
        shell.Press(Key.F2, PhysicalKey.F2);

        shell.View.IsPaneOpen.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void PaneBesideThePage_ShouldStayOpen_WhenTheUserNavigatesOrPressesEscape()
    {
        var shell = new Shell(Expanded);
        shell.Click(shell.Settings);
        shell.Press(Key.Escape, PhysicalKey.Escape);
        shell.View.IsPaneOpen.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void PaneOverThePage_ShouldClose_WithoutInvokingWhatIsBelowTheClick()
    {
        var shell = new Shell(Compact);
        shell.Open();
        shell.Click(shell.PageButton);
        shell.View.IsPaneOpen.ShouldBeFalse();
        shell.PageClicks.ShouldBe(0);
        shell.Click(shell.PageButton);
        shell.PageClicks.ShouldBe(1);

        shell.Open();
        shell.Click(shell.Toggle);
        shell.View.IsPaneOpen.ShouldBeFalse("the button that opened the pane closes it instead of opening it again");
    }

    [AvaloniaFact]
    public void PaneOverThePage_ShouldStillCloseOnAClick_AfterTheControlWasRemovedAndAddedAgain()
    {
        var shell = new Shell(Compact);
        shell.Open();
        shell.Reattach();
        shell.View.IsPaneOpen.ShouldBeFalse();
        shell.Open();
        shell.Click(shell.PageButton);
        shell.View.IsPaneOpen.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void Escape_ShouldCloseThePaneOverThePage_AlsoWithTheFocusOutside()
    {
        var shell = new Shell(Minimal);
        shell.Open();
        shell.Toggle.IsFocused.ShouldBeTrue();
        shell.Press(Key.Escape, PhysicalKey.Escape);
        shell.View.IsPaneOpen.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void Focus_ShouldReturnToTheButton_WhenThePaneHides()
    {
        var shell = new Shell(Minimal);
        shell.Toggle.Focus();
        shell.Press(Key.Tab, PhysicalKey.Tab);
        shell.PageButton.IsFocused.ShouldBeTrue("Tab skips the hidden pane");

        shell.Open();
        shell.Press(Key.Tab, PhysicalKey.Tab);
        shell.Home.IsFocused.ShouldBeTrue();
        shell.Press(Key.Escape, PhysicalKey.Escape);
        shell.Toggle.IsFocused.ShouldBeTrue();

        shell.Open();
        shell.Click(shell.Settings);
        shell.Toggle.IsFocused.ShouldBeTrue();

        shell.Resize(Compact);
        shell.Open();
        shell.Click(shell.Home);
        shell.Home.IsFocused.ShouldBeTrue("its icon is still there");
    }

    [AvaloniaFact]
    public void MenuInThePage_ShouldNotFollowThePane()
    {
        var shell = new Shell(Compact);
        var section = new NavigationMenuItem { Content = "General" };
        var sections = new NavigationMenu { Items = { section } };
        shell.View.Content = sections;
        shell.Resize(Compact);
        sections.IsCompact.ShouldBeFalse();
        shell.Open();
        sections.SelectedItem = section;
        shell.View.IsPaneOpen.ShouldBeTrue();
    }

    /// <summary> An app with the button that opens the pane above the control </summary>
    private sealed class Shell
    {
        private readonly Window _window;

        public Shell(double width)
        {
            Menu = new NavigationMenu { SelectedIndex = 0, Items = { Home, Settings } };
            View = new NavigationSplitView
            {
                OpenPaneLength = 220,
                BorderThickness = default,
                Pane = Menu,
                Content = PageButton,
            };
            Toggle.Click += (_, _) => View.TogglePane();
            PageButton.Click += (_, _) => PageClicks++;
            DockPanel.SetDock(Toggle, Dock.Top);
            _window = new Window
            {
                Content = new DockPanel { Children = { Toggle, View } },
                Width = width,
                Height = 300,
            };
            _window.Show();
            _window.UpdateLayout();
        }

        public Button Toggle { get; } = new() { Width = 40, Height = 36 };
        public NavigationMenuItem Home { get; } = new() { Content = "Home", Icon = "H" };
        public NavigationMenuItem Settings { get; } = new() { Content = "Settings", Icon = "S" };
        public Button PageButton { get; } =
            new()
            {
                Width = 80,
                Height = 40,
                HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Right,
            };
        public NavigationMenu Menu { get; }
        public NavigationSplitView View { get; }
        public int PageClicks { get; private set; }

        public double PageLeft => View.Presenter.ShouldNotBeNull().TranslatePoint(default, View).ShouldNotBeNull().X;

        public void Resize(double width)
        {
            _window.Width = width;
            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
        }

        public void Reattach()
        {
            var panel = _window.Content.ShouldBeOfType<DockPanel>();
            panel.Children.Remove(View);
            panel.Children.Add(View);
            _window.UpdateLayout();
        }

        public void Open()
        {
            Click(Toggle);
            View.IsPaneOpen.ShouldBeTrue();
        }

        public void Click(Control control)
        {
            FinishAnimations();
            Point point = control
                .TranslatePoint(new Rect(control.Bounds.Size).Center, _window)
                .ShouldNotBeNull($"{control} is not shown");
            _window.MouseMove(point);
            _window.MouseDown(point, MouseButton.Left);
            _window.MouseUp(point, MouseButton.Left);
            _window.UpdateLayout();
        }

        public void Press(Key key, PhysicalKey physical)
        {
            _window.KeyPress(key, RawInputModifiers.None, physical, null);
            _window.KeyRelease(key, RawInputModifiers.None, physical, null);
            _window.UpdateLayout();
        }

        private void FinishAnimations()
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(60);
            _window.UpdateLayout();
        }
    }
}
