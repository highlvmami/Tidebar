using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Gorsel;

/// <summary>
/// Camın arkasının ne kadar parlak olabileceğini kestirir. Ekran görüntüsü alınmaz: arkada pencere varsa en kötü durum varsayılır,
/// yoksa duvar kâğıdının o bölgesine bakılır.
/// </summary>
internal static class ArkaIsik
{
    private const int En = 64;
    private static (string? Yol, DateTime Zaman, byte[]? Gri, int Boy) s_duvar;

    public static double Bak(Dikdortgen alan, Dikdortgen ekran, bool acikTema)
    {
        var kotu = acikTema ? 0.0 : 1.0;
        if (AcikPencereler.PencereVarMi(alan)) return kotu;
        try
        {
            if (Native.Masaustu.DuvarKagidi() is not { } y || !File.Exists(y)) return kotu;
            var z = File.GetLastWriteTimeUtc(y);
            if (s_duvar.Yol != y || s_duvar.Zaman != z)
            {
                var r = new BitmapImage();
                r.BeginInit();
                (r.CacheOption, r.CreateOptions, r.DecodePixelWidth, r.UriSource) = (BitmapCacheOption.OnLoad, BitmapCreateOptions.IgnoreImageCache | BitmapCreateOptions.IgnoreColorProfile, En, new Uri(y));
                r.EndInit();
                var g = new FormatConvertedBitmap(r, PixelFormats.Gray8, null, 0);
                var v = new byte[g.PixelWidth * g.PixelHeight];
                g.CopyPixels(v, g.PixelWidth, 0);
                s_duvar = (y, z, v, g.PixelHeight);
            }
            var (_, _, gri, boy) = s_duvar;
            if (gri is null || ekran.Genislik <= 0) return kotu;
            var (x1, x2) = (Yer(alan.Sol - ekran.Sol, ekran.Genislik, En), Yer(alan.Sag - ekran.Sol, ekran.Genislik, En));
            var (y1, y2) = (Yer(alan.Ust - ekran.Ust, ekran.Yukseklik, boy), Yer(alan.Alt - ekran.Ust, ekran.Yukseklik, boy));
            var uc = kotu == 1 ? 0 : 255;
            for (var b = y1; b <= y2; b++) for (var a = x1; a <= x2; a++) uc = kotu == 1 ? Math.Max(uc, gri[b * En + a]) : Math.Min(uc, gri[b * En + a]);
            return uc / 255.0;
        }
        catch (Exception h) when (h is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { return kotu; }
        static int Yer(int p, int tum, int kare) => Math.Clamp(p * kare / tum, 0, kare - 1);
    }
}
