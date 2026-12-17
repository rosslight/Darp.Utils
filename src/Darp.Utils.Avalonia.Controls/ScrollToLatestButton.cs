namespace Darp.Utils.Avalonia.Controls;

using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;

/// <summary>
/// Follows new rows until the reader clicks a row or scrolls up. The button appears when
/// new rows extend below the viewport. Clicking it or scrolling to the bottom resumes following.
/// </summary>
/// <remarks>
/// Place the button over its target in the same grid cell and include <see cref="ControlStyles"/>
/// in the application styles. The default button shows only a chevron. Set a localized
/// AutomationProperties.Name for screen readers or supply a visible label via <see cref="ContentControl.Content"/>.
/// While attached, the button disables the target's default scrolling to the selected item
/// so a rolling list can keep its selection while following new entries.
/// Bringing a row into view or setting the viewer's offset preserves a pause.
/// Set <see cref="IsFollowing"/> to true to resume programmatically.
/// </remarks>
public sealed class ScrollToLatestButton : Button
{
    private const double BottomTolerance = 1;
    private int _appendedCount;
    private int _newItemCount;
    private RoutedEventArgs? _inputFromContent;
    private ScrollBar? _verticalScrollBar;
    private IDisposable? _selectionScrollOverride;

    /// <summary> Defines the <see cref="Target"/> property. </summary>
    public static readonly StyledProperty<ListBox?> TargetProperty = AvaloniaProperty.Register<
        ScrollToLatestButton,
        ListBox?
    >(nameof(Target));

    /// <summary> Defines the <see cref="IsFollowing"/> property. </summary>
    public static readonly StyledProperty<bool> IsFollowingProperty = AvaloniaProperty.Register<
        ScrollToLatestButton,
        bool
    >(nameof(IsFollowing), defaultValue: true, defaultBindingMode: BindingMode.TwoWay);

    /// <summary> Defines the <see cref="NewItemCount"/> property. </summary>
    public static readonly DirectProperty<ScrollToLatestButton, int> NewItemCountProperty =
        AvaloniaProperty.RegisterDirect<ScrollToLatestButton, int>(nameof(NewItemCount), button => button.NewItemCount);

    /// <summary> Defines the <see cref="Icon"/> property. </summary>
    public static readonly StyledProperty<object?> IconProperty = AvaloniaProperty.Register<
        ScrollToLatestButton,
        object?
    >(nameof(Icon));

    static ScrollToLatestButton()
    {
        IsVisibleProperty.OverrideDefaultValue<ScrollToLatestButton>(false);
    }

    /// <summary> The list or table to follow. Its template must provide a <see cref="ScrollViewer"/>. </summary>
    public ListBox? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <summary> Whether to follow the bottom of the list. Set to true to jump to the latest row. </summary>
    public bool IsFollowing
    {
        get => GetValue(IsFollowingProperty);
        set => SetValue(IsFollowingProperty, value);
    }

    /// <summary>
    /// Rows appended while paused since the bottom was last visible. A batch that extends
    /// below the viewport counts in full. Resuming, resetting the collection or detaching clears the count.
    /// </summary>
    public int NewItemCount
    {
        get => _newItemCount;
        private set
        {
            bool wasEmpty = _newItemCount == 0;
            if (SetAndRaise(NewItemCountProperty, ref _newItemCount, value) && wasEmpty != (value == 0))
                SetCurrentValue(IsVisibleProperty, value > 0);
        }
    }

    /// <summary> The icon beside the optional label. Set to null to hide the default chevron. </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == TargetProperty)
        {
            ClearNewItems();
            if (this.IsAttachedToVisualTree())
            {
                Detach(change.GetOldValue<ListBox?>());
                Attach(Target);
            }
        }
        else if (change.Property == IsFollowingProperty && IsFollowing)
        {
            ClearNewItems();
            if (this.IsAttachedToVisualTree() && Target?.Scroll is ScrollViewer viewer)
                ScrollToLatest(viewer);
        }
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Attach(Target);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Detach(Target);
        // The collection can change while we are unsubscribed. Preserve the pause only.
        ClearNewItems();
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnClick()
    {
        SetCurrentValue(IsFollowingProperty, true);
        base.OnClick();
    }

