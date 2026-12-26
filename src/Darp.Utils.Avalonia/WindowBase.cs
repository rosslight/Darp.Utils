namespace Darp.Utils.Avalonia;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

/// <summary> A base class which provides a typed <see cref="ViewModel"/> property for an <see cref="UserControl"/> </summary>
/// <typeparam name="TViewModel"> The type of the ViewModel </typeparam>
[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "Disposed when the startup ends"
)]
public abstract class WindowBase<TViewModel> : Window
    where TViewModel : IViewModelBase
{
    private (IControlTemplate Template, ContentPresenter? Presenter)? _applied;
    private SplashScreenHost? _splashScreen;
    private (ContentPresenter Presenter, IDisposable Override)? _hidden;
    private StartupPhase _phase;
    private CancellationTokenSource? _startupCancellation;
    private bool _isCanceling;
    private bool _isUpdatingSplashScreen;
    private bool _isSplashScreenOutdated;

    // The phases only go forward. Closing can happen in any of them
    private enum StartupPhase
    {
        Created,
        Started,
        ContentShown,
        Revealed,
        Closed,
    }

    /// <summary>
    /// Shown over the window until <see cref="InitializeAsync"/> completed and the content was drawn.
    /// Set it before the window is shown. Windows with a splash screen need a size that does not depend on the content.
    /// A new template of the window during the startup ends the splash screen.
    /// The content takes input from the last frame before the fade on, like after the fade.
    /// The splash screen is shown in the adorner layer next to the content. Without a visible one, the content is shown.
    /// A template that hides that layer while the splash screen is shown leaves the window empty until the content is shown
    /// </summary>
    public object? SplashScreenContent
    {
        get;
        set
        {
            field = value;
            UpdateSplashScreen();
        }
    }

    /// <summary>
    /// The minimum time the splash screen is shown before it fades.
    /// Zero by default, so the content is shown as soon as it was loaded.
    /// Set it if the splash screen of a window that loads fast should stay longer
    /// </summary>
    public TimeSpan MinimumSplashScreenTime { get; set; } = TimeSpan.Zero;

    /// <summary> The duration of the fade from the splash screen to the content. Zero shows the content without a fade </summary>
    public TimeSpan SplashScreenFadeDuration { get; set; } = TimeSpan.FromMilliseconds(120);

    /// <summary> The time provider of the splash screen timings </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <inheritdoc cref="StyledElement.DataContext" />
    public new object? DataContext
    {
        get => base.DataContext;
        private set => base.DataContext = value;
    }

    /// <summary> The viewModel of the control. Setting the viewModel sets the DataContext as well. </summary>
    /// <exception cref="InvalidOperationException"> Thrown if the DataContext is not set </exception>
    public virtual TViewModel ViewModel
    {
        get => AvaloniaHelpers.GetViewModel<TViewModel>(base.DataContext);
        [MemberNotNull(nameof(DataContext))]
        init => DataContext = value;
    }

    // The content presenter of the applied template, while that template is still the one of the window
    private ContentPresenter? CurrentPresenter =>
        _applied is { } applied
        && ReferenceEquals(Template, applied.Template)
        && this.IsVisualAncestorOf(applied.Presenter)
            ? applied.Presenter
            : null;

    /// <summary> Loads the data of the window once it was opened, while the splash screen is shown </summary>
    /// <param name="cancellationToken"> Canceled when the window closes </param>
    /// <returns> A task that completes when the data was loaded </returns>
    protected virtual ValueTask InitializeAsync(CancellationToken cancellationToken) =>
        base.DataContext is IAsyncInitializable viewModel ? viewModel.InitializeAsync(cancellationToken) : default;

    /// <summary>
    /// Handles a failed <see cref="InitializeAsync"/>. The content is shown before.
    /// Throws the exception on the dispatcher by default
    /// </summary>
    /// <param name="exception"> The exception of the initialization </param>
    protected virtual void OnInitializationFailed(Exception exception) => ExceptionDispatchInfo.Throw(exception);

    // The template is applied at the start of the first layout pass. Hiding its content presenter there
    // keeps the content out of the first layout, so the first frame only contains the splash screen
    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _applied = Template is { } template
            ? (template, e.NameScope.Find<ContentPresenter>("PART_ContentPresenter"))
            : null;
        OnTemplateChanged();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        // Neither a removed template nor the applied one set again is followed by OnApplyTemplate
        if (change.Property == TemplateProperty)
            OnTemplateChanged();
    }

    /// <inheritdoc />
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        // A window that is shown again keeps its content. Handlers of Opened may have closed the window already
        if (_phase is not StartupPhase.Created)
            return;
        // Bindings of the template may have changed whether the splash screen can cover the content
        UpdateSplashScreen();
        // Handlers of the splash screen content may have closed the window
#pragma warning disable CA1508 // The update runs handlers, which can change the phase
        if (_phase is not StartupPhase.Created)
            return;
