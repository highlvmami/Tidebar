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

    private static Color? s_renk;

    /// <summary>Verilirse bütün ikonlar bu rengin tonlarıyla çizilir.</summary>
    public static Color? TekRenk
    {
        get => s_renk;
        set { if (s_renk == value) return; s_renk = value; Bellek.Clear(); }
    }

    private static bool s_esit;

    /// <summary>Açıksa ikonların kenar boşluğu atılır, hepsi aynı boyda durur.</summary>
    public static bool Esit
    {
        get => s_esit;
        set { if (s_esit == value) return; s_esit = value; Bellek.Clear(); }
    }

    private static bool s_kutuda;
    private static readonly HashSet<string> Kareler = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Açıksa ikonlar ortak bir kutuya konacak biçimde hazırlanır.</summary>
    public static bool Kutuda
    {
        get => s_kutuda;
        set { if (s_kutuda == value) return; s_kutuda = value; Bellek.Clear(); }
    }

    /// <summary>Alınmış ikonun kendisi dolu bir kare mi.</summary>
    public static bool KareMi(string yol) => Kareler.Contains(yol);

    private static BitmapSource Esitle(BitmapSource ikon, string yol)
    {
        var k = new FormatConvertedBitmap(ikon, PixelFormats.Bgra32, null, 0);
        var p = new byte[k.PixelWidth * 4 * k.PixelHeight];
        k.CopyPixels(p, k.PixelWidth * 4, 0);
        if (Tidebar.Core.IkonOlcusu.Esitle(p, k.PixelWidth, k.PixelHeight, s_kutuda) is not var (yeni, kenar, kare)) return ikon;
        if (kare) Kareler.Add(yol); else Kareler.Remove(yol);
        var s = BitmapSource.Create(kenar, kenar, 96, 96, PixelFormats.Bgra32, null, yeni, kenar * 4);
        s.Freeze();
        return s;
    }

    /// <summary>Parlaklığı korur, rengi atar: koyu yerler rengin koyusu, açık yerler beyaza yakın olur.</summary>
    private static BitmapSource Boya(BitmapSource ikon, Color renk)
    {
        var k = new FormatConvertedBitmap(ikon, PixelFormats.Bgra32, null, 0);
        var satir = k.PixelWidth * 4;
        var p = new byte[satir * k.PixelHeight];
        k.CopyPixels(p, satir, 0);
        for (var i = 0; i < p.Length; i += 4)
        {
            if (p[i + 3] == 0) continue;
            var isik = (p[i] * 0.11 + p[i + 1] * 0.59 + p[i + 2] * 0.3) / 255;
            p[i] = Ton(renk.B); p[i + 1] = Ton(renk.G); p[i + 2] = Ton(renk.R);

            byte Ton(byte r) => (byte)(isik < 0.5 ? r * (0.25 + isik * 1.5) : r + (255 - r) * (isik - 0.5) * 1.7);
        }
        var s = BitmapSource.Create(k.PixelWidth, k.PixelHeight, 96, 96, PixelFormats.Bgra32, null, p, satir);
        s.Freeze();
        return s;
    }

    private static BitmapSource? Paketten(string yol)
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
    public static ImageSource? Kucuk(string yol, int boyut = 32) => Kabuktan(yol, boyut);

    public static ImageSource? Al(string yol)
    {
        if (Bellek.TryGetValue(yol, out var ikon)) return ikon;
        var i = Paketten(yol) ?? Buyuk(yol);
        if (i is not null && (s_esit || s_kutuda)) i = Esitle(i, yol);
        return Bellek[yol] = i is not null && s_renk is { } r ? Boya(i, r) : i;
    }

    /// <summary>Verilen yolların ikonunu arayüzü bekletmeden alır. Bittiğinde <see cref="Al"/> hemen döner.</summary>
    public static Task HepsiniHazirla(IEnumerable<string> yollar)
    {
        var eksik = yollar.Where(y => !Bellek.ContainsKey(y)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return eksik.Count == 0 ? Task.CompletedTask : KabukIsi(() => { eksik.ForEach(Hazirla); return true; });
    }

    /// <summary>Kabuk nesnesi kullanan işi arkada yapar. Bunlar tek iş parçacıklı daire (STA) ister.</summary>
    public static Task<T> KabukIsi<T>(Func<T> i)
    {
        var s = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var t = new Thread(() => { try { s.SetResult(i()); } catch (Exception h) { s.SetException(h); } }) { IsBackground = true, Name = "Kabuk" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return s.Task;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, BitmapSource> s_hazir = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>İkonu arka planda önceden alır. STA iş parçacığından çağrılır.</summary>
    public static void Hazirla(string yol) { if (Oku(yol) is { } i) s_hazir[yol] = i; }

    private static BitmapSource? Buyuk(string yol) => s_hazir.TryRemove(yol, out var i) ? i : Oku(yol);

    private static BitmapSource? Oku(string yol)
    {
        if (Kabuktan(yol, Boyut) is not { } i) return null;
        var k = new FormatConvertedBitmap(i, PixelFormats.Bgra32, null, 0);
        var p = new byte[k.PixelWidth * 4 * k.PixelHeight];
        k.CopyPixels(p, k.PixelWidth * 4, 0);
        return Tidebar.Core.IkonOlcusu.CerceveliMi(p, k.PixelWidth, k.PixelHeight) ? Kabuktan(yol, 48) ?? i : i;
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
