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
    private readonly Dictionary<string, string> _adlar = new(StringComparer.OrdinalIgnoreCase);

    public DockListesi(Baglam baglam)
    {
        _baglam = baglam;
        _pencereler = new AcikPencereler(() => Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar));
        _pencereler.Degisti += Planla;
        _birikme.Tick += (_, _) => { _birikme.Stop(); Yenile(); };
        baglam.Ayarlar.Degisti += Planla;
        Yenile();
    }

    public IReadOnlyList<DockOgesi> Ogeler { get; private set; } = [];

    /// <summary>Öğeler veya öndeki pencere değişti.</summary>
    public event Action? Degisti;

    public void Dispose()
    {
        _baglam.Ayarlar.Degisti -= Planla;
        _birikme.Stop();
        _pencereler.Dispose();
    }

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
        try
        {
            var bilgi = oge.Yol.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase)
                ? new ProcessStartInfo("explorer.exe", oge.Yol)
                : new ProcessStartInfo(oge.Yol, oge.Arguman) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(oge.Yol) ?? "" };
            Process.Start(bilgi)?.Dispose();
        }
        catch (Exception h) when (h is System.ComponentModel.Win32Exception or FileNotFoundException)
        {
            _baglam.AdadaGoster($"{oge.Ad} açılamadı");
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
        foreach (var s in SabitDeposu.Al(_baglam.Ayarlar))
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
        if (yol.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase)) ad = Kabuk.GorunenAd(yol);
        else if (File.Exists(yol)) ad = FileVersionInfo.GetVersionInfo(yol).FileDescription;
        return _adlar[yol] = string.IsNullOrWhiteSpace(ad) ? Path.GetFileNameWithoutExtension(yol) : ad.Trim();
    }

    private static bool Ayni(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
}
