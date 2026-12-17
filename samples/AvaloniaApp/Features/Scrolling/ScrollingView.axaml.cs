namespace AvaloniaApp.Features.Scrolling;

using Avalonia.Interactivity;
using Avalonia.Threading;
using Darp.Utils.Avalonia;

public sealed partial class ScrollingView : UserControlBase<ScrollingViewModel>
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public ScrollingView()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => ViewModel.AddEntry();
        Live.IsCheckedChanged += (_, _) => _timer.IsEnabled = IsLoaded && Live.IsChecked == true;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        _timer.IsEnabled = Live.IsChecked == true;
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        _timer.Stop();
        base.OnUnloaded(e);
    }
}
