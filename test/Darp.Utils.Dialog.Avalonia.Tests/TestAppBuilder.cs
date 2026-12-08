namespace Darp.Utils.Dialog.Avalonia.Tests;

using global::Avalonia;
using Darp.Utils.Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Themes.Fluent2;

public class TestApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        Styles.Add(new Fluent2Theme());
        Styles.Add(new ControlStyles());
        base.OnFrameworkInitializationCompleted();
    }
}

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
