# Darp.Utils

[![Test (and publish)](https://github.com/rosslight/Darp.Utils/actions/workflows/test_and_publish.yml/badge.svg)](https://github.com/rosslight/Darp.Utils/actions/workflows/test_and_publish.yml)
![License](https://img.shields.io/github/license/rosslight/Darp.Utils)

This repository bundles all open source c# helper modules of 'rosslight GmbH'.
To extend, add a new project and test project.

The Avalonia packages, including both Avalonia dialog implementations, require Avalonia 12.2.0 or later.

## Darp.Utils.Assets
[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Assets.svg)](https://www.nuget.org/packages/Darp.Utils.Assets)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.Assets)](https://www.nuget.org/packages/Darp.Utils.Assets)

A collection of simple interfaces for app assets targeting desktop apps.

Currently implemented:
- `FolderAssetsService`: Read or write to a specific folder
  DI extensions provide helpers for `ApplicationData`, `ProgramData`, and the App's BaseDirectory
- `EmbeddedResourceAssetsService`: Read files marked as `EmbeddedResource` of a specific Assembly
- `MemoryAssetsService`: InMemory service that can be used for testing

When using DI, it is possible to retrieve the following services:
- `IAssetsFactory`: A factory which is able to retrieve named asset services
- `IReadOnlyAssets`: The base interface which provides readonly access to your assets
- `IAssetsService`: A writable view on your assets, extends `IReadOnlyAssets`
- `IFolderAssetsService`: A writable view on your assets with helpers specific to a directory

Named asset services:
- Supports registration of multiple different asset services
- Retrieval via `IAssetFactory` by supplying the name

Example:
```csharp
// Add EmbeddedResources and AppData assets to the DI Container
ServiceProvider provider = new ServiceCollection()
    .AddAppDataAssetsService(relativePath: "RelativePath")
    .AddEmbeddedResourceAssetsService(name: "AssemblyResources", typeof(Test).Assembly)
    .BuildServiceProvider();

// Example read and write operations with the app data
IAssetsService service = provider.GetRequiredService<IAssetsService>();
await service.SerializeJsonAsync("test.json", new Test("value"));
Test deserialized = await service.DeserializeJsonAsync<Test>("test.json");
await service.WriteTextAsync("test2.txt", "some content");

// Retrieve a named assets service and copy an embedded resource to the app data
IAssetsFactory factory = provider.GetRequiredService<IAssetsFactory>();
IReadOnlyAssetsService resourceService = factory.GetReadOnlyAssets("AssemblyResources");
await resourceService.CopyToAsync("test.json", service, "test.json");

file sealed record Test(string Prop1);
```


## Darp.Utils.Configuration
[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Configuration.svg)](https://www.nuget.org/packages/Darp.Utils.Configuration)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.Configuration)](https://www.nuget.org/packages/Darp.Utils.Configuration)

A writable configuration service. Can be registered using DI and injected into target services.
Usage might include reading, writing and listening to changes via the INotifyPropertyChanged interface.

Example:
```csharp
ServiceProvider provider = new ServiceCollection()
    .AddAppDataAssetsService("RelativePath")
    .AddConfigurationFile<TestConfig>("config.json")
    .BuildServiceProvider();

ConfigService<TestConfig> service = provider.GetRequiredService<ConfigService<TestConfig>>();
TestConfig config = await service.LoadConfigAsync(() => new TestConfig());
await service.UpdateConfigAsync(config => config with { Setting = "NewValue" });
```

## Darp.Utils.Dialog
[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Dialog.svg)](https://www.nuget.org/packages/Darp.Utils.Dialog)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.Dialog)](https://www.nuget.org/packages/Darp.Utils.Dialog)

A lightweight dialog service which allows for opening dialogs from the ViewModel.

| Implementation                                                                                                                                   | Description                                                                      |
|--------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------|
| [![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Dialog.Avalonia.svg)](https://www.nuget.org/packages/Darp.Utils.Dialog.Avalonia)             | Implementation based on Avalonia, with a dialog like the WinUI `ContentDialog`   |
| [![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Dialog.FluentAvalonia.svg)](https://www.nuget.org/packages/Darp.Utils.Dialog.FluentAvalonia) | Implementation based on [FluentAvalonia](https://github.com/amwx/FluentAvalonia) |

Example:
```csharp
ServiceProvider provider = new ServiceCollection()
    .AddSingleton<IDialogService, AvaloniaDialogService>()
    .BuildServiceProvider();

IDialogService dialogService = provider.GetRequiredService<IDialogService>();
// Specify the Type of the dataContext of the window the dialog is supposed to be shown on
//    .WithDialogRoot<MainWindowViewModel>()
await dialogService.CreateMessageBoxDialog("Title", "Message").ShowAsync();

// Assumes you have registered a view for 'SomeViewModel' in a ViewLocator
// Works with any kind of content
var viewModel = new SomeViewModel();
await dialogService.CreateContentDialog("Title", viewModel)
    .SetDefaultButton(ContentDialogButton.Primary)
    .SetCloseButton("Close")
    .SetPrimaryButton("Ok", onClick: model => model.IsModelValid)
    .ShowAsync();
```

Like the WinUI `ContentDialog`, dialogs are limited to 320–548 wide and 184–756 high.
In `Darp.Utils.Dialog.Avalonia`, wrap tall custom views in a `ScrollViewer` unless they already scroll.
To keep navigation usable while a dialog is open, wrap only the page in a `DialogScope` as in the [sample](samples/AvaloniaApp/Shell/MainWindow.axaml).
Style `darp|ContentDialogBox` to change the limits of all dialogs, and add a class to change them for single dialogs:
```csharp
await dialogService.CreateContentDialog("Title", viewModel).AddClass("wide").ShowAsync();
```
```xml
<Style Selector="darp|ContentDialogBox">
    <Setter Property="MaxWidth" Value="600" />
</Style>
<Style Selector="darp|ContentDialogBox.wide">
    <Setter Property="MaxWidth" Value="800" />
</Style>
```
With FluentAvalonia, set the limits of all dialogs with resources, and of single dialogs with a style of the class:
```xml
<Application.Resources>
    <x:Double x:Key="ContentDialogMaxWidth">600</x:Double> <!-- also ContentDialogMinWidth, ...MinHeight, ...MaxHeight -->
</Application.Resources>
<Application.Styles>
    <Style Selector="ui|FAContentDialog.wide /template/ Border#BackgroundElement">
        <Setter Property="MaxWidth" Value="800" />
    </Style>
</Application.Styles>
```

## Darp.Utils.Avalonia
[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Avalonia.svg)](https://www.nuget.org/packages/Darp.Utils.Avalonia)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.Avalonia)](https://www.nuget.org/packages/Darp.Utils.Avalonia)

A collection of classes and methods to help reduce the boilerplate when working with Avalonia. These contain:

- `ViewLocatorBase`: Resolve views at compile-time
- `UserControlBase`, `WindowBase`: Add a `ViewModel` property to have typed access to the DataContext
- `WindowBase.SplashScreenContent`: Show a splash screen until the content is loaded and drawn. Implement `IAsyncInitializable` on the ViewModel to load data while it is shown
- `AvaloniaHelpers`: A collection of helper methods

## Darp.Utils.Avalonia.Controls
[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.Avalonia.Controls.svg)](https://www.nuget.org/packages/Darp.Utils.Avalonia.Controls)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.Avalonia.Controls)](https://www.nuget.org/packages/Darp.Utils.Avalonia.Controls)

Fluent controls for Avalonia. They work with `Avalonia.Themes.Fluent2` and FluentAvalonia.

- `NavigationSplitView` is the shell of an app: the pages in a pane, the selected page beside it. The pane follows the width: open, only the icons, or hidden. Narrow windows open it over the page. The button for that belongs to the app and calls `TogglePane`.
- `NavigationMenu` lists the pages of an app, with optional icons and footer items. The arrow keys only move the focus. Handle `ItemInvoked` to navigate, also when the user picks the current page again. It also works without a `NavigationSplitView`, where `IsCompact` shows only the icons, with the labels as tooltips. Override the resources `NavigationMenuItemIconSize` and `NavigationMenuItemIconMargin` to change the size of the icons and the space around them.
- `SettingsCard`, `SettingsExpander`: Settings controls like the ones of the Windows Community Toolkit
- `ScrollToLatestButton` follows a `ListBox` or `TableView` as rows arrive. Click a row or scroll up to pause. To resume, click the chevron, press End, or scroll to the bottom with the mouse wheel, vertical scrollbar, or touch.

Example:
```xml
<Application xmlns:darp="https://github.com/rosslight/Darp.Utils">
    <Application.Styles>
        <Fluent2Theme />
        <darp:ControlStyles />
    </Application.Styles>
</Application>

<DockPanel>
    <Button DockPanel.Dock="Top" Content="☰" Command="{Binding #Shell.TogglePane}" />
    <darp:NavigationSplitView Name="Shell">
        <darp:NavigationSplitView.Pane>
            <darp:NavigationMenu Name="Navigation" SelectedIndex="0">
                <darp:NavigationMenuItem Icon="⌂" Content="Home" HotKey="Ctrl+H" Tag="{Binding Home}" />
                <darp:NavigationMenuItem Icon="⚙" Content="Settings" HotKey="Ctrl+K" Tag="{Binding Settings}" IsFooter="True" />
            </darp:NavigationMenu>
        </darp:NavigationSplitView.Pane>
        <ContentControl Content="{Binding #Navigation.((darp:NavigationMenuItem)SelectedItem).Tag}" />
    </darp:NavigationSplitView>
</DockPanel>

<darp:SettingsExpander Header="Appearance">
    <darp:SettingsCard Header="Dark mode">
        <ToggleSwitch />
    </darp:SettingsCard>
</darp:SettingsExpander>

<Grid Height="390">
    <ListBox Name="Log" ItemsSource="{Binding Entries}" />
    <darp:ScrollToLatestButton Target="{Binding #Log}" AutomationProperties.Name="Follow latest" />
</Grid>
```

Set `ExpandedModeThresholdWidth` and `CompactModeThresholdWidth` to change the widths at which the pane opens and hides. An app that navigates itself binds the selection to its current page and navigates on `ItemInvoked`. The item is already selected then, so if the app refuses to leave the page, it puts the selection back:
```xml
<darp:NavigationMenu Name="Navigation"
                     SelectedValueBinding="{CompiledBinding Tag, DataType=darp:NavigationMenuItem}"
                     SelectedValue="{CompiledBinding CurrentRoute, Mode=OneWay}"
                     ItemInvoked="OnItemInvoked" />
```
```csharp
Navigation.SelectedValue = viewModel.CurrentRoute;
```

Calling `BringIntoView()` or setting `ScrollViewer.Offset` preserves a pause. Set `IsFollowing` to `true` to resume from code or a view model. The [sample](samples/AvaloniaApp/Features/Scrolling/ScrollingView.axaml) uses `Content` and the read-only `NewItemCount` to add a localized label.

## Darp.Utils.ResxSourceGenerator
[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.ResxSourceGenerator.svg)](https://www.nuget.org/packages/Darp.Utils.ResxSourceGenerator)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.ResxSourceGenerator)](https://www.nuget.org/packages/Darp.Utils.ResxSourceGenerator)

A source generator for generating strongly typed singleton resource classes from .resx files.
Additional documentation [here](https://github.com/rosslight/Darp.Utils/tree/main/src/Darp.Utils.ResxSourceGenerator/README.md).

## Darp.Utils.TestRail

[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.TestRail.svg)](https://www.nuget.org/packages/Darp.Utils.TestRail)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.TestRail)](https://www.nuget.org/packages/Darp.Utils.TestRail)

A library allowing for communication with a TestRail instance in a easy and modern way.

Core features:
- Modern: Build on the latest .Net technologies. NativeAot compatible
- Extensible: `ITestRailService` is the core with a bunch of extension methods defining the actual API
- Testable: Operates purely on the interface `ITestRailService` which can be mocked easily

Getting started:
```csharp
var service = TestRailService.Create("https://[your-organization].testrail.io", "username", "passwordOrApiKey");
var projectsEnumerable = service.GetProjects(ProjectsFilter.ActiveProjectsOnly);
await foreach (var project in projectsEnumerable)
{
    var casesEnumerable = service.GetCases(project.Id);
}
var caseResponse = await service.GetCaseAsync((CaseId)1);
var customProperty = caseResponse.Properties["custom_property"].GetString();
await service.UpdateCase(new UpdateCaseRequest { CaseId = caseResponse.Id, Title = "New Title" });
```

Extension methods:
```csharp
public static async Task<GetCaseResponse> GetCaseAsync(this ITestRailService testRailService, CaseId caseId)
{
    var jsonTypeInfo = YourSourceGenerationContext.Default.GetCaseResponse;
    return await testRailService.GetAsync($"/get_case/{(int)caseId}", jsonTypeInfo, default(cancellationToken));
}
```

Usage with `IHttpClientFactory` for http client caching:
```csharp
var provider = new ServiceCollection()
    .AddHttpClient("TestRailClient", (provider, client) =>
        {
            client.BaseAddress = new Uri("https://[your-organization].testrail.io");
            var authBytes = Encoding.UTF8.GetBytes("username:passwordOrApiKey");
            var base64Authorization = Convert.ToBase64String(authBytes);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", base64Authorization);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
    .AddSingleton<ITestRailService>(provider => new TestRailService<IHttpClientFactory>(
        provider.GetRequiredService<IHttpClientFactory>(),
        factory => factory.CreateClient("TestRailClient"),
        NullLogger.Instance))
    .BuildServiceProvider();
var service = provider.GetRequiredService<ITestRailService>();
```

## Darp.Utils.SimpleArgumentParser

[![NuGet](https://img.shields.io/nuget/v/Darp.Utils.SimpleArgumentParser.svg)](https://www.nuget.org/packages/Darp.Utils.SimpleArgumentParser)
[![Downloads](https://img.shields.io/nuget/dt/Darp.Utils.SimpleArgumentParser)](https://www.nuget.org/packages/Darp.Utils.SimpleArgumentParser)

A simple argument parser for command line applications. Provides a simple, typed syntax for parsing command line arguments without a complex CLI configuration.

It was created to have a simple argument parser that can be used for example scripts or single-command CLIs.

Features:
- Positional arguments
- Named arguments (options)
- Flags (`store_true`)
- Required/default values
- AOT/trimming friendly

No goals:
- Fully featured CLI framework. For this, please use e.g. [Spectre.Console.Cli](https://github.com/spectreconsole/spectre.console.cli) or [ConsoleAppFramework](https://github.com/Cysharp/ConsoleAppFramework).

How to use:

By default, every type that implements `ISpanParsable` can be parsed automatically. Other types have to provide a manual parser.
After parsing, the values can be resolved from the `ParseResult` object. Optional arguments return nullable values.

```csharp
var parser = new ArgumentParser();
Argument<string> myNameArgument = parser.AddRequiredPositional<string>("myName");
OptionalArgument<int> myAgeArgument = parser.AddPositional<int>("myAge");
Argument<bool> isVerboseArgument = parser.AddFlag("--verbose");
Argument<Size> isAwesomeArgument = parser.AddNamed("--size", parser: ArgumentParsers.TryParseEnumIgnoreCase, defaultValue: Size.Medium);
OptionalArgument<bool> livesInEuropeArgument = parser.AddNamed<bool>("--livesInEurope", parser: static (value, _, out result) =>
{
    if (value is "y" or "yes")
    {
        result = true;
        return true;
    }
    result = false;
    return false;
});

ParseResult result = parser.ParseOrExit(args);

string myName = result.GetValue(myNameArgument);
int? myAge = result.GetValue(myAgeArgument);
bool isVerbose = result.GetValue(isVerboseArgument);
Size isAwesome = result.GetValue(isAwesomeArgument);
bool? livesInEurope = result.GetValue(livesInEuropeArgument);

public enum Size
{
    Small,
    Medium,
    Large,
}
```