#pragma warning restore CA1508
        Advance(StartupPhase.Started);
        _startupCancellation = new CancellationTokenSource();
        RunStartup(_startupCancellation);
    }

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        Advance(StartupPhase.Closed);
        if (_startupCancellation is { } cancellation)
        {
            _isCanceling = true;
            try
            {
                cancellation.Cancel();
            }
            catch (AggregateException exception)
            {
                // Thrown by callbacks of the token. Closing has to complete, e.g. for ShowDialog
                Dispatcher.UIThread.Post(() => ExceptionDispatchInfo.Throw(exception));
            }
            finally
            {
                _isCanceling = false;
            }
            // The startup ended inside Cancel and left the source to be disposed here
            if (_startupCancellation is null)
                cancellation.Dispose();
        }
        // Releases a splash screen of a startup that did not end, so its content can be shown elsewhere.
        // When a handler of the splash screen closed the window, that happens after the running update, so after Closed
        try
        {
            UpdateSplashScreen();
        }
#pragma warning disable CA1031 // Closing has to complete, e.g. for ShowDialog
        catch (Exception exception)
#pragma warning restore CA1031
        {
            Dispatcher.UIThread.Post(() => ExceptionDispatchInfo.Throw(exception));
        }
        base.OnClosed(e);
    }

    // Custom templates can have adorner layers in other places, e.g. in a side bar or in the content.
    // Only a visible layer next to the content covers it
    private static AdornerLayer? GetCoveringAdornerLayer(ContentPresenter? presenter) =>
        presenter is not null
        && AdornerLayer.GetAdornerLayer(presenter) is { } adornerLayer
        && IsVisibleInTopLevel(adornerLayer)
        && adornerLayer.GetVisualParent() is { } layerParent
        && layerParent.IsVisualAncestorOf(presenter)
            ? adornerLayer
            : null;

    // The top level itself is not visible before it is shown
    private static bool IsVisibleInTopLevel(Visual visual)
    {
        for (Visual? current = visual; current is not null and not TopLevel; current = current.GetVisualParent())
        {
            if (!current.IsVisible)
                return false;
        }
        return true;
    }

    private void Advance(StartupPhase phase)
    {
        if (phase > _phase)
            _phase = phase;
    }

    private void AdvanceSplashScreen(StartupPhase phase)
    {
        Advance(phase);
        UpdateSplashScreen();
    }

    // The phase of a running startup is not carried over to a new template
    private void OnTemplateChanged() =>
        AdvanceSplashScreen(_phase >= StartupPhase.Started ? StartupPhase.Revealed : _phase);

    // Exceptions of OnInitializationFailed go to the dispatcher, like for any other event handler
    private async void RunStartup(CancellationTokenSource cancellation)
    {
        CancellationToken token = cancellation.Token;
        try
        {
            await StartAsync(token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The window was closed
        }
        finally
        {
            _startupCancellation = null;
            // Cancel may still run other callbacks of the source, so it is disposed once Cancel returned
            if (!_isCanceling)
                cancellation.Dispose();
        }
    }

    private async Task StartAsync(CancellationToken cancellationToken)
    {
        if (_splashScreen is not null)
        {
            await WaitForRenderedFrameAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
        }
        var start = TimeProvider.GetTimestamp();
        try
        {
            await InitializeAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // The window decides how to handle a failed initialization
        catch (Exception exception)
#pragma warning restore CA1031
        {
            AdvanceSplashScreen(StartupPhase.Revealed);
            OnInitializationFailed(exception);
            return;
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (_splashScreen is null)
        {
            AdvanceSplashScreen(StartupPhase.Revealed);
            return;
        }
        TimeSpan remaining = MinimumSplashScreenTime - TimeProvider.GetElapsedTime(start);
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, TimeProvider, cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
        }

        // The content is laid out and drawn beneath the opaque splash screen, so revealing it does not freeze the window.
        // It is covered only for this frame, as covered content can already take focus and keys
        AdvanceSplashScreen(StartupPhase.ContentShown);
        await WaitForRenderedFrameAsync(cancellationToken).ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();
        if (_splashScreen is { } splashScreen && SplashScreenFadeDuration > TimeSpan.Zero)
        {
            await FadeOutAsync(splashScreen, cancellationToken).ConfigureAwait(true);
            // The animation completes when it is canceled or its target is detached.
            // Closing detaches the window before OnClosed cancels, which then removes the splash screen
            cancellationToken.ThrowIfCancellationRequested();
            if (PlatformImpl is null)
                return;
        }
        AdvanceSplashScreen(StartupPhase.Revealed);
    }

    // Changes of the tree can run handlers that change the splash screen again.
    // Those changes are applied after the current one instead of in the middle of it
    private void UpdateSplashScreen()
    {
        if (_isUpdatingSplashScreen)
        {
            _isSplashScreenOutdated = true;
            return;
        }
        _isUpdatingSplashScreen = true;
        try
        {
            do
            {
                _isSplashScreenOutdated = false;
                ApplySplashScreen();
            } while (_isSplashScreenOutdated);
        }
        finally
        {
            _isUpdatingSplashScreen = false;
        }
    }

    // Shown in the adorner layer next to the content until the content is revealed.
    // Not added once the startup began without it
    private void ApplySplashScreen()
    {
        var isShown =
            _phase < StartupPhase.Revealed
            && PlatformImpl is not null
            && !Design.IsDesignMode
            && SplashScreenContent is not null
            && (_phase is StartupPhase.Created || _splashScreen is not null);
        ContentPresenter? presenter = isShown ? CurrentPresenter : null;
        AdornerLayer? adornerLayer = GetCoveringAdornerLayer(presenter);
        // Hidden only while the splash screen covers it, also if a handler throws while the host changes
        try
        {
            ApplySplashScreenHost(adornerLayer);
        }
        finally
        {
            var isCovered = adornerLayer is not null && _splashScreen?.GetVisualParent() == adornerLayer;
            HideContentPresenter(isCovered && _phase < StartupPhase.ContentShown ? presenter : null);
        }
    }

    private void ApplySplashScreenHost(AdornerLayer? adornerLayer)
    {
        if (_splashScreen is { } oldSplashScreen && (adornerLayer is null || oldSplashScreen.Parent != adornerLayer))
        {
            // A control as content can only be shown by one host.
            // The host is kept until it was removed, so a throwing handler leaves it to the next update
            oldSplashScreen.IsRemoved = true;
            oldSplashScreen.Presenter.Content = null;
            (oldSplashScreen.Parent as AdornerLayer)?.Children.Remove(oldSplashScreen);
            _splashScreen = null;
        }
        if (adornerLayer is not null && _splashScreen is null)
        {
            var splashScreen = new SplashScreenHost();
            splashScreen.DetachedFromVisualTree += (_, _) => OnSplashScreenDetached(splashScreen);
            splashScreen.Bind(DataContextProperty, this.GetObservable(DataContextProperty));
            // The theme's opaque background, or the one of the window for themes without it
            splashScreen.Bind(BackgroundProperty, this.GetObservable(BackgroundProperty));
            splashScreen.Presenter.Bind(
                BackgroundProperty,
                this.GetResourceObservable("SolidBackgroundFillColorBaseBrush")
            );
            _splashScreen = splashScreen;
            adornerLayer.Children.Add(splashScreen);
        }
        if (_splashScreen is { } currentSplashScreen)
        {
            object? content = SplashScreenContent;
            if (!ReferenceEquals(currentSplashScreen.Presenter.Content, content))
                currentSplashScreen.Presenter.Content = content;
        }
    }

    // Removed from outside, e.g. by clearing the layer or changing the template. Once the startup began, that ends
    // the splash screen, before it is added again. The tree is still changing, so the update follows afterwards.
    // Closing removes the platform first
    private void OnSplashScreenDetached(SplashScreenHost splashScreen)
    {
        if (_splashScreen != splashScreen || splashScreen.IsRemoved || PlatformImpl is null)
            return;
        if (_phase >= StartupPhase.Started)
            Advance(StartupPhase.Revealed);
        Dispatcher.UIThread.Post(UpdateSplashScreen);
    }

    // Hidden with its own priority, so the visibility of the template or styles is kept
    private void HideContentPresenter(ContentPresenter? presenter)
    {
        if (presenter == _hidden?.Presenter)
            return;
        IDisposable? hiddenOverride = _hidden?.Override;
        _hidden = null;
        hiddenOverride?.Dispose();
        if (presenter is not null)
            _hidden = (presenter, presenter.SetValue(IsVisibleProperty, false, BindingPriority.Animation)!);
    }

    // Not hit-testable anymore, so the content takes the pointer during the fade
    private Task FadeOutAsync(SplashScreenHost splashScreen, CancellationToken cancellationToken)
    {
        splashScreen.IsHitTestVisible = false;
        var animation = new Animation
        {
            Duration = SplashScreenFadeDuration,
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(OpacityProperty, 1d) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(OpacityProperty, 0d) } },
            },
        };
        return animation.RunAsync(splashScreen, cancellationToken);
    }

    // The callback of the next frame runs before it is drawn, so the frame after it was drawn.
    // Best effort: the callbacks come from a clock shared by all windows, so a hidden window was not drawn
    private Task WaitForRenderedFrameAsync(CancellationToken cancellationToken)
    {
        var rendered = new TaskCompletionSource();
        RequestAnimationFrame(_ => RequestAnimationFrame(_ => rendered.TrySetResult()));
        return rendered.Task.WaitAsync(cancellationToken);
    }

    // The adorner layer places its children like a canvas. The splash screen covers all of it
    private sealed class SplashScreenHost : Border
    {
        public SplashScreenHost() => Child = Presenter;

        public ContentControl Presenter { get; } = new();

        /// <summary> Whether the window removes it, unlike a removal from outside </summary>
        public bool IsRemoved { get; set; }

        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);
            return new Size(
                double.IsInfinity(availableSize.Width) ? size.Width : availableSize.Width,
                double.IsInfinity(availableSize.Height) ? size.Height : availableSize.Height
            );
        }
    }
}
