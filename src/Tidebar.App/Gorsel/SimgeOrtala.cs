using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tidebar.App.Gorsel;

/// <summary>Oynat ve duraklat gibi simgeler harf kutusunun ortasında durmaz; yuvarlakta ve alt alta dizilince bu belli olur.</summary>
internal static class SimgeOrtala
{
    public static void Yap(TextBlock t, bool dolu)
    {
        if (dolu) t.Text = (string)new DoluSimge().Convert(t.Text, typeof(string), null, CultureInfo.InvariantCulture);
        var y = new FormattedText(t.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.Black, 1);
        var s = y.BuildGeometry(default).Bounds;
        if (!s.IsEmpty) t.RenderTransform = new TranslateTransform(y.WidthIncludingTrailingWhitespace / 2 - (s.Left + s.Width / 2), 0);
    }
}
