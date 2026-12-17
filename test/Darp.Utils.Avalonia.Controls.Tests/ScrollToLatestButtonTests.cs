namespace Darp.Utils.Avalonia.Controls.Tests;

using System.Collections.ObjectModel;
using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class ScrollToLatestButtonTests
{
    [AvaloniaFact]
    public void RapidAppend_PressBetweenLayoutAndRender_ShouldPause()
    {
        var feed = new Feed();
        var point = new Point(90, 110);
        // MouseDown flushes rendering before sending input. Raise the press on the actual hit
        // between layout and the next frame, while the virtualized rows are being replaced.
        feed.Window.MouseMove(point);
        feed.Append(50);
        feed.Window.UpdateLayout();
        var hit = feed.Window.InputHitTest(point).ShouldBeAssignableTo<Control>().ShouldNotBeNull();
        double pressed = feed.Scroll.Offset.Y;
        using var pointer = new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true);
        var properties = new PointerPointProperties(
            RawInputModifiers.LeftMouseButton,
            PointerUpdateKind.LeftButtonPressed
        );
        hit.RaiseEvent(new PointerPressedEventArgs(hit, pointer, feed.Window, point, 0, properties, KeyModifiers.None));
        feed.Append(50);

        feed.Scroll.Offset.Y.ShouldBe(pressed);
        feed.Button.IsVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ClickingColumnHeader_ShouldKeepFollowing()
    {
        var feed = new Feed();
        feed.Click(new Point(90, 20));
        feed.Append(50);

        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsVisible.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void AppendAtBottom_ShouldFollowAndPreserveSelectionAndHorizontalPosition()
    {
        var feed = new Feed();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Scroll.Offset = feed.Scroll.Offset.WithX(120);
        int selected = feed.Rows.Count - 1;
        feed.Table.SelectedIndex = selected;
        feed.Window.UpdateLayout();

        feed.Append(50);

        feed.Scroll.Offset.ShouldBe(new Vector(120, feed.Scroll.ScrollBarMaximum.Y));
        feed.Table.SelectedIndex.ShouldBe(selected);
        feed.Button.IsVisible.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void ClickingRowAtBottom_ShouldPauseUntilResumed()
    {
        var feed = new Feed();
        feed.Click(new Point(90, 110));
        int selected = feed.Table.SelectedIndex;
        selected.ShouldBeGreaterThanOrEqualTo(0);
        double paused = feed.Scroll.Offset.Y;
        paused.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.IsVisible.ShouldBeFalse();

        feed.Append(1);

        feed.Scroll.Offset.Y.ShouldBe(paused);
        feed.Button.NewItemCount.ShouldBe(1);
        feed.Button.IsVisible.ShouldBeTrue();
        feed.Wheel(-100);
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Append(50);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Table.SelectedIndex.ShouldBe(selected);
    }

    [AvaloniaFact]
    public void BringIntoView_AfterSelectingLastRowAndShrinkingViewport_ShouldStayPaused()
    {
        var feed = new Feed(height: 600);
        var lastRow = feed.Table.ContainerFromIndex(feed.Rows.Count - 1).ShouldNotBeNull();
        feed.Click(lastRow.TranslatePoint(new Point(90, 10), feed.Window).ShouldNotBeNull());
        feed.Table.SelectedIndex.ShouldBe(feed.Rows.Count - 1);
        feed.Button.IsFollowing.ShouldBeFalse();

        double paused = feed.Scroll.Offset.Y;
        feed.Table.Height = 400;
        feed.Window.UpdateLayout();
        feed.Scroll.Offset.Y.ShouldBe(paused);
        feed.Scroll.ScrollBarMaximum.Y.ShouldBe(paused + 200);
        feed.Button.IsFollowing.ShouldBeFalse();

        lastRow.BringIntoView();
        feed.Window.UpdateLayout();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeFalse();

        feed.Append(10);
        feed.Scroll.Offset.Y.ShouldBe(paused + 200);
        feed.Button.NewItemCount.ShouldBe(10);
        feed.Button.IsVisible.ShouldBeTrue();

        VerticalScrollBar(feed.Scroll).ScrollToEnd();
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Button.NewItemCount.ShouldBe(0);
    }

    [AvaloniaFact]
    public void DraggingThumbToBottom_AfterReattachingTarget_ShouldResume()
    {
        var feed = new Feed();
        feed.Wheel(10);
        feed.Button.Target = null;
        feed.Button.Target = feed.Table;
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeFalse();

        var thumb = VerticalScrollBar(feed.Scroll).GetVisualDescendants().OfType<Thumb>().Single();
        Point start = thumb
            .TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), feed.Window)
            .ShouldNotBeNull();
        var end = new Point(start.X, feed.Window.Height);
        feed.Window.MouseMove(start);
        feed.Window.MouseDown(start, MouseButton.Left);
        feed.Window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        feed.Window.MouseUp(end, MouseButton.Left);
        feed.Window.UpdateLayout();

        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ReplacingViewerTemplate_ShouldListenOnlyToNewScrollBar()
    {
        var feed = new Feed();
        var oldBar = VerticalScrollBar(feed.Scroll);
        var template = feed.Scroll.Template;
        feed.Scroll.Template = null;
        feed.Scroll.ApplyTemplate();
        feed.Scroll.Template = template;
        feed.Window.UpdateLayout();
        var newBar = VerticalScrollBar(feed.Scroll);
        newBar.ShouldNotBeSameAs(oldBar);

        feed.Button.IsFollowing = false;
        oldBar.ScrollToEnd();
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Wheel(5);
        newBar.ScrollToEnd();
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ScrollbarToBottom_WithHorizontalBringIntoViewBeforeLayout_ShouldResume()
    {
        var feed = new Feed();
        feed.Click(new Point(90, 110));
        feed.Append(1);
        var row = feed.Table.ContainerFromIndex(feed.Table.SelectedIndex).ShouldNotBeNull();

        VerticalScrollBar(feed.Scroll).ScrollToEnd();
        row.BringIntoView(new Rect(740, 5, 10, 10));
        feed.Window.UpdateLayout();

        feed.Scroll.Offset.X.ShouldBeGreaterThan(0);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ScrollbarToBottom_WithNestedBringIntoViewBeforeLayout_ShouldResume()
    {
        var feed = new NestedFeed();
        feed.Outer.LineUp();
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeFalse();

        VerticalScrollBar(feed.Outer).ScrollToEnd();
        feed.Child.BringIntoView(new Rect(0, 490, 10, 10));
        feed.Window.UpdateLayout();

        feed.Inner.Offset.Y.ShouldBeGreaterThan(0);
        feed.Outer.Offset.Y.ShouldBe(feed.Outer.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void WheelHandledByRow_AtBottom_ShouldStayPaused()
    {
        var feed = new Feed();
        feed.Click(new Point(90, 110));
        var row = feed.Table.ContainerFromIndex(feed.Table.SelectedIndex).ShouldNotBeNull();
        bool received = false;
        row.PointerWheelChanged += (_, e) =>
        {
            received = true;
            e.Handled = true;
        };

        feed.Wheel(-1);

        received.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void NestedScroll_ShouldResumeOnlyWhenInputChainsToOuterList(bool wheel)
    {
        var feed = new NestedFeed();
        void ScrollDown()
        {
            if (wheel)
            {
                var point = feed.Inner.TranslatePoint(new Point(20, 20), feed.Window).ShouldNotBeNull();
                feed.Window.MouseWheel(point, new Vector(0, -1));
            }
            else
                feed.Inner.Presenter.ShouldNotBeNull()
                    .RaiseEvent(new ScrollGestureEventArgs(ScrollGestureEventArgs.GetNextFreeId(), new Vector(0, 50)));
            feed.Window.UpdateLayout();
        }

        feed.Button.IsFollowing = false;
        ScrollDown();
        feed.Inner.Offset.Y.ShouldBeGreaterThan(0);
        feed.Button.IsFollowing.ShouldBeFalse();

        feed.Inner.ScrollToEnd();
        feed.Inner.IsScrollChainingEnabled = false;
        feed.Window.UpdateLayout();
        ScrollDown();
        feed.Button.IsFollowing.ShouldBeFalse();

        feed.Inner.IsScrollChainingEnabled = true;
        feed.Outer.LineUp();
        feed.Window.UpdateLayout();
        feed.Outer.Offset.Y.ShouldBeLessThan(feed.Outer.ScrollBarMaximum.Y);
        ScrollDown();
        feed.Outer.Offset.Y.ShouldBe(feed.Outer.ScrollBarMaximum.Y);
        feed.Button.IsFollowing.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ProgrammaticOffsetToBottom_AfterPartialWheelScroll_ShouldStayPaused()
    {
        var feed = new Feed();
        feed.Wheel(5);
        feed.Wheel(-1);
        feed.Button.IsFollowing.ShouldBeFalse();

        feed.Scroll.Offset = feed.Scroll.Offset.WithY(feed.Scroll.ScrollBarMaximum.Y);
        feed.Window.UpdateLayout();

        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Append(1);
        feed.Button.NewItemCount.ShouldBe(1);
    }

    [AvaloniaFact]
    public void ScrollGestureToBottom_AfterSelectingRow_ShouldResumeFollowing()
    {
        var feed = new Feed();
        feed.Click(new Point(90, 110));
        feed.Append(3);
        feed.Button.IsFollowing.ShouldBeFalse();

        feed.Scroll.Presenter.ShouldNotBeNull()
            .RaiseEvent(new ScrollGestureEventArgs(ScrollGestureEventArgs.GetNextFreeId(), new Vector(0, 200)));
        feed.Window.UpdateLayout();

        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Append(1);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void ShrinkingViewport_WhileFollowing_ShouldKeepLatestRowVisible()
    {
        var feed = new Feed(height: 600);
        feed.Table.Height = 400;
        feed.Window.UpdateLayout();

        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void AppendWhileScrolledUp_ShouldShowButtonUntilClicked()
    {
        var feed = new Feed();
        feed.Scroll.Offset = feed.Scroll.Offset.WithX(120);
        feed.Wheel(5);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.IsVisible.ShouldBeFalse();
        Vector paused = feed.Scroll.Offset;

        feed.Append(10);

        feed.Scroll.Offset.ShouldBe(paused);
        feed.Button.IsEffectivelyVisible.ShouldBeTrue();
        feed.Button.NewItemCount.ShouldBe(10);
        feed.Button.Content.ShouldBeNull();
        feed.Button.Icon.ShouldNotBeNull();
        feed.Button.Bounds.Width.ShouldBe(feed.Button.Bounds.Height);
        feed.Button.Background.ShouldNotBeNull();
        feed.Wheel(-1);
        feed.Button.IsVisible.ShouldBeTrue();
        Point center = feed
            .Button.TranslatePoint(feed.Button.Bounds.Center - feed.Button.Bounds.Position, feed.Window)
            .ShouldNotBeNull();
        feed.Click(center);
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Scroll.Offset.ShouldBe(new Vector(120, feed.Scroll.ScrollBarMaximum.Y));

        feed.Append(1);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void ResumeBeforeNextLayout_ShouldKeepFollowingWhenRowsArrive()
    {
        var feed = new Feed();
        feed.Wheel(5);
        feed.Append(3);

        feed.Button.IsFollowing = true;
        feed.Append(1);

        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsVisible.ShouldBeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ScrollingUpDuringAppend_ShouldPause(bool scrollFirst)
    {
        var feed = new Feed();
        if (!scrollFirst)
            feed.Rows.Add(40);
        feed.Scroll.PageUp();
        double paused = feed.Scroll.Offset.Y;
        if (scrollFirst)
            feed.Rows.Add(40);
        feed.Window.UpdateLayout();

        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Scroll.Offset.Y.ShouldBe(paused);
        feed.Button.NewItemCount.ShouldBe(scrollFirst ? 1 : 0);
        feed.Button.IsVisible.ShouldBe(scrollFirst);
    }

    [AvaloniaFact]
    public void ScrollingToBottom_ShouldClearNotificationAndResumeFollowing()
    {
        var feed = new Feed();
        feed.Wheel(5);
        feed.Append(3);
        feed.Button.IsVisible.ShouldBeTrue();

        feed.Wheel(-100);
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Append(3);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void Reset_ShouldKeepPauseAndStartCountingAgain()
    {
        var feed = new Feed();
        feed.Wheel(5);
        feed.Append(3);
        feed.Button.IsVisible.ShouldBeTrue();

        feed.Rows.Clear();
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Append(30);
        feed.Button.NewItemCount.ShouldBe(30);
        feed.Button.IsVisible.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(0);
    }

    [AvaloniaFact]
    public void TargetChange_ShouldClearNotificationAndStopListeningToOldItems()
    {
        var feed = new Feed();
        feed.Wheel(5);
        feed.Append(1);
        feed.Button.Target = null;
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Scroll.Offset = feed.Scroll.ScrollBarMaximum;
        feed.Window.UpdateLayout();
        Vector offset = feed.Scroll.Offset;
        feed.Append(5);
        feed.Scroll.Offset.ShouldBe(offset);
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(0);
    }

    [AvaloniaFact]
    public void Paused_ShouldWaitForTrailingAddAndRespectCustomContent()
    {
        var feed = new Feed();
        feed.Button.Content = "Resume";
        feed.Button.Icon = null;
        feed.Wheel(4);
        feed.Rows.Insert(2, -1);
        feed.Window.UpdateLayout();
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(0);

        feed.Append(3);
        feed.Button.IsVisible.ShouldBeTrue();
        feed.Button.NewItemCount.ShouldBe(3);
        feed.Button.Content.ShouldBe("Resume");
        feed.Button.IsFollowing = true;
        feed.Window.UpdateLayout();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void RemovingPendingRows_ShouldCountOnlyRemainingArrivals()
    {
        var feed = new Feed();
        var rows = new AvaloniaList<int>(feed.Rows);
        feed.Table.ItemsSource = rows;
        feed.Window.UpdateLayout();
        feed.Wheel(5);
        rows.AddRange(Enumerable.Range(40, 4));
        feed.Window.UpdateLayout();

        rows.RemoveAt(41);
        feed.Window.UpdateLayout();
        feed.Button.NewItemCount.ShouldBe(3);

        rows.RemoveRange(39, 2); // One old row and one pending arrival.
        feed.Window.UpdateLayout();
        feed.Button.NewItemCount.ShouldBe(2);

        rows.RemoveRange(39, 2);
        feed.Window.UpdateLayout();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Button.IsFollowing.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void RemovingFirstRowWhilePaused_ShouldLeaveAnchoringToAvalonia()
    {
        var feed = new Feed();
        feed.Wheel(4);
        Vector paused = feed.Scroll.Offset;

        feed.Rows.RemoveAt(0);

        // Avalonia can adjust the offset during layout. The button must not adjust it first.
        feed.Scroll.Offset.ShouldBe(paused);
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void FilterReplacement_ShouldIgnoreExistingRowsAndCountNewBatches()
    {
        var feed = new Feed();
        feed.Wheel(4);
        feed.Append(3);
        var filtered = new AvaloniaList<int>(Enumerable.Range(0, 20));
        feed.Table.ItemsSource = filtered;
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Button.IsVisible.ShouldBeFalse();
        filtered.AddRange(Enumerable.Range(20, 50));
        feed.Window.UpdateLayout();
        feed.Button.NewItemCount.ShouldBe(50);
    }

    [AvaloniaFact]
    public void RollingBuffer_AtTop_ShouldPublishOneCountPerBatch()
    {
        var feed = new Feed();
        feed.Scroll.Offset = default;
        feed.Window.UpdateLayout();
        var counts = new List<int>();
        feed.Button.PropertyChanged += (_, e) =>
        {
            if (e.Property == ScrollToLatestButton.NewItemCountProperty)
                counts.Add(feed.Button.NewItemCount);
        };

        for (int i = 0; i < 50; i++)
        {
            feed.Rows.RemoveAt(0);
            feed.Rows.Add(40 + i);
        }
        feed.Window.UpdateLayout();

        counts.ShouldBe(new[] { feed.Rows.Count });
        feed.Button.IsVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void RollingBuffer_ShouldCountOnlyRetainedRowsAndResumeAtFullCapacity()
    {
        var feed = new Feed();
        feed.Wheel(4);
        for (int i = 0; i < 60; i++)
        {
            feed.Rows.RemoveAt(0);
            feed.Rows.Add(40 + i);
        }
        feed.Window.UpdateLayout();
        feed.Button.NewItemCount.ShouldBe(40);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.IsFollowing = true;
        feed.Window.UpdateLayout();
        feed.Rows.RemoveAt(0);
        feed.Rows.Add(100);
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void SelectionScrolling_ShouldRespectLocalValuesAndRestoreThePreviousTarget()
    {
        var feed = new Feed();
        feed.Table.AutoScrollToSelectedItem.ShouldBeFalse();
        var other = new ListBox { AutoScrollToSelectedItem = true };
        feed.Button.Target = other;
        feed.Table.AutoScrollToSelectedItem.ShouldBeTrue();
        other.AutoScrollToSelectedItem.ShouldBeTrue();
        feed.Button.Target = feed.Table;
        feed.Window.Content = null;
        feed.Table.AutoScrollToSelectedItem.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ResumeWithSelectedRow_ShouldKeepFollowingWhenTheBufferRolls()
    {
        var feed = new Feed();
        feed.Click(new Point(90, 110));
        object selected = feed.Table.SelectedItem.ShouldNotBeNull();
        feed.Button.IsFollowing.ShouldBeFalse();

        void Roll()
        {
            for (int i = 0; i < 6; i++)
            {
                feed.Rows.RemoveAt(0);
                feed.Rows.Add(feed.Rows[^1] + 1);
            }
            feed.Window.UpdateLayout();
        }

        Roll();
        feed.Button.IsFollowing = true;
        feed.Window.UpdateLayout();
        Roll();
        feed.Table.SelectedItem.ShouldBe(selected);
        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
        feed.Button.IsVisible.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void Paused_OnlyCountArrivalsOnceTheListOverflows()
    {
        var feed = new Feed();
        feed.Rows.Clear();
        feed.Append(1);
        feed.Click(new Point(90, 55));
        feed.Append(1);

        feed.Scroll.ScrollBarMaximum.Y.ShouldBe(0);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Button.IsVisible.ShouldBeFalse();

        while (feed.Rows.Count < 10 && feed.Scroll.ScrollBarMaximum.Y == 0)
            feed.Append(1);

        feed.Scroll.ScrollBarMaximum.Y.ShouldBeGreaterThan(0);
        feed.Button.NewItemCount.ShouldBe(1);
        feed.Button.IsVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ResizeToFit_ShouldClearTheCountWithoutResuming()
    {
        var feed = new Feed(height: 600);
        feed.Table.Height = 220;
        feed.Rows.Clear();
        feed.Append(4);
        feed.Button.IsFollowing = false;
        feed.Append(3);
        feed.Button.IsVisible.ShouldBeTrue();

        feed.Table.Height = 600;
        feed.Window.UpdateLayout();
        feed.Scroll.ScrollBarMaximum.Y.ShouldBe(0);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Button.IsVisible.ShouldBeFalse();

        feed.Table.Height = 220;
        feed.Window.UpdateLayout();
        feed.Scroll.ScrollBarMaximum.Y.ShouldBeGreaterThan(0);
        feed.Button.IsVisible.ShouldBeFalse();
        feed.Append(1);
        feed.Button.NewItemCount.ShouldBe(1);
    }

    [AvaloniaFact]
    public void WheelDown_WhenAllRowsFit_ShouldResume()
    {
        var feed = new Feed();
        feed.Rows.Clear();
        feed.Append(2);
        feed.Click(new Point(90, 55));
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Wheel(-1);
        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Append(40);
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    [AvaloniaFact]
    public void Reattach_ShouldPreservePauseAndDiscardTheOldCount()
    {
        var feed = new Feed();
        feed.Wheel(2);
        feed.Append(1);
        feed.Button.IsVisible.ShouldBeTrue();
        var page = feed.Window.Content;
        feed.Window.Content = null;
        feed.Table.ItemsSource = new ObservableCollection<int>(Enumerable.Range(100, 40));
        feed.Window.Content = page;
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(0);
        feed.Button.IsVisible.ShouldBeFalse();
    }

    [AvaloniaFact]
    public void KeyboardNavigation_ShouldPauseUntilEnd()
    {
        var feed = new Feed();
        feed.Table.SelectedIndex = feed.Rows.Count - 1;
        feed.Table.ContainerFromIndex(feed.Table.SelectedIndex).ShouldNotBeNull().Focus().ShouldBeTrue();
        feed.Window.KeyPress(Key.Up, RawInputModifiers.None, PhysicalKey.ArrowUp, null);
        feed.Window.KeyRelease(Key.Up, RawInputModifiers.None, PhysicalKey.ArrowUp, null);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Append(3);
        feed.Button.IsFollowing.ShouldBeFalse();
        feed.Button.NewItemCount.ShouldBe(3);
        feed.Window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
        feed.Window.UpdateLayout();
        feed.Button.IsFollowing.ShouldBeTrue();
        feed.Scroll.Offset.Y.ShouldBe(feed.Scroll.ScrollBarMaximum.Y);
    }

    private static ScrollBar VerticalScrollBar(ScrollViewer viewer) =>
        viewer
            .GetVisualDescendants()
            .OfType<ScrollBar>()
            .Single(bar => bar.TemplatedParent == viewer && bar.Orientation == Orientation.Vertical);

    private sealed class NestedFeed
    {
        public Border Child { get; } =
            new()
            {
                Width = 200,
                Height = 500,
                Background = Brushes.Transparent,
            };
        public ScrollViewer Inner { get; }
        public ScrollViewer Outer { get; }
        public ScrollToLatestButton Button { get; }
        public Window Window { get; }

        public NestedFeed()
        {
            Inner = new ScrollViewer { Height = 100, Content = Child };
            var list = new ListBox
            {
                Items =
                {
                    new Border { Height = 400 },
                    Inner,
                },
            };
            Button = new ScrollToLatestButton { Target = list };
            Window = new Window
            {
                Width = 350,
                Height = 220,
                Content = new Grid { Children = { list, Button } },
            };
            Window.Show();
            Window.UpdateLayout();
            Outer = list.Scroll.ShouldBeOfType<ScrollViewer>();
        }
    }

    private sealed class Feed
    {
        public ObservableCollection<int> Rows { get; } = new(Enumerable.Range(0, 40));
        public TableView Table { get; }
        public ScrollToLatestButton Button { get; }
        public Window Window { get; }
        public ScrollViewer Scroll { get; }

        public Feed(int height = 220)
        {
            Table = new TableView
            {
                ItemsSource = Rows,
                Columns =
                {
                    new TableViewColumn { Header = "Entry", Width = new GridLength(810) },
                },
            };
            Button = new ScrollToLatestButton { Target = Table };
            Window = new Window
            {
                Width = 350,
                Height = height,
                Content = new Grid { Children = { Table, Button } },
            };
            Window.Show();
            Window.UpdateLayout();
            Scroll = Table.Scroll.ShouldBeOfType<ScrollViewer>();
            Scroll.ScrollBarMaximum.Y.ShouldBeGreaterThan(0);
        }

        public void Append(int count)
        {
            for (int i = 0; i < count; i++)
                Rows.Add(Rows.Count);
            Window.UpdateLayout();
        }

        public void Wheel(double delta)
        {
            Window.MouseWheel(new Point(90, 110), new Vector(0, delta));
            Window.UpdateLayout();
        }

        public void Click(Point point)
        {
            Window.MouseDown(point, MouseButton.Left);
            Window.MouseUp(point, MouseButton.Left);
            Window.UpdateLayout();
        }
    }
}
