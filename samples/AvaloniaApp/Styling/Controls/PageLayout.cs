namespace AvaloniaApp.Styling.Controls;

using Avalonia;
using Avalonia.Controls;

/// <summary>
/// The frame all pages share: a vertical scroller around a centered column with a title, an optional description
/// and the page content.
/// </summary>
public sealed partial class PageLayout : ContentControl
{
    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    [GeneratedStyledProperty]
    public partial string? Description { get; set; }
}
