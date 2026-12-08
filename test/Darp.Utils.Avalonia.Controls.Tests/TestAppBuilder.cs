namespace Darp.Utils.Avalonia.Controls.Tests;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Markup.Xaml;
using global::Avalonia.Themes.Fluent;

public class TestApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        Styles.Add(new FluentTheme());
        // FluentTheme does not define the Windows Fluent design tokens
        Resources.MergedDictionaries.Add(
            (IResourceProvider)
                AvaloniaXamlLoader.Load(
                    new Uri("avares://Darp.Utils.Avalonia.Controls/Themes/FluentDesignTokens.axaml")
                )
        );
        Styles.Add(new ControlStyles());
        base.OnFrameworkInitializationCompleted();
    }
}

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
