namespace Darp.Utils.Dialog.Avalonia;

using System.Runtime.CompilerServices;
using global::Avalonia.Controls;
using global::Avalonia.Threading;

/// <summary> The builder of a <see cref="ContentDialog"/> </summary>
/// <typeparam name="TContent"> The type of the content </typeparam>
internal sealed class AvaloniaContentDialogBuilder<TContent> : IContentDialogBuilder<TContent>
{
    private readonly TopLevel? _topLevel;
    private readonly List<IDisposable> _disposables = [];
    private readonly Dictionary<ContentDialogButton, Func<CancellationToken, Task<bool>>> _onClick = [];
    private readonly HashSet<ContentDialogButton> _disabledByCaller = [];
    private readonly HashSet<ContentDialogButton> _running = [];
    private CancellationTokenSource? _cancelTokenSource;

    public AvaloniaContentDialogBuilder(string title, TContent content, TopLevel? topLevel = null)
    {
        _topLevel = topLevel;
        Content = content;
        Dialog = new ContentDialog { Title = title, DialogContent = content };
        Dialog.ButtonClick += OnButtonClick;
    }

    internal ContentDialog Dialog { get; }

    /// <inheritdoc />
    public string Title => Dialog.Title ?? "n/a";

    /// <inheritdoc />
    public TContent Content { get; }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetTitle(IObservable<string> observable)
    {
        EnsureNotShown();
        Subscribe(observable, title => Dialog.Title = title);
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetDefaultButton(ContentDialogButton defaultButton)
    {
        EnsureNotShown();
        Dialog.DefaultButton = defaultButton;
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetCloseButton(string text, Func<TContent, bool>? onClick = null)
    {
        EnsureNotShown();
        Dialog.SetButtonText(ContentDialogButton.Close, text);
        if (onClick is not null)
            _onClick[ContentDialogButton.Close] = _ => Task.FromResult(onClick(Content));
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetPrimaryButton(
        string text,
        IObservable<bool>? isEnabled = null,
        Func<TContent, CancellationToken, Task<bool>>? onClick = null
    ) => SetButton(ContentDialogButton.Primary, text, isEnabled, onClick);

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetSecondaryButton(
        string text,
        IObservable<bool>? isEnabled = null,
        Func<TContent, CancellationToken, Task<bool>>? onClick = null
    ) => SetButton(ContentDialogButton.Secondary, text, isEnabled, onClick);

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetClosingOnEscape(bool isClosing)
    {
        Dialog.IsClosingOnEscape = isClosing;
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> AddClass(string className)
    {
        EnsureNotShown();
        // On the box, so that only this class selects it and not e.g. a class of the window
        Dialog.DialogBox.Classes.Add(className);
        return this;
    }

    /// <inheritdoc />
    public DialogAwaitable<TContent> ShowAsync(CancellationToken cancellationToken = default)
    {
        EnsureNotShown();
#pragma warning disable CA2000 // The source is disposed by the dialog task, which the awaitable owns
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
#pragma warning restore CA2000
        _cancelTokenSource = source;
        return new DialogAwaitable<TContent>(ShowAsync(source), source);
    }

    private async Task<ContentDialogResult<TContent>> ShowAsync(CancellationTokenSource source)
    {
        if (!Dialog.Dispatcher.CheckAccess())
            return await Dialog.Dispatcher.InvokeAsync(() => ShowAsync(source)).ConfigureAwait(false);
        try
        {
            Task<ContentDialogResult> showing = Dialog.ShowAsync(_topLevel);
            // Registered once the dialog is shown, so a canceled token closes it right away
            using CancellationTokenRegistration registration = source.Token.Register(() =>
                RunOnDispatcher(() => Dialog.Close(ContentDialogResult.None))
            );
            ContentDialogResult result = await showing.ConfigureAwait(true);
            return new ContentDialogResult<TContent>(result, Content);
        }
        finally
        {
            // Callers listen to the token, so they can throw
            try
            {
                await source.CancelAsync().ConfigureAwait(true);
            }
            finally
            {
                source.Dispose();
                foreach (IDisposable disposable in _disposables)
                    disposable.Dispose();
                _disposables.Clear();
            }
        }
    }

    private AvaloniaContentDialogBuilder<TContent> SetButton(
        ContentDialogButton button,
        string text,
        IObservable<bool>? isEnabled,
        Func<TContent, CancellationToken, Task<bool>>? onClick
    )
    {
        EnsureNotShown();
        Dialog.SetButtonText(button, text);
        if (isEnabled is not null)
        {
            Subscribe(
                isEnabled,
                value =>
                {
                    if (value)
                        _disabledByCaller.Remove(button);
                    else
                        _disabledByCaller.Add(button);
                    UpdateIsEnabled(button);
                }
            );
        }
        if (onClick is not null)
            _onClick[button] = token => onClick(Content, token);
        return this;
    }

    // The dialog closes once the callback returns true. Its button is disabled while it runs.
    // The close button still works then, which cancels the token of the callback
    private async void OnButtonClick(ContentDialogButton button)
    {
        ContentDialogResult result = button switch
        {
            ContentDialogButton.Primary => ContentDialogResult.Primary,
            ContentDialogButton.Secondary => ContentDialogResult.Secondary,
            _ => ContentDialogResult.None,
        };
        if (!_onClick.TryGetValue(button, out Func<CancellationToken, Task<bool>>? onClick))
        {
            Dialog.Close(result);
            return;
        }
        CancellationToken token = _cancelTokenSource?.Token ?? default;
        _running.Add(button);
        UpdateIsEnabled(button);
        try
        {
            if (await onClick(token).ConfigureAwait(true))
                Dialog.Close(result);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The dialog was closed while the callback ran
        }
        finally
        {
            _running.Remove(button);
            UpdateIsEnabled(button);
        }
    }

    private void UpdateIsEnabled(ContentDialogButton button) =>
        Dialog.GetButton(button)?.IsEnabled = !_disabledByCaller.Contains(button) && !_running.Contains(button);

    // Values from other threads are applied later on the dispatcher. Each update applies the latest value,
    // so a value queued from another thread cannot overwrite a newer one
    private void Subscribe<T>(IObservable<T> observable, Action<T> onNext)
    {
        var gate = new Lock();
        T latest = default!;
        void Apply()
        {
            T value;
            lock (gate)
                value = latest;
            onNext(value);
        }
        _disposables.Add(
            observable.Subscribe(
                new ActionObserver<T>(value =>
                {
                    lock (gate)
                        latest = value;
                    RunOnDispatcher(Apply);
                })
            )
        );
    }

    private void RunOnDispatcher(Action action)
    {
        if (Dialog.Dispatcher.CheckAccess())
            action();
        else
            Dialog.Dispatcher.Post(action);
    }

    private void EnsureNotShown([CallerMemberName] string? operationName = null)
    {
        if (_cancelTokenSource is not null)
            throw new InvalidOperationException($"Cannot {operationName} because a dialog can only be shown once!");
    }

    private sealed class ActionObserver<T>(Action<T> onNext) : IObserver<T>
    {
        public void OnNext(T value) => onNext(value);

        public void OnError(Exception error) { }

        public void OnCompleted() { }
    }
}
