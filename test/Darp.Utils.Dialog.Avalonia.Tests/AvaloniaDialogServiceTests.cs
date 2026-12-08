namespace Darp.Utils.Dialog.Avalonia.Tests;

using System.ComponentModel.DataAnnotations;
using System.Reactive.Subjects;
using global::Avalonia;
using Darp.Utils.Dialog.DialogData;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using ControlButton = Darp.Utils.Avalonia.Controls.ContentDialogButton;

public sealed class AvaloniaDialogServiceTests
{
    [Fact]
    public void UsingDI_AddDialogService_ShouldNotThrow()
    {
        ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IDialogService, AvaloniaDialogService>()
            .BuildServiceProvider();

        Should.NotThrow(() => provider.GetRequiredService<IDialogService>());
    }

    [AvaloniaFact]
    public void Initialize_ShouldSetProperties()
    {
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42);

        builder.Title.ShouldBe("Title");
        builder.Content.ShouldBe(42);
        builder.Dialog.Content.ShouldBe(42);
    }

    [AvaloniaTheory]
    [InlineData(ContentDialogButton.None, ControlButton.None)]
    [InlineData(ContentDialogButton.Primary, ControlButton.Primary)]
    [InlineData(ContentDialogButton.Secondary, ControlButton.Secondary)]
    [InlineData(ContentDialogButton.Close, ControlButton.Close)]
    public void SetDefaultButton_ShouldSetSameButtonOnDialog(ContentDialogButton button, ControlButton expected)
    {
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42);

        builder.SetDefaultButton(button).ShouldBeSameAs(builder);

        builder.Dialog.DefaultButton.ShouldBe(expected);
    }

    [AvaloniaFact]
    public void SetButtons_ShouldSetTexts()
    {
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42);

        builder.SetPrimaryButton("Primary").SetSecondaryButton("Secondary").SetCloseButton("Close");

        builder.Dialog.PrimaryButtonText.ShouldBe("Primary");
        builder.Dialog.SecondaryButtonText.ShouldBe("Secondary");
        builder.Dialog.CloseButtonText.ShouldBe("Close");
    }

    [AvaloniaFact]
    public async Task SetButtons_IsEnabled_ShouldEnableButtons()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        var isPrimaryEnabled = new BehaviorSubject<bool>(false);
        var isSecondaryEnabled = new BehaviorSubject<bool>(true);
        var clicks = 0;
        builder
            .SetPrimaryButton("Primary", isPrimaryEnabled, (_, _) => Task.FromResult(++clicks > 1))
            .SetSecondaryButton("Secondary", isSecondaryEnabled);
        DialogAwaitable<int> dialog = Show(builder);
        Button primary = GetButton(builder, "PART_PrimaryButton");
        Button secondary = GetButton(builder, "PART_SecondaryButton");

        primary.IsEffectivelyEnabled.ShouldBeFalse();
        secondary.IsEffectivelyEnabled.ShouldBeTrue();
        Click(window, primary);
        clicks.ShouldBe(0);
        isPrimaryEnabled.OnNext(true);
        isSecondaryEnabled.OnNext(false);
        primary.IsEffectivelyEnabled.ShouldBeTrue();
        secondary.IsEffectivelyEnabled.ShouldBeFalse();
        Click(window, primary);
        clicks.ShouldBe(1);
        dialog.IsClosed.ShouldBeFalse();
        dialog.Dispose();
        await dialog;
    }

    [AvaloniaFact]
    public async Task SetButtons_IsEnabledFromOtherThread_ShouldApplyLatestValue()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        var isEnabled = new Subject<bool>();
        builder.SetPrimaryButton("Primary", isEnabled);
        DialogAwaitable<int> dialog = Show(builder);

        await Task.Run(() => isEnabled.OnNext(false));
        isEnabled.OnNext(true);
        Dispatcher.UIThread.RunJobs();

        GetButton(builder, "PART_PrimaryButton").IsEffectivelyEnabled.ShouldBeTrue();
        dialog.Dispose();
        await dialog;
    }

    [AvaloniaFact]
    public void SetTitle_ShouldFollowObservable()
    {
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42);
        var title = new BehaviorSubject<string>("First");

        builder.SetTitle(title);
        title.OnNext("Second");

        builder.Title.ShouldBe("Second");
    }

    [AvaloniaTheory]
    [InlineData("PART_PrimaryButton", ContentDialogResult.Primary)]
    [InlineData("PART_SecondaryButton", ContentDialogResult.Secondary)]
    [InlineData("PART_CloseButton", ContentDialogResult.None)]
    public async Task ButtonClick_ShouldCallHandlerAndCloseWithResult(string buttonName, ContentDialogResult expected)
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        var received = new List<int>();
        builder
            .SetPrimaryButton("Primary", onClick: (content, _) => Return(received, content))
            .SetSecondaryButton("Secondary", onClick: (content, _) => Return(received, content))
            .SetCloseButton(
                "Close",
                content =>
                {
                    received.Add(content);
                    return true;
                }
            );

        DialogAwaitable<int> dialog = Show(builder);
        Click(window, GetButton(builder, buttonName));
        ContentDialogResult<int> result = await dialog;

        received.ShouldBe([42]);
        result.Result.ShouldBe(expected);
        result.Content.ShouldBe(42);
    }

    [AvaloniaFact]
    public async Task PrimaryButtonClick_ShouldDisableButtonWhileRunningAndStayOpenWhenFalse()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        var completion = new TaskCompletionSource<bool>();
        builder.SetPrimaryButton("Primary", onClick: (_, _) => completion.Task);
        DialogAwaitable<int> dialog = Show(builder);

        Click(window, GetButton(builder, "PART_PrimaryButton"));
        builder.Dialog.IsPrimaryButtonEnabled.ShouldBeFalse();
        completion.SetResult(false);
        Dispatcher.UIThread.RunJobs();

        builder.Dialog.IsPrimaryButtonEnabled.ShouldBeTrue();
        dialog.IsClosed.ShouldBeFalse();
        dialog.Dispose();
        (await dialog).Result.ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task PrimaryButtonClick_ThrowingHandler_ShouldKeepDialogOpen()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        var completion = new TaskCompletionSource<bool>();
        builder.SetPrimaryButton("Primary", onClick: (_, _) => completion.Task);
        DialogAwaitable<int> dialog = Show(builder);
        Click(window, GetButton(builder, "PART_PrimaryButton"));

        completion.SetException(new InvalidOperationException("Failed"));
        Should.Throw<InvalidOperationException>(() => Dispatcher.UIThread.RunJobs());
        Dispatcher.UIThread.RunJobs();

        dialog.IsClosed.ShouldBeFalse();
        builder.Dialog.IsPrimaryButtonEnabled.ShouldBeTrue();
        dialog.Dispose();
        (await dialog).Result.ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task PrimaryButtonClick_CanceledByClosingDialog_ShouldCloseWithoutError()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        builder.SetPrimaryButton(
            "Primary",
            onClick: async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return true;
            }
        );
        DialogAwaitable<int> dialog = Show(builder);
        Click(window, GetButton(builder, "PART_PrimaryButton"));

        dialog.Dispose();
        ContentDialogResult<int> result = await dialog;
        Dispatcher.UIThread.RunJobs();

        result.Result.ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task CloseButtonClick_WhilePrimaryCallbackRuns_ShouldCancelCallback()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        CancellationToken callbackToken = default;
        builder
            .SetPrimaryButton(
                "Primary",
                onClick: async (_, token) =>
                {
                    callbackToken = token;
                    await Task.Delay(Timeout.Infinite, token);
                    return true;
                }
            )
            .SetCloseButton("Close");
        DialogAwaitable<int> dialog = Show(builder);

        Click(window, GetButton(builder, "PART_PrimaryButton"));
        Click(window, GetButton(builder, "PART_CloseButton"));
        ContentDialogResult<int> result = await dialog;
        Dispatcher.UIThread.RunJobs();

        result.Result.ShouldBe(ContentDialogResult.None);
        callbackToken.IsCancellationRequested.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task SetClosingOnEscape_False_ShouldKeepDialogOpenOnEscape()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        builder.SetCloseButton("Close").SetClosingOnEscape(false);
        DialogAwaitable<int> dialog = Show(builder);

        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Dispatcher.UIThread.RunJobs();

        dialog.IsClosed.ShouldBeFalse();
        dialog.Dispose();
        await dialog;
    }

    [AvaloniaFact]
    public async Task ShowAsync_DisposeAwaitable_ShouldCloseDialog()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);

        DialogAwaitable<int> dialog = Show(builder);
        dialog.Dispose();
        ContentDialogResult<int> result = await dialog;

        result.Result.ShouldBe(ContentDialogResult.None);
        result.Content.ShouldBe(42);
        builder.Dialog.GetVisualParent().ShouldBeNull();
    }

    [AvaloniaFact]
    public async Task ShowAsync_CanceledToken_ShouldCloseRightAway()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);

        ContentDialogResult<int> result = await builder.ShowAsync(new CancellationToken(canceled: true));

        result.Result.ShouldBe(ContentDialogResult.None);
        builder.Dialog.GetVisualParent().ShouldBeNull();
    }

    [AvaloniaFact]
    public void ShowAsync_Twice_ShouldThrow()
    {
        Window window = CreateWindow();
        var builder = new AvaloniaContentDialogBuilder<int>("Title", 42, window);
        using DialogAwaitable<int> dialog = Show(builder);

        Should.Throw<InvalidOperationException>(() => builder.ShowAsync());
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MessageBoxDialog_ShouldShowMessage(bool isSelectable)
    {
        Window window = CreateWindow();
        IDialogService service = new AvaloniaDialogService(_ => window).WithDialogRoot<Window>();
        var builder =
            (AvaloniaContentDialogBuilder<MessageBoxViewModel>)
                service.CreateMessageBoxDialog("Title", "Message", isSelectable);

        DialogAwaitable<MessageBoxViewModel> dialog = Show(builder);
        TextBlock message = builder
            .Dialog.GetVisualDescendants()
            .OfType<TextBlock>()
            .Single(x => x.IsEffectivelyVisible && x.Text == "Message");

        (message is SelectableTextBlock).ShouldBe(isSelectable);
        // Selectable text can be focused and comes first
        (isSelectable ? (InputElement)message : GetButton(builder, "PART_PrimaryButton")).IsFocused.ShouldBeTrue();
        dialog.Dispose();
        await dialog;
    }

    [AvaloniaFact]
    public async Task InputDialog_ShouldShowOnlyCallerErrors_OnceInputWasEdited()
    {
        Window window = CreateWindow();
        IDialogService service = new AvaloniaDialogService(_ => window).WithDialogRoot<Window>();
        var builder =
            (AvaloniaContentDialogBuilder<InputDialogViewModel>)
                service
                    .CreateInputDialog("Title", "Message")
                    .ConfigureInput(
                        "watermark",
                        isPassword: false,
                        input =>
                            input switch
                            {
                                null or "" => new ValidationResult("Enter a name"),
                                "reserved" => new ValidationResult("The name is reserved"),
                                _ => ValidationResult.Success,
                            }
                    );

        DialogAwaitable<InputDialogViewModel> dialog = Show(builder);
        TextBox inputBox = builder.Dialog.GetVisualDescendants().OfType<TextBox>().Single(x => x.Name == "InputBox");
        var states = new List<string> { GetState() };
        foreach (var text in (string[])["reserved", "", "valid", "reserved"])
        {
            inputBox.Text = text;
            states.Add(GetState());
        }

        inputBox.IsFocused.ShouldBeTrue();
        states.ShouldBe([
            "[] disabled",
            "[The name is reserved] disabled",
            "[Enter a name] disabled",
            "[] enabled",
            "[The name is reserved] disabled",
        ]);
        dialog.Dispose();
        await dialog;

        string GetState()
        {
            Dispatcher.UIThread.RunJobs();
            IEnumerable<object> errors = DataValidationErrors.GetErrors(inputBox) ?? [];
            var primaryButton = builder.Dialog.IsPrimaryButtonEnabled ? "enabled" : "disabled";
            return $"[{string.Join(", ", errors)}] {primaryButton}";
        }
    }

    [AvaloniaFact]
    public async Task UsernamePasswordDialog_ShouldFocusInputOfEachStep()
    {
        Window window = CreateWindow();
        IDialogService service = new AvaloniaDialogService(_ => window).WithDialogRoot<Window>();
        var builder =
            (AvaloniaContentDialogBuilder<UsernamePasswordViewModel>)
                service
                    .CreateUsernamePasswordDialog("Sign in")
                    .ConfigurePasswordStep("Enter password", checkHandler: (_, _, _) => Task.FromResult(true));

        DialogAwaitable<UsernamePasswordViewModel> dialog = Show(builder);
        TextBox GetTextBox(string name) =>
            builder.Dialog.GetVisualDescendants().OfType<TextBox>().Single(x => x.Name == name);

        GetTextBox("UsernameTextBox").IsFocused.ShouldBeTrue();
        builder.Content.Username = "user";
        Dispatcher.UIThread.RunJobs();
        Click(window, GetButton(builder, "PART_PrimaryButton"));
        Dispatcher.UIThread.RunJobs();
        builder.Content.Step.ShouldBe(UsernamePasswordStep.RequestPassword);
        GetTextBox("PasswordTextBox").IsFocused.ShouldBeTrue();
        dialog.Dispose();
        await dialog;
    }

    private static Task<bool> Return(List<int> received, int content)
    {
        received.Add(content);
        return Task.FromResult(true);
    }

    private static Window CreateWindow()
    {
        var window = new Window { Width = 800, Height = 600 };
        window.Show();
        return window;
    }

    private static DialogAwaitable<T> Show<T>(AvaloniaContentDialogBuilder<T> builder)
    {
        DialogAwaitable<T> dialog = builder.ShowAsync();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return dialog;
    }

    private static Button GetButton<T>(AvaloniaContentDialogBuilder<T> builder, string name) =>
        builder.Dialog.GetVisualDescendants().OfType<Button>().Single(x => x.Name == name);

    private static void Click(Window window, Visual target)
    {
        Point center = new Rect(target.Bounds.Size)
            .TransformToAABB(target.TransformToVisual(window).ShouldNotBeNull())
            .Center;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
