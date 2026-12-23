using System.Globalization;
using System.Windows.Data;

namespace Tidebar.App.Gorsel;

/// <summary>Simgenin dolu biçimi, Tidebar'ın simge yazı tipinde F0000 + kod noktasında durur.</summary>
public sealed class DoluSimge : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string { Length: 1 } s && s[0] is >= '\uE700' and <= '\uF8FF' && Var(s[0]) ? char.ConvertFromUtf32(0xF0000 + s[0]) : value ?? "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();

    // Bizde olmayan simge Windows'tan gelir ve dolu biçimi yoktur; kendisi gösterilir.
    private static readonly System.Windows.Media.GlyphTypeface? Yazi =
        System.Windows.Media.Fonts.GetTypefaces(new Uri("pack://application:,,,/"), "./Gorsel/").FirstOrDefault() is { } t && t.TryGetGlyphTypeface(out var g) ? g : null;
    private static bool Var(char c) => Yazi?.CharacterToGlyphMap.ContainsKey(0xF0000 + c) == true;
}
