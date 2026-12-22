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

    private static string? s_paket;

    /// <summary>İkon paketi klasörü. İçindeki "program.png" dosyası program.exe'nin ikonunun yerine geçer.</summary>
    public static string? Paket
    {
        get => s_paket;
        set { if (s_paket == value) return; s_paket = value; Bellek.Clear(); }
    }

    private static ImageSource? Paketten(string yol)
    {
        if (s_paket is null) return null;
        var dosya = System.IO.Path.Combine(s_paket, System.IO.Path.GetFileNameWithoutExtension(yol) + ".png");
        try
        {
            if (!System.IO.File.Exists(dosya)) return null;
            var r = new BitmapImage();
            r.BeginInit();
            r.CacheOption = BitmapCacheOption.OnLoad;
            r.DecodePixelWidth = Boyut;
            r.UriSource = new Uri(dosya);
            r.EndInit();
            r.Freeze();
            return r;
        }
        catch (Exception h) when (h is System.IO.IOException or NotSupportedException or System.IO.FileFormatException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Menüdeki dosyalar için, bellekte tutulmaz.</summary>
    public static ImageSource? Kucuk(string yol) => Kabuktan(yol, 32);

    public static ImageSource? Al(string yol)
    {
        if (Bellek.TryGetValue(yol, out var ikon)) return ikon;
        if (Paketten(yol) is { } ozel) return Bellek[yol] = ozel;
        return Bellek[yol] = Kabuktan(yol, Boyut);
    }

    private static BitmapSource? Kabuktan(string yol, int boyut)
    {
        var bmp = Kabuk.Ikon(yol, boyut);
        if (bmp == 0) return null;
        try
        {
            var kaynak = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            kaynak.Freeze();
            return kaynak;
        }
        finally { Kabuk.DeleteObject(bmp); }
    }
}
