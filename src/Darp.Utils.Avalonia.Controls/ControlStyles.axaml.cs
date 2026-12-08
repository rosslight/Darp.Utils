namespace Darp.Utils.Avalonia.Controls;

using global::Avalonia.Markup.Xaml;
using global::Avalonia.Styling;

/// <summary>
/// The styles of all controls in this package. Add them to the application styles after the base theme:
/// <code>
/// &lt;Application.Styles&gt;
///     &lt;Fluent2Theme /&gt;
///     &lt;darp:ControlStyles /&gt;
/// &lt;/Application.Styles&gt;
/// </code>
/// </summary>
public sealed class ControlStyles : Styles
{
    /// <summary> Initializes a new instance of the <see cref="ControlStyles"/> class. </summary>
    public ControlStyles() => AvaloniaXamlLoader.Load(this);
}
