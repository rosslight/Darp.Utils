namespace AvaloniaApp.Styling.Controls;

using Avalonia;
using Avalonia.Controls;

/// <summary>
/// The frame all pages share: a vertical scroller around a centered column with a title, an optional description
/// and the page content.
/// </summary>
public sealed class PageLayout : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<PageLayout, string?>(
        nameof(Title)
    );

    public static readonly StyledProperty<string?> DescriptionProperty = AvaloniaProperty.Register<PageLayout, string?>(
        nameof(Description)
    );

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
