namespace Darp.Utils.Dialog.Avalonia;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

/// <summary> Owns the dialogs in one overlay layer. Only the top dialog can receive focus. </summary>
internal sealed class ContentDialogHost
{
    private static readonly ConditionalWeakTable<TopLevel, ContentDialogHost> Hosts = new();

    private readonly OverlayLayer _overlayLayer;
    private readonly TopLevel _topLevel;
    private readonly ContentControl _root;
    private readonly List<Entry> _dialogs = [];
    private bool _isDetached;

    private ContentDialogHost(TopLevel topLevel)
    {
        _topLevel = topLevel;
        _root = DialogScope.GetRoot(topLevel);
        _root.ApplyTemplate();
        _overlayLayer =
            OverlayLayer.GetOverlayLayer((Visual?)_root.Presenter ?? _root)
            ?? throw new InvalidOperationException("The window has no overlay layer to show the dialog in");
        _overlayLayer.DetachedFromVisualTree += OnHostClosed;
        topLevel.Closed += OnHostClosed;
        topLevel.AddHandler(InputElement.GettingFocusEvent, OnGettingFocus, handledEventsToo: true);
    }

    private ContentDialog? ActiveDialog => _dialogs.Count > 0 ? _dialogs[^1].Dialog : null;

    public static ContentDialogHost GetOrCreate(TopLevel? topLevel)
    {
        topLevel ??= Application.Current?.ApplicationLifetime switch
        {
            IClassicDesktopStyleApplicationLifetime desktop => desktop.Windows.FirstOrDefault(x => x.IsActive)
                ?? desktop.MainWindow,
            ISingleViewApplicationLifetime singleView => TopLevel.GetTopLevel(singleView.MainView),
            _ => null,
        };
        if (topLevel is null)
            throw new InvalidOperationException("There is no window to show the dialog over");
        return Hosts.GetValue(topLevel, static window => new ContentDialogHost(window));
    }

    public Task<ContentDialogResult> ShowAsync(ContentDialog dialog)
    {
        var entry = new Entry(dialog, _topLevel.FocusManager?.GetFocusedElement());
        _dialogs.Add(entry);
        dialog.Loaded += OnDialogLoaded;
        dialog.PropertyChanged += OnDialogPropertyChanged;
        _overlayLayer.Children.Add(dialog);
        return entry.Completion.Task;
    }

    public void Close(ContentDialog dialog, ContentDialogResult result)
    {
        int index = _dialogs.FindIndex(entry => entry.Dialog == dialog);
        Entry entry = _dialogs[index];
        bool restore =
            !_isDetached
            && dialog == ActiveDialog
            && (dialog.IsKeyboardFocusWithin || _topLevel.FocusManager?.GetFocusedElement() is null);
        _dialogs.RemoveAt(index);
        // If a lower dialog closes first, the one above inherits its return target.
        if (index < _dialogs.Count)
        {
            Entry above = _dialogs[index];
            if (above.PreviousFocus is not Visual previous || Contains(dialog, previous))
                above.PreviousFocus = entry.PreviousFocus;
        }

        dialog.Loaded -= OnDialogLoaded;
        dialog.PropertyChanged -= OnDialogPropertyChanged;
        _overlayLayer.Children.Remove(dialog);
        if (_dialogs.Count == 0 && !_isDetached)
            Detach();

        if (restore && entry.PreviousFocus?.Focus() != true)
            ActiveDialog?.GetInitialFocus().Focus();
        entry.Completion.SetResult(result);
    }

    private void OnHostClosed(object? sender, EventArgs e)
    {
        // Completing a dialog can synchronously open another one. It needs a fresh host.
        Detach();
        foreach (Entry entry in _dialogs.ToArray())
            entry.Dialog.Close(ContentDialogResult.None);
    }

    private void Detach()
    {
        _isDetached = true;
        Hosts.Remove(_topLevel);
        _overlayLayer.DetachedFromVisualTree -= OnHostClosed;
        _topLevel.Closed -= OnHostClosed;
        _topLevel.RemoveHandler(InputElement.GettingFocusEvent, OnGettingFocus);
    }

    private void OnDialogLoaded(object? sender, RoutedEventArgs e)
    {
        if (sender is ContentDialog dialog && dialog == ActiveDialog)
            dialog.GetInitialFocus().Focus();
    }

    private void OnDialogPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != InputElement.IsKeyboardFocusWithinProperty || sender != ActiveDialog || e.GetNewValue<bool>())
            return;

        // A detached child cannot bubble LostFocus. Avalonia still reports the old focus here.
        // Leave deliberate focus changes, including activation of another window, alone.
        if (_topLevel.FocusManager?.GetFocusedElement() is InputElement previous && !CanFocus(previous))
            _topLevel.Dispatcher.Post(RestoreFocusIfMissing);
    }

    private static bool CanFocus(InputElement element) =>
        element is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true }
        && element.IsAttachedToVisualTree();

    private void RestoreFocusIfMissing()
    {
        if (_topLevel is not Window { IsActive: false } && _topLevel.FocusManager?.GetFocusedElement() is null)
            ActiveDialog?.Focus();
    }

    private void OnGettingFocus(object? sender, FocusChangingEventArgs e)
    {
        if (ActiveDialog is not { } dialog || e.NewFocusedElement is not Visual target)
            return;

        // Keep the current tab stop, or enter the dialog if focus was outside its scope.
        if (target == dialog && e.NavigationMethod == NavigationMethod.Pointer)
        {
            if (dialog.IsKeyboardFocusWithin)
                e.TryCancel();
            else
                e.TrySetNewFocusedElement(dialog.GetInitialFocus());
        }
        else if (IsBlocked(target, dialog))
        {
            // Tab from a free header or an empty focus slot can land on the page behind the dialog.
            if (
                e.NavigationMethod != NavigationMethod.Tab
                || !e.TrySetNewFocusedElement(dialog.FindTabStop(e.KeyModifiers) ?? dialog)
            )
                e.TryCancel();
        }
    }

    private bool IsBlocked(Visual target, ContentDialog active)
    {
        if (target.FindAncestorOfType<ContentDialog>(includeSelf: true) is { } dialog)
            return dialog != active;

        // The overlay and popup layers are siblings of the content presenter.
        return _root.Presenter is { } presenter && Contains(presenter, target);
    }

    private static bool Contains(Visual root, Visual target) => root == target || root.IsVisualAncestorOf(target);

    private sealed class Entry(ContentDialog dialog, IInputElement? previousFocus)
    {
        public ContentDialog Dialog { get; } = dialog;
        public IInputElement? PreviousFocus { get; set; } = previousFocus;
        public TaskCompletionSource<ContentDialogResult> Completion { get; } = new();
    }
}
