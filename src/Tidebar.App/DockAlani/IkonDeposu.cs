using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

internal static class IkonDeposu
{
    private const int Boyut = 128;
    private static readonly Dictionary<string, ImageSource?> Bellek = new(StringComparer.OrdinalIgnoreCase);

    public static ImageSource? Al(string yol)
    {
        if (Bellek.TryGetValue(yol, out var ikon)) return ikon;
        var bmp = Kabuk.Ikon(yol, Boyut);
        if (bmp == 0) return Bellek[yol] = null;
        try
        {
            var kaynak = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            kaynak.Freeze();
            return Bellek[yol] = kaynak;
        }
        finally { Kabuk.DeleteObject(bmp); }
    }
}
