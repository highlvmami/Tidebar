using System.ComponentModel;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Gorsel;

/// <summary>O anki temanın renkleri. Tema.xaml'daki fırçalar buraya bağlıdır, renk değişince her yer kendiliğinden değişir.</summary>
public sealed class Palet : INotifyPropertyChanged
{
    public static Palet Tek { get; } = new();
    private Palet() => Uygula(Tema.Hazir[0]);

    public Tema Tema { get; private set; } = Tema.Hazir[0];
    public Color Zemin { get; private set; }
    public Color Kart { get; private set; }
    public Color Kenar { get; private set; }
    public Color Metin { get; private set; }
    public Color SolukMetin { get; private set; }
    public Color Vurgu { get; private set; }
    public Color Uyari { get; private set; }
    /// <summary>Seçili düğmenin üstünde okunan vurgu rengi.</summary>
    public Color VurguYazi { get; private set; }
    /// <summary>Vurgu rengiyle dolu yüzeyin üstündeki yazı.</summary>
    public Color VurguUstu { get; private set; }
    /// <summary>Zeminin üstüne ince tabaka çizmek için: koyu temada beyaz, açık temada siyah.</summary>
    public Color Ortu { get; private set; }
    public FontFamily Yazi { get; private set; } = new("Segoe UI");

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? Degisti;

    public void Uygula(Tema t)
    {
        if (!t.Gecerli) return;
        Tema = t;
        (Zemin, Kart, Kenar, Metin, SolukMetin, Vurgu, Uyari) = (R(t.Zemin), R(t.Kart), R(t.Kenar), R(t.Metin), R(t.Soluk), R(t.Vurgu), R(t.Uyari));
        (VurguYazi, VurguUstu) = (R(t.VurguYazi), R(t.VurguUstu));
        var o = t.AcikMi ? Colors.Black : Colors.White;
        Ortu = Color.FromArgb((byte)(255 * t.OrtuOrani), o.R, o.G, o.B);
        Yazi = new FontFamily(t.Yazi);
        PropertyChanged?.Invoke(this, new(null));
        Degisti?.Invoke();
        static Color R(string s) { var (r, g, b) = Tema.Renk(s)!.Value; return Color.FromRgb(r, g, b); }
    }

    /// <summary>Temanın yazı tipi okunamıyorsa tema değişene kadar her Windows'ta bulunan yazı tipine geçer.</summary>
    public void YaziyiKurtar()
    {
        Yazi = new FontFamily("Segoe UI");
        PropertyChanged?.Invoke(this, new(nameof(Yazi)));
    }

    /// <summary>Verilen saydamlıkta tabaka fırçası.</summary>
    public static Brush OrtuFircasi(byte saydamlik)
    {
        var f = new SolidColorBrush { Opacity = saydamlik / 255.0 };
        System.Windows.Data.BindingOperations.SetBinding(f, SolidColorBrush.ColorProperty, new System.Windows.Data.Binding(nameof(Ortu)) { Source = Tek });
        return f;
    }
}

/// <summary>Ayara, saate, mevsime, duvar kâğıdına ve öndeki pencereye göre temayı seçer.</summary>
internal sealed class TemaHizmeti : IDisposable
{
    private readonly Baglam _baglam;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
    private (string? Yol, DateTime Zaman, string? Renk) _duvar;
    private nint _onde;
    private string? _pencereRengi;
    private Tema? _deneme;

    public TemaHizmeti(Baglam baglam)
    {
        _baglam = baglam;
        baglam.Ayarlar.Degisti += Yenile;
        baglam.BayrakDegisti += Yenile;
        baglam.Izleyici.Tiklandi += PencereyeBak;
        baglam.OdakDegisti += OdakDegisti;
        baglam.SarkiRengiDegisti += Yenile;
        baglam.MasaustuRengiDegisti += Yenile;
        _tik.Tick += (_, _) => Yenile();
        System.Windows.Application.Current.Dispatcher.InvokeAsync(async () => { await Task.Delay(4000); _hazir = true; });
        _tik.Start();
        Yenile();
    }

    /// <summary>Stüdyoda düzenlenen tema, kaydedilmeden denenir. null denemeyi bitirir.</summary>
    public Tema? Deneme { get => _deneme; set { _deneme = value; Yenile(); } }

    public void Dispose()
    {
        _tik.Stop();
        _baglam.Ayarlar.Degisti -= Yenile;
        _baglam.BayrakDegisti -= Yenile;
        _baglam.Izleyici.Tiklandi -= PencereyeBak;
        _baglam.OdakDegisti -= OdakDegisti;
        _baglam.SarkiRengiDegisti -= Yenile;
        _baglam.MasaustuRengiDegisti -= Yenile;
    }

    private void OdakDegisti(bool tamam) => Yenile();
    private const string OdakRengi = "#8FB8C9";

