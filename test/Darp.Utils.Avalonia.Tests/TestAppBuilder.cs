namespace Darp.Utils.Avalonia.Tests;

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
                AvaloniaXamlLoader.Load(new Uri("avares://Darp.Utils.Avalonia/Themes/FluentDesignTokens.axaml"))
        );
        Styles.Add(new DarpUtilsStyles());
        base.OnFrameworkInitializationCompleted();
    }
}

public class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
