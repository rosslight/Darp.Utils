namespace AvaloniaApp.Shell;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Darp.Utils.Avalonia;
using Darp.Utils.Avalonia.Controls;

public sealed partial class MainWindow : WindowBase<MainWindowViewModel>
{
    public MainWindow()
    {
        SplashScreenContent = new SplashScreenView();
        InitializeComponent();
    }

    // Like the navigation of WinUI: the pane is open beside the page from a width of 1008, shows only the icons from 641,
    // and hides below. Unless open beside the page, it opens over the page
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnSizeChanged(e);
        bool isWide = e.NewSize.Width >= 1008;
        // Without a rail instead of Overlay, whose animations leave the pane hidden after the mode changes again
        double railWidth = e.NewSize.Width >= 641 ? 48 : 0;
        if (isWide == (Shell.DisplayMode == SplitViewDisplayMode.CompactInline) && railWidth == Shell.CompactPaneLength)
            return;
        Shell.DisplayMode = isWide ? SplitViewDisplayMode.CompactInline : SplitViewDisplayMode.CompactOverlay;
        Shell.CompactPaneLength = railWidth;
        Shell.IsPaneOpen = isWide;
        // Room for the toggle above the page while the pane is hidden
        Page.Margin = railWidth == 0 ? new Thickness(0, 52, 0, 0) : default;
    }

    private void OnTogglePane(object? sender, RoutedEventArgs e) => Shell.IsPaneOpen = !Shell.IsPaneOpen;

    // A pane over the page makes way once the user picked a page
    private void OnPageInvoked(object? sender, NavigationMenuItemInvokedEventArgs e)
    {
        if (Shell.DisplayMode is not SplitViewDisplayMode.CompactInline)
            Shell.IsPaneOpen = false;
    }

    // The split view closes a pane over the page on Escape only while it has the focus, which the toggle beside it lacks
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Key is not Key.Escape || !Shell.IsPaneOpen || Shell.DisplayMode is SplitViewDisplayMode.CompactInline)
            return;
        Shell.IsPaneOpen = false;
        e.Handled = true;
    }

    // Without a rail, the focus would stay on an item that is hidden now
    private void OnPaneClosed(object? sender, RoutedEventArgs e)
    {
        if (Shell.CompactPaneLength == 0 && Navigation.IsKeyboardFocusWithin)
            PaneToggle.Focus();
    }
}
