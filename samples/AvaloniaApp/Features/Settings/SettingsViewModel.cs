namespace AvaloniaApp.Features.Settings;

using System.Globalization;
using Avalonia;
using Avalonia.Styling;
using AvaloniaApp.Localization;
using AvaloniaApp.Shell;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public sealed partial class SettingsViewModel : ViewModelBase
{
    public SettingsViewModel()
    {
        Theme = Themes[0];
        Language = Languages[0];
    }

    public Resources I18N { get; } = Resources.Default;

    public SettingOption<ThemeVariant>[] Themes { get; } =
    [
        new(ThemeVariant.Default, () => Resources.Default.Settings_UseSystemSetting),
        new(ThemeVariant.Light, () => Resources.Default.Settings_Theme_Light),
        new(ThemeVariant.Dark, () => Resources.Default.Settings_Theme_Dark),
    ];

    public SettingOption<CultureInfo?>[] Languages { get; } =
    [
        new(null, () => Resources.Default.Settings_UseSystemSetting),
        new(CultureInfo.GetCultureInfo("en"), () => "English"),
        new(CultureInfo.GetCultureInfo("de"), () => "Deutsch"),
    ];

    [ObservableProperty]
    public partial SettingOption<ThemeVariant> Theme { get; set; }

    [ObservableProperty]
    public partial SettingOption<CultureInfo?> Language { get; set; }

    partial void OnThemeChanged(SettingOption<ThemeVariant> value) =>
        Application.Current!.RequestedThemeVariant = value.Value;

    partial void OnLanguageChanged(SettingOption<CultureInfo?> value) => I18N.Culture = value.Value;

    [ObservableProperty]
    public partial bool IsReadOnly { get; set; }

    [ObservableProperty]
    public partial string? Signature { get; set; }

    [ObservableProperty]
    public partial bool ShowTips { get; set; } = true;

    [RelayCommand]
    private void Reset()
    {
        Theme = Themes[0];
        Language = Languages[0];
    }
}

/// <summary> An option to select. Its name follows the language </summary>
public abstract class SettingOption : ObservableObject
{
    private readonly Func<string> _getName;

    protected SettingOption(Func<string> getName)
    {
        _getName = getName;
        Resources.Default.CultureChanged += (_, _) => OnPropertyChanged(nameof(Name));
    }

    public string Name => _getName();

    // Screen readers announce the selected item as text
    public override string ToString() => Name;
}

/// <summary> An option to select and the value it stands for </summary>
public sealed class SettingOption<T>(T value, Func<string> getName) : SettingOption(getName)
{
    public T Value { get; } = value;
}
