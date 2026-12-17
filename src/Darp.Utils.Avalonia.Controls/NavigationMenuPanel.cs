namespace Darp.Utils.Avalonia.Controls;

using System.Diagnostics.CodeAnalysis;
using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>
/// Stacks the items of a <see cref="NavigationMenu"/> at the top and the footer items at the bottom,
/// each in the order of the items. Without room for both, the footer items follow the others.
/// </summary>
[SuppressMessage(
    "Performance",
    "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the template"
)]
internal sealed class NavigationMenuPanel : Panel
{
    static NavigationMenuPanel() => AffectsParentArrange<NavigationMenuPanel>(NavigationMenuItem.IsFooterProperty);

    /// <summary> The items from top to bottom, which is also the order of keyboard navigation </summary>
    internal IEnumerable<NavigationMenuItem> InVisualOrder() =>
        Children.Cast<NavigationMenuItem>().OrderBy(item => item.IsFooter);

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        foreach (Control child in Children)
        {
            child.Measure(availableSize);
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height;
        }
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double footerTop =
            finalSize.Height
            - Children.OfType<NavigationMenuItem>().Where(item => item.IsFooter).Sum(item => item.DesiredSize.Height);
        double y = 0;
        foreach (NavigationMenuItem item in InVisualOrder())
        {
            if (item.IsFooter)
                y = Math.Max(y, footerTop);
            item.Arrange(new Rect(0, y, finalSize.Width, item.DesiredSize.Height));
            y += item.DesiredSize.Height;
        }
        return finalSize;
    }
}
