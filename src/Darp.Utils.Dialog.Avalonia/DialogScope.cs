namespace Darp.Utils.Dialog.Avalonia;

using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;

/// <summary>
/// Limits the backdrop and keyboard focus restrictions of <see cref="AvaloniaDialogService"/> to this content.
/// Keep controls such as the title bar outside the scope. Without a scope, dialogs cover the window content.
/// If pages overlap during navigation, the first dialog uses the most recently attached scope.
/// Nested dialogs share that scope until the last dialog closes. Detaching the scope closes its dialogs.
/// </summary>
public sealed class DialogScope : ContentControl
{
    private static readonly ConditionalWeakTable<TopLevel, List<DialogScope>> Scopes = new();
    private List<DialogScope>? _windowScopes;

    static DialogScope()
    {
        TemplateProperty.OverrideDefaultValue<DialogScope>(
            new FuncControlTemplate<DialogScope>(
                (_, names) =>
                    new VisualLayerManager
                    {
                        EnableOverlayLayer = true,
                        EnableAdornerLayer = false,
                        Child = new ContentPresenter
                        {
                            Name = "PART_ContentPresenter",
                            [~ContentProperty] = new TemplateBinding(ContentProperty),
                            [~ContentTemplateProperty] = new TemplateBinding(ContentTemplateProperty),
                            [~HorizontalContentAlignmentProperty] = new TemplateBinding(
                                HorizontalContentAlignmentProperty
                            ),
                            [~VerticalContentAlignmentProperty] = new TemplateBinding(VerticalContentAlignmentProperty),
                            [~PaddingProperty] = new TemplateBinding(PaddingProperty),
                        }.RegisterInNameScope(names),
                    }
            )
        );
    }

    internal static ContentControl GetRoot(TopLevel topLevel) =>
        Scopes.TryGetValue(topLevel, out List<DialogScope>? scopes) && scopes.Count > 0 ? scopes[^1] : topLevel;

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is { } topLevel)
        {
            _windowScopes = Scopes.GetOrCreateValue(topLevel);
            _windowScopes.Add(this);
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _windowScopes?.Remove(this);
        _windowScopes = null;
        base.OnDetachedFromVisualTree(e);
    }
}
