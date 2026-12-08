namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia.Markup.Xaml;
using global::Avalonia.Styling;

/// <summary>
/// The styles of all controls in this package. Add them to the application styles after the base theme:
/// <code>
/// &lt;Application.Styles&gt;
///     &lt;FluentTheme /&gt;
///     &lt;darp:DarpControls /&gt;
/// &lt;/Application.Styles&gt;
/// </code>
/// </summary>
public sealed class DarpControls : Styles
{
    /// <summary> Initializes a new instance of the <see cref="DarpControls"/> class. </summary>
    public DarpControls() => AvaloniaXamlLoader.Load(this);
}