    private void Attach(ListBox? target)
    {
        if (target is null)
            return;

        // Eviction changes the selection's index. Scrolling back to it would immediately
        // undo a jump to the latest row. A local value or binding still takes precedence.
        _selectionScrollOverride = target.SetValue(
            SelectingItemsControl.AutoScrollToSelectedItemProperty,
            false,
            BindingPriority.Style
        );
        target.ItemsView.CollectionChanged += OnItemsChanged;
        target.LayoutUpdated += OnLayoutUpdated;
        target.PropertyChanged += OnTargetPropertyChanged;
        target.AddHandler(PointerPressedEvent, OnTargetPressed, RoutingStrategies.Tunnel);
        target.AddHandler(PointerWheelChangedEvent, OnScrollInput, RoutingStrategies.Bubble, handledEventsToo: true);
        target.AddHandler(ScrollGestureEvent, OnScrollInput, handledEventsToo: true);
        target.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        target.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);
        ChangeViewer(null, target.Scroll as ScrollViewer);
        if (IsFollowing && target.Scroll is ScrollViewer viewer)
            ScrollToLatest(viewer);
    }

    private void Detach(ListBox? target)
    {
        if (target is null)
            return;

        target.ItemsView.CollectionChanged -= OnItemsChanged;
        target.LayoutUpdated -= OnLayoutUpdated;
        target.PropertyChanged -= OnTargetPropertyChanged;
        target.RemoveHandler(PointerPressedEvent, OnTargetPressed);
        target.RemoveHandler(PointerWheelChangedEvent, OnScrollInput);
        target.RemoveHandler(ScrollGestureEvent, OnScrollInput);
        target.RemoveHandler(KeyDownEvent, OnKeyDown);
        target.RemoveHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);
        ChangeViewer(target.Scroll as ScrollViewer, null);
        _selectionScrollOverride?.Dispose();
        _selectionScrollOverride = null;
    }

    private void OnTargetPressed(object? sender, PointerPressedEventArgs e)
    {
        // Between layout and rendering a new batch, hit testing can return the viewport
        // background while the virtualized rows are being replaced.
        if (
            e.GetCurrentPoint(null).Properties.IsLeftButtonPressed
            && e.Source is Visual source
            && Target?.Scroll is ScrollViewer { Presenter: { } viewport } viewer
            && (source == viewport || viewport.IsVisualAncestorOf(source))
            && (viewer.ScrollBarMaximum.Y > 0 || source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
        )
            SetCurrentValue(IsFollowingProperty, false);
    }

    private void OnScrollFromContent(object? sender, RoutedEventArgs e)
    {
        // Only unhandled input reaches this handler. A nested viewer at its limit
        // passes the same event to the outer presenter without changing its source.
        _inputFromContent = e;
    }

    private void OnScrollInput(object? sender, RoutedEventArgs e)
    {
        bool fromContent = _inputFromContent == e;
        _inputFromContent = null;
        if (
            Target?.Scroll is not ScrollViewer viewer
            || e.Source is not Visual source
            || (!fromContent && source.FindAncestorOfType<ScrollViewer>(includeSelf: true) != viewer)
        )
            return;

        // The presenter has applied the input by the time it bubbles to the list.
        double delta = e switch
        {
            PointerWheelEventArgs wheel when wheel.KeyModifiers != KeyModifiers.Shift => -wheel.Delta.Y,
            ScrollGestureEventArgs gesture => gesture.Delta.Y,
            _ => 0,
        };
        if (delta > 0 && IsAtBottom(viewer))
            SetCurrentValue(IsFollowingProperty, true);
        else if (delta < 0 && !IsAtBottom(viewer))
            SetCurrentValue(IsFollowingProperty, false);
    }

    private void OnTargetPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // ItemsView reports a source replacement as Remove followed by Add, not Reset.
        if (e.Property == ItemsControl.ItemsSourceProperty)
            ClearNewItems();
        else if (e.Property == ListBox.ScrollProperty)
            ChangeViewer(e.OldValue as ScrollViewer, e.NewValue as ScrollViewer);
    }

    private void ChangeViewer(ScrollViewer? previous, ScrollViewer? current)
    {
        if (previous is not null)
        {
            previous.TemplateApplied -= OnViewerTemplateApplied;
            previous.PropertyChanged -= OnViewerPropertyChanged;
        }
        if (current is not null)
        {
            current.TemplateApplied += OnViewerTemplateApplied;
            current.PropertyChanged += OnViewerPropertyChanged;
        }

        ChangeScrollContent(previous?.Content as Control, current?.Content as Control);
        UpdateVerticalScrollBar(current);
    }

    private void OnViewerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentProperty)
            ChangeScrollContent(e.OldValue as Control, e.NewValue as Control);
    }

    private void ChangeScrollContent(Control? previous, Control? current)
    {
        _inputFromContent = null;
        previous?.RemoveHandler(PointerWheelChangedEvent, OnScrollFromContent);
        previous?.RemoveHandler(ScrollGestureEvent, OnScrollFromContent);
        current?.AddHandler(PointerWheelChangedEvent, OnScrollFromContent, RoutingStrategies.Bubble);
        current?.AddHandler(ScrollGestureEvent, OnScrollFromContent);
    }

    // ScrollBar.Scroll isn't routed, so follow the vertical bar across template changes.
    private void OnViewerTemplateApplied(object? sender, TemplateAppliedEventArgs e) =>
        UpdateVerticalScrollBar((ScrollViewer?)sender);

    private void UpdateVerticalScrollBar(ScrollViewer? viewer)
    {
        if (_verticalScrollBar is not null)
            _verticalScrollBar.Scroll -= OnVerticalScroll;
        _verticalScrollBar = viewer
            ?.GetTemplateDescendants()
            .OfType<ScrollBar>()
            .FirstOrDefault(bar => bar.Orientation == Orientation.Vertical);
        if (_verticalScrollBar is not null)
            _verticalScrollBar.Scroll += OnVerticalScroll;
    }

    private void OnVerticalScroll(object? sender, ScrollEventArgs e)
    {
        if (Target?.Scroll is ScrollViewer viewer && IsAtBottom(viewer))
            SetCurrentValue(IsFollowingProperty, true);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is TextBox)
            return;

        if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End)
            SetCurrentValue(IsFollowingProperty, e.Key == Key.End);
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Target is not { } target)
            return;

        // A scrollbar can move before the next layout raises ScrollChanged.
        // At this point the maximum still describes the list before the append.
        if (IsFollowing)
        {
            if (
                e.Action != NotifyCollectionChangedAction.Add
                || target.Scroll is not ScrollViewer scroll
                || IsAtBottom(scroll)
            )
                return;
            SetCurrentValue(IsFollowingProperty, false);
        }

        int count = target.ItemsView.Count;
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Reset:
                ClearNewItems();
                break;
            case NotifyCollectionChangedAction.Add
                when e.NewItems is { } added && e.NewStartingIndex + added.Count == count:
                _appendedCount += added.Count;
                break;
            case NotifyCollectionChangedAction.Remove when e.OldItems is { } removed:
                // Pending arrivals form the tail of the list. Only subtract the overlap
                // with the removed range, using both indices from before the removal.
                int firstPending = count + removed.Count - _appendedCount;
                int removedEnd = e.OldStartingIndex + removed.Count;
                _appendedCount -= Math.Clamp(removedEnd - firstPending, 0, removed.Count);
                break;
        }
    }

    private void ClearNewItems()
    {
        _appendedCount = 0;
        NewItemCount = 0;
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        // Collection changes precede layout. Publish once per batch, even when a rolling
        // buffer keeps the same extent and offset and no ScrollChanged event fires.
        if ((_appendedCount == 0 && NewItemCount == 0) || Target?.Scroll is not ScrollViewer viewer)
            return;

        if (IsAtBottom(viewer))
            _appendedCount = 0;
        NewItemCount = _appendedCount;
    }

    private static bool IsAtBottom(ScrollViewer viewer) =>
        viewer.Offset.Y >= viewer.ScrollBarMaximum.Y - BottomTolerance;

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (e.Source is not ScrollViewer viewer || viewer != Target?.Scroll)
            return;

        // An upward scroll can coincide with an append. Revealing the selection can
        // take us to the bottom, so only the input handlers resume following.
        if (e.ViewportDelta.Y == 0 && e.ExtentDelta.Y >= 0 && e.OffsetDelta.Y < 0)
            SetCurrentValue(IsFollowingProperty, false);

        if (IsFollowing && !IsAtBottom(viewer))
            ScrollToLatest(viewer);
    }

    private static void ScrollToLatest(ScrollViewer viewer)
    {
        // ScrollToEnd also resets the horizontal position.
        viewer.SetCurrentValue(ScrollViewer.OffsetProperty, viewer.Offset.WithY(viewer.ScrollBarMaximum.Y));
    }
}
