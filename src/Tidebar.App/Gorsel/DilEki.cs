using System.Windows.Markup;

namespace Tidebar.App.Gorsel;

/// <summary>XAML'de çevrilen metin: <c>Text="{g:Dil 'Genel'}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class DilExtension(string metin) : MarkupExtension
{
    [ConstructorArgument("metin")] public string Metin { get; set; } = metin;
    public string? Baglam { get; set; }
    public override object ProvideValue(IServiceProvider s) => Dil.C(Metin, Baglam);
}