    private void Yenile()
    {
        var a = _baglam.Ayarlar.Simdiki;
        var t = _deneme ?? Bul(_baglam.Bayrak("tema-saat") && !Zamanli.Arada(DateTime.Now.Hour, a.GeceBas, a.GeceBit) ? Dil.C("Açık") : a.Tema, a.OzelTemalar);
        if (_deneme is null)
        {
            if (_baglam.Bayrak("tema-duvar-tam") && DuvarRengi() is { } tam) t = Tema.Renkten(t.Ad, tam, t.AcikMi) with { Kose = t.Kose, Yazi = t.Yazi };
            if (_baglam.Bayrak("tema-mevsim-tam")) t = Tema.Renkten(t.Ad, Zamanli.Mevsim(DateOnly.FromDateTime(DateTime.Now)).Renk, t.AcikMi) with { Kose = t.Kose, Yazi = t.Yazi };
            else if (_baglam.Bayrak("tema-mevsim")) t = t.VurguIle(Zamanli.Mevsim(DateOnly.FromDateTime(DateTime.Now)).Renk);
            if (_baglam.Bayrak("tema-duvar") && DuvarRengi() is { } d) t = t.VurguIle(d);
            if (_baglam.Bayrak("tema-pencere") && _pencereRengi is { } p) t = t.VurguIle(p);
            if (_baglam.MasaustuRengi is { } masaustu) t = t.VurguIle(masaustu);
            if (_baglam.Bayrak("tema-sarki") && _baglam.SarkiRengi is { } sarki) t = Tema.Renkten(t.Ad, sarki, t.AcikMi) with { Kose = t.Kose, Yazi = t.Yazi };
            // Odakta parlak vurgular çekilir, tek sakin renk kalır.
            if (_baglam.Bayrak("odak-gorunum") && _baglam.OdakVar) t = t.VurguIle(OdakRengi);
        }
        if (a.YaziTipi.Length > 0) t = t with { Yazi = a.YaziTipi + ", Segoe UI" };
        Olcu.Uygula(t.Kose, a.YaziBoyu, a.Yogunluk);
        if (t == Palet.Tek.Tema) return;
        var dalga = _hazir && _deneme is null && !_denendi && _baglam.Bayrak("tema-dalga") && !_baglam.Bayrak("dusuk-kaynak") && !Tidebar.Render.AnimasyonMotoru.HareketAzalt && t.Zemin != Palet.Tek.Tema.Zemin;
        _denendi = _deneme is not null;
        Palet.Tek.Uygula(t);
        if (dalga) Dalgalan(t);
    }

    /// <summary>Modüller açılırken gelen ilk renkler dalga çıkarmasın.</summary>
    private bool _hazir, _denendi;

    private void Dalgalan(Tema t)
    {
        if (Ekran.Hepsi().FirstOrDefault(e => e.Ana) is not { } e || Tema.Renk(t.Vurgu) is not { } v) return;
        var hap = Ada.AdaPenceresi.HapYeri(e, _baglam.Ayarlar.Simdiki, _baglam.HapEni);
        Tidebar.Render.DalgaKatmani.Yay(e.Alan.Sol, e.Alan.Ust, e.Alan.Genislik, e.Alan.Yukseklik, (hap.Sol + hap.Sag) / 2 - e.Alan.Sol, (hap.Ust + hap.Alt) / 2 - e.Alan.Ust, Windows.UI.Color.FromArgb(255, v.R, v.G, v.B));
    }

    public static Tema Bul(string ad, IEnumerable<Tema> ozel) => ozel.FirstOrDefault(t => t.Ad == ad && t.Gecerli) ?? Tema.Hazir.FirstOrDefault(t => t.Ad == ad) ?? Tema.Hazir[0];

    private string? DuvarRengi()
    {
        try
        {
            if (Native.Masaustu.DuvarKagidi() is not { } y || !File.Exists(y)) return null;
            var z = File.GetLastWriteTimeUtc(y);
            if (_duvar.Yol != y || _duvar.Zaman != z)
            {
                var r = new BitmapImage();
                r.BeginInit();
                (r.CacheOption, r.CreateOptions, r.DecodePixelWidth, r.UriSource) = (BitmapCacheOption.OnLoad, BitmapCreateOptions.IgnoreImageCache | BitmapCreateOptions.IgnoreColorProfile, 64, new Uri(y));
                r.EndInit();
                _duvar = (y, z, Renk(r));
            }
            return _duvar.Renk;
        }
        catch (Exception h) when (h is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { return null; }
    }

    private void PencereyeBak()
    {
        if (!_baglam.Bayrak("tema-pencere") || AcikPencereler.Ondeki() is var p && p == _onde) return;
        _onde = p;
        using var l = new AcikPencereler(() => Oyunlar.Liste(_baglam.Ayarlar.Simdiki.EkOyunlar), dinle: false);
        if (l.OndekiPencere() is not { } acik || acik.Tutamac != p) return;
        _pencereRengi = IkonDeposu.Al(acik.Yol) is BitmapSource b ? Renk(b) : null;
        Yenile();
    }

    internal static string? Renk(BitmapSource k)
    {
        var b = new FormatConvertedBitmap(k, PixelFormats.Bgra32, null, 0);
        var v = new byte[b.PixelWidth * b.PixelHeight * 4];
        b.CopyPixels(v, b.PixelWidth * 4, 0);
        return Tema.BelirginRenk(v);
    }
}
