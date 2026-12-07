namespace Darp.Utils.Avalonia.Tests;

using global::Avalonia;
using Darp.Utils.Avalonia.Controls;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class SettingsCardLayoutTests
{
    [AvaloniaTheory]
    [InlineData(600, false, true)]
    [InlineData(400, true, true)]
    [InlineData(250, true, false)]
    public void HorizontalOrientation_ShouldWrapContentAndHideIconWhenNarrow(
        double width,
        bool isBelow,
        bool isIconVisible
    )
    {
        var (card, content) = ShowCard(width, Orientation.Horizontal);

        IsBelowHeader(card, content).ShouldBe(isBelow);
        HeaderIconHolder(card).IsVisible.ShouldBe(isIconVisible);
    }

    [AvaloniaFact]
    public void VerticalOrientation_ShouldShowContentBelowHeaderOnWideCard()
    {
        var (card, content) = ShowCard(600, Orientation.Vertical);

        IsBelowHeader(card, content).ShouldBeTrue();
        HeaderIconHolder(card).IsVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void CardWithoutHeader_ShouldShowContentAlignedLeft()
    {
        var (card, content) = ShowCard(600, Orientation.Horizontal, hasHeader: false);

        HeaderIconHolder(card).IsVisible.ShouldBeFalse();
        Point contentPosition = content.TranslatePoint(default, card).ShouldNotBeNull();
        contentPosition.X.ShouldBe(card.BorderThickness.Left + card.Padding.Left);
    }

    private static (SettingsCard Card, Control Content) ShowCard(
        double width,
        Orientation orientation,
        bool hasHeader = true
    )
    {
        var content = new Button { Content = "Action" };
        var card = new SettingsCard { ContentOrientation = orientation, Content = content };
        if (hasHeader)
        {
            card.Header = "Header";
            card.Description = "Description";
            card.HeaderIcon = new Border { Width = 20, Height = 20 };
        }
        var window = new Window
        {
            Width = width,
            Height = 400,
            Content = card,
        };
        window.Show();
        window.UpdateLayout();
        return (card, content);
    }

    private static bool IsBelowHeader(SettingsCard card, Control content)
    {
        Control header = HeaderPanel(card);
        double headerBottom = header.TranslatePoint(new Point(0, header.Bounds.Height), card).ShouldNotBeNull().Y;
        return content.TranslatePoint(default, card).ShouldNotBeNull().Y >= headerBottom;
    }

    private static Control HeaderPanel(SettingsCard card) =>
        card.GetVisualDescendants().OfType<StackPanel>().Single(x => x.Name == "PART_HeaderPanel");

    private static Control HeaderIconHolder(SettingsCard card) =>
        card.GetVisualDescendants().OfType<Viewbox>().Single(x => x.Name == "PART_HeaderIconHolder");
}
