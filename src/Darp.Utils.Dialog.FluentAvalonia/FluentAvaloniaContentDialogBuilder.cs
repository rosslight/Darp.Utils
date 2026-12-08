namespace Darp.Utils.Dialog.FluentAvalonia;

using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DialogData;
using global::FluentAvalonia.Core;
using ContentDialogButton = ContentDialogButton;
using FluentContentDialog = global::FluentAvalonia.UI.Controls.FAContentDialog;
using FluentContentDialogButton = global::FluentAvalonia.UI.Controls.FAContentDialogButton;

/// <summary> The builder based on the <see cref="FluentContentDialog"/> of FluentAvalonia </summary>
/// <typeparam name="TContent"> The type of the content </typeparam>
public sealed class FluentAvaloniaContentDialogBuilder<TContent> : IContentDialogBuilder<TContent>
{
    private readonly TopLevel? _topLevel;
    private readonly List<IDisposable> _disposables = [];

    internal FluentContentDialog Dialog { get; }

    private CancellationTokenSource? _cancelTokenSource;
    private bool _isClosingOnEscape = true;

    /// <inheritdoc />
    public string Title => Dialog.Title.ToString() ?? "n/a";

    /// <inheritdoc />
    public TContent Content { get; }

    /// <summary> Initialize a new <see cref="FluentAvaloniaContentDialogBuilder{TContent}"/> </summary>
    /// <param name="dialogService"> The dialogService which created the builder </param>
    /// <param name="title"> The title of the dialog </param>
    /// <param name="content"> The content of the dialog </param>
    /// <param name="topLevel"> An optional TopLevel to show the dialog on </param>
    public FluentAvaloniaContentDialogBuilder(
        AvaloniaDialogService dialogService,
        string title,
        TContent content,
        TopLevel? topLevel = null
    )
    {
        ArgumentNullException.ThrowIfNull(dialogService);
        _topLevel = topLevel;
        Dialog = new FluentContentDialog { Title = title, Content = content };
        Dialog.AddHandler(
            InputElement.KeyDownEvent,
            // ContentDialog will not register the escape key if we mark the event as handled
            (_, args) =>
            {
                if (args.Key == Key.Escape && !_isClosingOnEscape)
                    args.Handled = true;
            },
            RoutingStrategies.Tunnel
        );
        Dialog.Opened += (dialog, _) =>
        {
            IInputElement? firstOrDefault = dialog
                .GetLogicalDescendants()
                .OfType<IInputElement>()
                .FirstOrDefault(x => x.Focusable);
            firstOrDefault?.Focus();
        };
        Dialog.DataTemplates.Add(new DialogDataViewLocator());
        Content = content;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetTitle(IObservable<string> observable)
    {
        EnsureNotShown();
        Dialog[!FluentContentDialog.TitleProperty] = observable.ToBinding();
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetDefaultButton(ContentDialogButton defaultButton)
    {
        EnsureNotShown();
        Dialog.DefaultButton = (FluentContentDialogButton)defaultButton;
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetCloseButton(string text, Func<TContent, bool>? onClick = null)
    {
        EnsureNotShown();
        Dialog.CloseButtonText = text;

        if (onClick is not null)
        {
            Dialog.CloseButtonClick += (_, args) =>
            {
                var shouldClose = onClick(Content);
                args.Cancel = !shouldClose;
            };
        }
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
        BehaviorSubject<bool> notExecutingSubject = RegisterDisposable(new BehaviorSubject<bool>(true));
        var isButtonEnabled = true;
        if (isEnabled is not null)
        {
            IObservable<bool> buttonEnabled = isEnabled
                .CombineLatest(notExecutingSubject)
                .Select(x => x.First && x.Second)
                .Do(x => isButtonEnabled = x);
            Dialog[!FluentContentDialog.IsPrimaryButtonEnabledProperty] = buttonEnabled.ToBinding();
        }

        if (onClick is not null || isEnabled is not null)
        {
            Dialog.PrimaryButtonClick += async (_, args) =>
            {
                if (!isButtonEnabled)
                {
                    args.Cancel = true;
                    return;
                }
                if (onClick is null)
                    return;

                FADeferral? deferral = null;
                try
                {
                    notExecutingSubject.OnNext(false);
                    deferral = args.GetDeferral();
                    var shouldClose = await onClick(Content, _cancelTokenSource?.Token ?? default).ConfigureAwait(true);
                    args.Cancel = !shouldClose;
                }
                finally
                {
                    deferral?.Complete();
                    notExecutingSubject.OnNext(true);
                }
            };
        }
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
        BehaviorSubject<bool> notExecutingSubject = RegisterDisposable(new BehaviorSubject<bool>(true));
        var isButtonEnabled = true;
        if (isEnabled is not null)
        {
            IObservable<bool> buttonEnabled = isEnabled
                .CombineLatest(notExecutingSubject)
                .Select(x => x.First && x.Second)
                .Do(x => isButtonEnabled = x);
            Dialog[!FluentContentDialog.IsSecondaryButtonEnabledProperty] = buttonEnabled.ToBinding();
        }

        if (onClick is not null || isEnabled is not null)
        {
            Dialog.SecondaryButtonClick += async (_, args) =>
            {
                if (!isButtonEnabled)
                {
                    args.Cancel = true;
                    return;
                }
                if (onClick is null)
                    return;

                FADeferral? deferral = null;
                try
                {
                    notExecutingSubject.OnNext(false);
                    deferral = args.GetDeferral();
                    var shouldClose = await onClick(Content, _cancelTokenSource?.Token ?? default).ConfigureAwait(true);
                    args.Cancel = !shouldClose;
                }
                finally
                {
                    deferral?.Complete();
                    notExecutingSubject.OnNext(true);
                }
            };
        }
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> SetClosingOnEscape(bool isClosing)
    {
        _isClosingOnEscape = isClosing;
        return this;
    }

    /// <inheritdoc />
    public IContentDialogBuilder<TContent> AddClass(string className)
    {
        EnsureNotShown();
        Dialog.Classes.Add(className);
        return this;
    }

    /// <inheritdoc />
    public DialogAwaitable<TContent> ShowAsync(CancellationToken cancellationToken = default)
    {
#pragma warning disable CA2000 // Call System.IDisposable.Dispose on object before all references to it are out of scope
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
#pragma warning restore CA2000 // Ignored because it is not going out of scope, its saved in DialogAwaitable
        Task<ContentDialogResult<TContent>> task = ShowAsync(source);
        return new DialogAwaitable<TContent>(task, source);
    }

    private async Task<ContentDialogResult<TContent>> ShowAsync(CancellationTokenSource source)
    {
        EnsureNotShown();
        _cancelTokenSource = source;
        CancellationTokenRegistration? registration = null;
        try
        {
            Dispatcher dispatcher = _topLevel?.Dispatcher ?? Dispatcher.UIThread;
            registration = source.Token.Register(() => dispatcher.Invoke(() => Dialog.Hide()));
            ContentDialogResult result;
            if (dispatcher.CheckAccess())
                result = await ShowDialogAsync().ConfigureAwait(true);
            else
                result = await dispatcher.InvokeAsync(ShowDialogAsync).ConfigureAwait(true);

            return new ContentDialogResult<TContent>(result, Content);
        }
        finally
        {
            if (registration is not null)
                await registration.Value.DisposeAsync().ConfigureAwait(true);
            if (_cancelTokenSource is not null)
            {
                await _cancelTokenSource.CancelAsync().ConfigureAwait(true);
                _cancelTokenSource.Dispose();
            }
            DisposeDisposables();
        }

        async Task<ContentDialogResult> ShowDialogAsync() =>
            (ContentDialogResult)await Dialog.ShowAsync(_topLevel).ConfigureAwait(true);
    }

    private T RegisterDisposable<T>(T disposable)
        where T : IDisposable
    {
        _disposables.Add(disposable);
        return disposable;
    }

    private void DisposeDisposables()
    {
        foreach (IDisposable disposable in _disposables)
            disposable.Dispose();
        _disposables.Clear();
    }

    private void EnsureNotShown([CallerMemberName] string? operationName = null)
    {
        if (_cancelTokenSource is not null)
            throw new InvalidOperationException($"Cannot {operationName} because a dialog can only be shown once!");
    }
}
