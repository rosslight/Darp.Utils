namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "Created by the template")]
internal sealed class NavigationMenuPanel : Panel
{
    static NavigationMenuPanel() => AffectsParentArrange<NavigationMenuPanel>(NavigationMenuItem.IsFooterProperty);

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
        NavigationMenuItem? first = null;
        foreach (NavigationMenuItem item in InVisualOrder())
        {
            if (item.IsVisible && item.IsEffectivelyEnabled)
                first ??= item;
            if (item.IsFooter)
                y = Math.Max(y, footerTop);
            item.Arrange(new Rect(0, y, finalSize.Width, item.DesiredSize.Height));
            y += item.DesiredSize.Height;
        }
        if (first?.Parent is NavigationMenu { SelectedIndex: -1 } menu)
            KeyboardNavigation.SetTabOnceActiveElement(menu, first);
        return finalSize;
    }
}
