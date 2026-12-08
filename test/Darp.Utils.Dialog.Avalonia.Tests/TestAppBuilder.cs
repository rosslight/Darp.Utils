namespace Darp.Utils.Dialog.Avalonia.Tests;

using global::Avalonia;
using global::Avalonia.Headless;
using global::Avalonia.Themes.Fluent2;

public class TestApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        Styles.Add(new Fluent2Theme());
        base.OnFrameworkInitializationCompleted();
    }
}

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
