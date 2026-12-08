using System.Runtime.CompilerServices;
using Avalonia.Metadata;

// One XML namespace for all controls, so moving a control between assemblies does not break XAML that uses it
[assembly: XmlnsDefinition("https://github.com/rosslight/Darp.Utils", "Darp.Utils.Avalonia.Controls")]
[assembly: XmlnsPrefix("https://github.com/rosslight/Darp.Utils", "darp")]

[assembly: InternalsVisibleTo("Darp.Utils.Avalonia.Controls.Tests")]
