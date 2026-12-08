namespace AvaloniaApp.Shell;

using Darp.Utils.Avalonia;

public sealed partial class MainWindow : WindowBase<MainWindowViewModel>
{
    public MainWindow()
    {
        SplashScreenContent = new SplashScreenView();
        InitializeComponent();
    }
}
