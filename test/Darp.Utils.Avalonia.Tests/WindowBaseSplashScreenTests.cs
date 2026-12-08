namespace Darp.Utils.Avalonia.Tests;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.Time.Testing;
using Shouldly;

public sealed class WindowBaseSplashScreenTests
{
    [AvaloniaFact]
    public void Show_ShouldOnlyShowSplashScreenInFirstLayout()
    {
        var splashScreen = new Border();
        TestWindow window = CreateWindow(splashScreen);

        window.Show();

        GetPresenter(window).IsVisible.ShouldBeFalse();
        TopLevel.GetTopLevel(splashScreen).ShouldBe(window);
        splashScreen.Bounds.Size.ShouldBe(window.ClientSize);
        window.Close();
    }

    [AvaloniaFact]
    public void Startup_ShouldShowContentBeneathSplashScreenAfterInitializationAndMinimumTime()
    {
        var splashScreen = new Border();
        var timeProvider = new FakeTimeProvider();
        TestWindow window = CreateWindow(splashScreen, timeProvider);
        window.MinimumSplashScreenTime = TimeSpan.FromSeconds(1);

        window.Show();
        RenderFrames(3);
        window.InitializeCount.ShouldBe(1);
        window.Initialization.SetResult();
        RenderFrames(3);
        ContentPresenter presenter = GetPresenter(window);
        presenter.IsVisible.ShouldBeFalse();
        bool? isCoveredWhenShown = null;
        presenter.PropertyChanged += (_, e) =>
        {
            if (e.Property == Visual.IsVisibleProperty && presenter.IsVisible)
                isCoveredWhenShown ??= TopLevel.GetTopLevel(splashScreen) is not null;
        };

        timeProvider.Advance(TimeSpan.FromSeconds(1));
        RenderFrames(3);

        isCoveredWhenShown.ShouldBe(true);
        TopLevel.GetTopLevel(splashScreen).ShouldBeNull();
        presenter.IsVisible.ShouldBeTrue();
        window.Close();
    }

    [AvaloniaFact]
    public void Show_WhenShownAgain_ShouldInitializeOnce()
    {
        TestWindow window = CreateWindow(new Border());

        window.Show();
        RenderFrames(3);
        window.Hide();
        window.Show();
        RenderFrames(3);

        window.InitializeCount.ShouldBe(1);
        window.Close();
    }

    [AvaloniaFact]
    public void Close_DuringInitialization_ShouldCancelAndReleaseSplashScreen()
    {
        var splashScreen = new Border();
        TestWindow window = CreateWindow(splashScreen);
        window.Show();
        RenderFrames(3);

        window.Close();
        Dispatcher.UIThread.RunJobs();

        window.CancellationToken.IsCancellationRequested.ShouldBeTrue();
        splashScreen.GetVisualParent().ShouldBeNull();
        var otherWindow = new Window { Content = splashScreen };
        otherWindow.Show();
        TopLevel.GetTopLevel(splashScreen).ShouldBe(otherWindow);
        otherWindow.Close();
    }

    [AvaloniaFact]
    public void Close_InOpened_ShouldNotInitialize()
    {
        TestWindow window = CreateWindow(new Border());
        window.Opened += (_, _) => window.Close();

        window.Show();
        RenderFrames(3);

        window.InitializeCount.ShouldBe(0);
    }

    [AvaloniaFact]
    public void Startup_WhenInitializationFails_ShouldShowContentBeforeReportingFailure()
    {
        TestWindow window = CreateWindow(new Border());
        window.Show();
        RenderFrames(3);

        var exception = new InvalidOperationException("Failed");
        window.Initialization.SetException(exception);
        Dispatcher.UIThread.RunJobs();

        window.Failure.ShouldBe(exception);
        window.WasContentVisibleOnFailure.ShouldBeTrue();
        window.Close();
    }

    [AvaloniaFact]
    public void Startup_WithoutSplashScreen_ShouldInitializeWithVisibleContent()
    {
        TestWindow window = CreateWindow(splashScreen: null);

        window.Show();
        RenderFrames(3);

        window.InitializeCount.ShouldBe(1);
        GetPresenter(window).IsVisible.ShouldBeTrue();
        window.Close();
    }

    [AvaloniaFact]
    public void Startup_WhenTemplateChanges_ShouldEndSplashScreen()
    {
        var splashScreen = new Border();
        TestWindow window = CreateWindow(splashScreen);
        window.Show();
        RenderFrames(3);
        IControlTemplate? template = window.Template;

        window.Template = null;
        window.Template = template;
        RenderFrames(3);

        TopLevel.GetTopLevel(splashScreen).ShouldBeNull();
        GetPresenter(window).IsVisible.ShouldBeTrue();
        window.InitializeCount.ShouldBe(1);
        window.Close();
    }

    [AvaloniaFact]
    public void Startup_WhenAdornerLayerIsCleared_ShouldShowContent()
    {
        var splashScreen = new Border();
        TestWindow window = CreateWindow(splashScreen);
        window.Show();
        RenderFrames(3);

        AdornerLayer.GetAdornerLayer(GetPresenter(window))!.Children.Clear();
        RenderFrames(1);

        TopLevel.GetTopLevel(splashScreen).ShouldBeNull();
        GetPresenter(window).IsVisible.ShouldBeTrue();
        window.Close();
    }

    [AvaloniaFact]
    public void Startup_ShouldKeepVisibilityOfStyles()
    {
        TestWindow window = CreateWindow(new Border());
        window.MinimumSplashScreenTime = TimeSpan.Zero;
        window.Styles.Add(
            new Style(x => x.OfType<ContentPresenter>().Name("PART_ContentPresenter"))
            {
                Setters = { new Setter(Visual.IsVisibleProperty, false) },
            }
        );
        window.Show();
        RenderFrames(3);

        window.Initialization.SetResult();
        RenderFrames(10);

        GetPresenter(window).IsVisible.ShouldBeFalse();
        window.Close();
    }

    private static TestWindow CreateWindow(object? splashScreen, TimeProvider? timeProvider = null) =>
        new()
        {
            Width = 400,
            Height = 300,
            Content = new TextBlock { Text = "Content" },
            SplashScreenContent = splashScreen,
            // Headless rendering does not advance animations
            SplashScreenFadeDuration = TimeSpan.Zero,
            TimeProvider = timeProvider ?? TimeProvider.System,
        };

    private static ContentPresenter GetPresenter(Window window) =>
        window.GetVisualDescendants().OfType<ContentPresenter>().First(x => x.Name == "PART_ContentPresenter");

    private static void RenderFrames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private sealed class TestViewModel : IViewModelBase;

    private sealed class TestWindow : WindowBase<TestViewModel>
    {
        public TaskCompletionSource Initialization { get; } = new();

        public int InitializeCount { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Exception? Failure { get; private set; }

        public bool WasContentVisibleOnFailure { get; private set; }

        protected override async ValueTask InitializeAsync(CancellationToken cancellationToken)
        {
            InitializeCount++;
            CancellationToken = cancellationToken;
            await Initialization.Task.WaitAsync(cancellationToken);
        }

        protected override void OnInitializationFailed(Exception exception)
        {
            Failure = exception;
            WasContentVisibleOnFailure = GetPresenter(this).IsVisible;
        }
    }
}
