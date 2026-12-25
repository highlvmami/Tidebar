using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'taki bir uygulama: sabitlenmiş, açık veya ikisi birden.</summary>
internal sealed record DockOgesi(string Ad, string Yol, string Arguman, bool Sabit, IReadOnlyList<AcikPencere> Pencereler);

/// <summary>Sabit ve açık uygulamaların birleşik listesi. Bütün ekranlardaki dock'lar aynı listeyi kullanır.</summary>
internal sealed class DockListesi : IDisposable
{
    private readonly Baglam _baglam;
    private readonly AcikPencereler _pencereler;
    private readonly DispatcherTimer _birikme = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly DispatcherTimer _hale = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
    private readonly Dictionary<string, (TimeSpan Sure, long An)> _islemci = new(StringComparer.OrdinalIgnoreCase);
    private readonly DockKullanimi _kullanim = new(Yollar.Varsayilan.DockKullanimi);
    private readonly Dictionary<string, string> _adlar = new(StringComparer.OrdinalIgnoreCase);

    public DockListesi(Baglam baglam)
    {
        _baglam = baglam;
        _pencereler = new AcikPencereler(() => Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar));
        _pencereler.Degisti += Planla;
        _birikme.Tick += (_, _) => { _birikme.Stop(); Yenile(); };
        baglam.Ayarlar.Degisti += Planla;
        baglam.BayrakDegisti += BayraklaraBak;
        _hale.Tick += (_, _) => HaleOlc();
        _sesTik.Tick += (_, _) => SeseBak();
        BayraklaraBak();
        Yenile();
    }

    public IReadOnlyList<DockOgesi> Ogeler { get; private set; } = [];

    /// <summary>Öğeler veya öndeki pencere değişti.</summary>
    public event Action? Degisti;

    public void Dispose()
    {
        _baglam.Ayarlar.Degisti -= Planla;
        _baglam.BayrakDegisti -= BayraklaraBak;
        _hale.Stop();
        _sesTik.Stop();
        _birikme.Stop();
        _pencereler.Dispose();
    }

    /// <summary>Uygulama yeni açılıyor; ikon zıplar.</summary>
    public event Action<string>? Aciliyor;

    /// <summary>Uygulamanın işlemcide kapladığı oran, 0-1. Ölçülmüyorsa 0.</summary>
    public double Yuk(string yol) => _yuk.GetValueOrDefault(yol);
    private readonly Dictionary<string, double> _yuk = new(StringComparer.OrdinalIgnoreCase);
    public event Action? YukDegisti;

    private readonly DispatcherTimer _sesTik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
    private Dictionary<string, SesOturumu> _sesler = [];
    private bool _sesBakiyor;

    /// <summary>Şu an ses çalan uygulamanın oturumu.</summary>
    public SesOturumu? Sesi(DockOgesi oge) => oge.Pencereler.Count > 0 ? _sesler.GetValueOrDefault(Path.GetFileNameWithoutExtension(oge.Yol).ToLowerInvariant()) : null;

    /// <summary>Ses oturumlarına arka planda bakar, dock'un karesini bekletmez.</summary>
    private async void SeseBak()
    {
        if (_sesBakiyor) return;
        _sesBakiyor = true;
        try
        {
            var l = await Task.Run(Ses.Uygulamalar);
            if (!_sesTik.IsEnabled) return;
            var yeni = l.Where(o => o.Surec.Length > 0 && (o.Caliyor || o.Sessiz)).ToDictionary(o => o.Surec.ToLowerInvariant());
            if (yeni.Count == _sesler.Count && yeni.All(y => _sesler.TryGetValue(y.Key, out var e) && e == y.Value)) return;
            _sesler = yeni;
            YukDegisti?.Invoke();
        }
        catch (System.Runtime.InteropServices.COMException) { } // Ses aygıtı o anda değişti.
        finally { _sesBakiyor = false; }
    }

    public void Sustur(DockOgesi oge)
    {
        if (Sesi(oge) is not { } s) return;
        Ses.UygulamaSessiz(s.Surec, !s.Sessiz);
        SeseBak();
    }

    /// <returns>Yeni düzey, 0-1.</returns>
    public double? SesiAyarla(DockOgesi oge, double fark)
    {
        if (Sesi(oge) is not { } s) return null;
        var d = Math.Round(Math.Clamp(s.Duzey + fark, 0, 1), 2);
        Ses.UygulamaDuzeyi(s.Surec, d);
        _sesler[s.Surec.ToLowerInvariant()] = s with { Duzey = d };
        return d;
    }

    /// <summary>Yalnızca verilen ekrandaki pencereler. Sabit uygulama penceresi başka ekranda olsa da kalır.</summary>
    public static IReadOnlyList<DockOgesi> EkraninOgeleri(IReadOnlyList<DockOgesi> l, nint ekran) =>
        [.. l.Select(o => o.Pencereler.Count == 0 ? o : o with { Pencereler = [.. o.Pencereler.Where(p => Ekran.PencereninEkrani(p.Tutamac) == ekran)] }).Where(o => o.Sabit || o.Pencereler.Count > 0)];

    /// <summary>Uygulamanın pencerelerini sırayla öne getirir.</summary>
    public static void PencereGez(DockOgesi oge, int yon)
    {
        if (DockDuzeni.SonrakiPencere(oge.Pencereler.Select(p => p.Tutamac), AcikPencereler.Ondeki(), yon) is var p and not 0) AcikPencereler.OneGetir(p);
    }

    public bool Tozlu(DockOgesi oge) => _baglam.Bayrak("dock-toz") && oge.Pencereler.Count == 0 && _kullanim.Tozlu(oge.Yol, DateTime.Now);

    private void BayraklaraBak()
    {
        _hale.IsEnabled = _baglam.Bayrak("dock-hale");
        if (!_hale.IsEnabled) { _yuk.Clear(); _islemci.Clear(); YukDegisti?.Invoke(); }
        _sesTik.IsEnabled = _baglam.Bayrak("dock-ses");
        if (_sesTik.IsEnabled) SeseBak();
        else if (_sesler.Count > 0) { _sesler = []; YukDegisti?.Invoke(); }
        Planla();
    }

    private void HaleOlc()
    {
        _yuk.Clear();
        var simdi = Environment.TickCount64;
        foreach (var o in Ogeler.Where(o => o.Pencereler.Count > 0))
        {
            if (AcikPencereler.IslemciSuresi(o.Pencereler[0].Tutamac) is not { } s) continue;
            if (_islemci.TryGetValue(o.Yol, out var e) && simdi > e.An && s >= e.Sure)
                _yuk[o.Yol] = Math.Min(1, (s - e.Sure).TotalMilliseconds / (simdi - e.An) / Environment.ProcessorCount * 2);
            _islemci[o.Yol] = (s, simdi);
        }
        YukDegisti?.Invoke();
    }

    public void DosyayiAc(DockOgesi oge, string[] dosyalar)
    {
        if (oge.Yol.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase)) { _baglam.AdadaGoster(Dil.B($"{oge.Ad} dosya bırakmayı desteklemiyor")); return; }
        try
        {
            var b = new ProcessStartInfo(oge.Yol) { UseShellExecute = false };
            foreach (var d in dosyalar) b.ArgumentList.Add(d);
            Process.Start(b)?.Dispose();
        }
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or FileNotFoundException) { _baglam.AdadaGoster(Dil.B($"{oge.Ad} dosyayı açamadı")); }
    }

    /// <summary>Uygulamayı klasöre taşır. Ad null ise yeni klasör açılır.</summary>
    public void KlasoreTasi(DockOgesi oge, string? ad) => _baglam.Ayarlar.Degistir(a =>
    {
        a.DockSabitleri?.RemoveAll(s => Ayni(s.Yol, oge.Yol));
        var u = new SabitUygulama(oge.Ad, oge.Yol, oge.Arguman);
        if (a.DockKlasorleri.Find(k => k.Ad == ad) is { } k) { if (!k.Uygulamalar.Exists(x => Ayni(x.Yol, u.Yol))) k.Uygulamalar.Add(u); return; }
        var n = 1;
        while (a.DockKlasorleri.Exists(x => x.Ad == Dil.B($"Klasör {n}"))) n++;
        a.DockKlasorleri.Add(new DockKlasoru(Dil.B($"Klasör {n}"), [u]));
    });

    /// <summary>Klasörü kaldırır, içindekiler dock'a döner.</summary>
    public void KlasorDagit(DockKlasoru k) => _baglam.Ayarlar.Degistir(a =>
    {
        a.DockKlasorleri.RemoveAll(x => x.Ad == k.Ad);
        a.DockSabitleri ??= [];
        a.DockSabitleri.AddRange(k.Uygulamalar.Where(u => !a.DockSabitleri.Exists(s => Ayni(s.Yol, u.Yol))));
    });

    public void Tiklandi(DockOgesi oge)
    {
        if (oge.Pencereler.Count == 0) { Ac(oge); return; }
        var sira = oge.Pencereler.ToList().FindIndex(p => p.Tutamac == AcikPencereler.Ondeki());
        if (sira < 0) AcikPencereler.OneGetir(oge.Pencereler[0].Tutamac);
        else if (oge.Pencereler.Count == 1) AcikPencereler.Kucult(oge.Pencereler[0].Tutamac);
        // Windows listeyi öndekinden arkadakine verir: en arkadakini getirmek sırayla dolaştırır.
        else AcikPencereler.OneGetir(oge.Pencereler[^1].Tutamac);
    }

    public void Ac(DockOgesi oge)
    {
        _kullanim.Acildi(oge.Yol, DateTime.Now);
        if (oge.Pencereler.Count == 0) Aciliyor?.Invoke(oge.Yol);
        try
        {
            var bilgi = oge.Yol.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase)
                ? new ProcessStartInfo("explorer.exe", oge.Yol)
                : new ProcessStartInfo(oge.Yol, oge.Arguman) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(oge.Yol) ?? "" };
            Process.Start(bilgi)?.Dispose();
        }
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            _baglam.AdadaGoster(Dil.B($"{oge.Ad} açılamadı"));
        }
    }

    public void SabitDegistir(DockOgesi oge) => _baglam.Ayarlar.Degistir(a =>
    {
        a.DockSabitleri ??= [];
        if (oge.Sabit) a.DockSabitleri.RemoveAll(s => Ayni(s.Yol, oge.Yol));
        else a.DockSabitleri.Add(new SabitUygulama(oge.Ad, oge.Yol));
    });

    private void Planla()
    {
        // Sürekli olay gelse bile en geç bu aralıkta bir yenilensin diye zamanlayıcı sıfırlanmaz.
        if (!_birikme.IsEnabled) _birikme.Start();
    }

    private void Yenile()
    {
        var gruplar = _pencereler.Listele().GroupBy(p => p.Yol, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);
        var liste = new List<DockOgesi>();
        IEnumerable<SabitUygulama> sabitler = SabitDeposu.Al(_baglam.Ayarlar);
        if (_baglam.Bayrak("dock-saat")) sabitler = _kullanim.Sirala(sabitler.Where(s => !DockDuzeni.Ayrac(s.Yol)), s => s.Yol, DateTime.Now);
        foreach (var s in sabitler)
        {
            gruplar.Remove(s.Yol, out var acik);
            liste.Add(new DockOgesi(s.Ad, s.Yol, s.Arguman, true, acik ?? []));
        }
        // Açık uygulamalar yer değiştirmesin: önce eski sıraları, sonra yeniler.
        var eski = Ogeler.Select(o => o.Yol).ToList();
        liste.AddRange(Siralama.Uygula(gruplar, eski, g => g.Key).Select(g => new DockOgesi(Ad(g.Key), g.Key, "", false, g.Value)));
        Ogeler = liste;
        Degisti?.Invoke();
    }

    private string Ad(string yol)
    {
        if (_adlar.TryGetValue(yol, out var ad)) return ad;
        return _adlar[yol] = s_hazirAdlar.TryRemove(yol, out ad) ? ad : AdOku(yol);
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> s_hazirAdlar = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Adı arka planda önceden alır.</summary>
    public static void AdiHazirla(string yol) => s_hazirAdlar[yol] = AdOku(yol);

    internal static string AdOku(string yol)
    {
        string? ad = null;
        if (yol.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase)) ad = Kabuk.GorunenAd(yol);
        else if (File.Exists(yol)) ad = FileVersionInfo.GetVersionInfo(yol).FileDescription;
        return string.IsNullOrWhiteSpace(ad) ? Path.GetFileNameWithoutExtension(yol) : ad.Trim();
    }

    private static bool Ayni(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
}
