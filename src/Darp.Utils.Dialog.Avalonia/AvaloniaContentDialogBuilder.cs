namespace Darp.Utils.Dialog.Avalonia;

using System.Runtime.CompilerServices;
using global::Avalonia;
using Darp.Utils.Dialog.Avalonia.DialogData;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using ContentDialog = Darp.Utils.Avalonia.Controls.ContentDialog;
using ContentDialogButtonClickEventArgs = Darp.Utils.Avalonia.Controls.ContentDialogButtonClickEventArgs;
using ControlButton = Darp.Utils.Avalonia.Controls.ContentDialogButton;
using ControlResult = Darp.Utils.Avalonia.Controls.ContentDialogResult;

/// <summary> The builder of a <see cref="ContentDialog"/> </summary>
/// <typeparam name="TContent"> The type of the content </typeparam>
internal sealed class AvaloniaContentDialogBuilder<TContent> : IContentDialogBuilder<TContent>
{
    private readonly TopLevel? _topLevel;
    private readonly List<IDisposable> _disposables = [];
    private CancellationTokenSource? _cancelTokenSource;
    private bool _isClosingOnEscape = true;

    public AvaloniaContentDialogBuilder(string title, TContent content, TopLevel? topLevel = null)
    {
        _topLevel = topLevel;
        Content = content;
        Dialog = new ContentDialog { Title = title, Content = content };
        Dialog.DataTemplates.Add(new DialogDataViewLocator());
        // Handled before the dialog sees it, so the dialog does not close
        Dialog.AddHandler(
            InputElement.KeyDownEvent,
            (_, args) =>
            {
                if (args.Key is Key.Escape && !_isClosingOnEscape)
                    args.Handled = true;
            },
            RoutingStrategies.Tunnel
        );
    }

    internal ContentDialog Dialog { get; }

    /// <inheritdoc />
    public string Title => Dialog.Title?.ToString() ?? "n/a";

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
        Dialog.DefaultButton = (ControlButton)defaultButton;
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetCloseButton(string text, Func<TContent, bool>? onClick = null)
    {
        EnsureNotShown();
        Dialog.CloseButtonText = text;
        if (onClick is not null)
            Dialog.CloseButtonClick += (_, args) => args.Cancel = !onClick(Content);
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetPrimaryButton(
        string text,
        IObservable<bool>? isEnabled = null,
        Func<TContent, CancellationToken, Task<bool>>? onClick = null
    )
    {
        EnsureNotShown();
        Dialog.PrimaryButtonText = text;
        ConfigureButton(
            ContentDialog.IsPrimaryButtonEnabledProperty,
            handler => Dialog.PrimaryButtonClick += handler,
            isEnabled,
            onClick
        );
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetSecondaryButton(
        string text,
        IObservable<bool>? isEnabled = null,
        Func<TContent, CancellationToken, Task<bool>>? onClick = null
    )
    {
        EnsureNotShown();
        Dialog.SecondaryButtonText = text;
        ConfigureButton(
            ContentDialog.IsSecondaryButtonEnabledProperty,
            handler => Dialog.SecondaryButtonClick += handler,
            isEnabled,
            onClick
        );
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetClosingOnEscape(bool isClosing)
    {
        _isClosingOnEscape = isClosing;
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
            Task<ControlResult> showing = Dialog.ShowAsync(_topLevel);
            // Registered once the dialog is shown, so a canceled token closes it right away
            using CancellationTokenRegistration registration = source.Token.Register(() =>
                RunOnDispatcher(Dialog.Hide)
            );
            ControlResult result = await showing.ConfigureAwait(true);
            return new ContentDialogResult<TContent>((ContentDialogResult)result, Content);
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

    // The button is disabled while its click handler runs, and whenever the caller disables it
    private void ConfigureButton(
        StyledProperty<bool> isEnabledProperty,
        Action<EventHandler<ContentDialogButtonClickEventArgs>> addClickHandler,
        IObservable<bool>? isEnabled,
        Func<TContent, CancellationToken, Task<bool>>? onClick
    )
    {
        var isEnabledByCaller = true;
        var isRunning = false;
        void Update() => Dialog.SetValue(isEnabledProperty, isEnabledByCaller && !isRunning);

        if (isEnabled is not null)
        {
            Subscribe(
                isEnabled,
                value =>
                {
                    isEnabledByCaller = value;
                    Update();
                }
            );
        }
        if (onClick is null)
            return;
        addClickHandler(
            async (_, args) =>
            {
                var deferral = args.GetDeferral();
                CancellationToken token = _cancelTokenSource?.Token ?? default;
                isRunning = true;
                Update();
                // The dialog stays open unless the callback returns true. A failing callback does not close it
                args.Cancel = true;
                try
                {
                    args.Cancel = !await onClick(Content, token).ConfigureAwait(true);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // The dialog was closed while the callback ran
                }
                finally
                {
                    isRunning = false;
                    Update();
                    deferral.Complete();
                }
            }
        );
    }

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
