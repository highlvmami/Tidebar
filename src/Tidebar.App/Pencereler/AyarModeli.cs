using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tidebar.App.Guncelleme;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Api;
using Tidebar.Core.Ayar;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Pencereler;

public abstract class Bildiren : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Bildir([CallerMemberName] string? ad = null) => PropertyChanged?.Invoke(this, new(ad));
}

public sealed class ModulSatiri(ModulYoneticisi yonetici, ModulTanimi tanim) : Bildiren
{
    public string Kimlik => tanim.Kimlik;
    public string Ad => tanim.Ad;
    public string Aciklama => tanim.Aciklama;

    public bool Acik
    {
        get => yonetici.AcikMi(tanim);
        set => yonetici.AcKapat(tanim, value);
    }

    public string Durum => yonetici.Durum(tanim) switch
    {
        ModulDurumu.OyunIcinDurdu => Dil.C("Oyun açık olduğu için durdu, oyun bitince geri açılacak."),
        ModulDurumu.GuvenliModdaKapali => Dil.C("Güvenli modda kapalı."),
        ModulDurumu.Uyutuldu => Dil.C("Çok CPU kullandığı için uyutuldu. Kapatıp açarsan hemen uyanır."),
        ModulDurumu.Hatali => Dil.B($"Çalıştırılamadı: {yonetici.Hata(tanim)}"),
        _ => "",
    };

    public void Yenile() => Bildir("");
}

public sealed class AyarModeli : Bildiren, IDisposable
{
    private readonly ModulYoneticisi _yonetici;
    private readonly AyarDeposu _depo;

    private readonly EslesmeDefteri _defter;
    private readonly Guncelleyici _guncelleyici;

    public AyarModeli(ModulYoneticisi yonetici, Baglam baglam, EslesmeDefteri defter, Guncelleyici guncelleyici)
    {
        _guncelleyici = guncelleyici;
        guncelleyici.Degisti += AyarDegisti;
        _defter = defter;
        _depo = baglam.Ayarlar;
        _yonetici = yonetici;
        Baglam = baglam;
        _moduller = [.. yonetici.Tanimlar.Select(t => new ModulSatiri(yonetici, t))];
        yonetici.DurumDegisti += Yenile;
        _depo.Degisti += AyarDegisti;
    }

    private readonly IReadOnlyList<ModulSatiri> _moduller;
    /// <summary>Ayar penceresinin o bölümündeki modüller.</summary>
    public IReadOnlyList<ModulSatiri> Grup(string bolum) => bolum == "kisa"
        ? [.. KisaModuller.Select(k => _moduller.First(m => m.Kimlik == k))]
        : [.. _moduller.Where(m => ModulGruplari.Bul(m.Kimlik) == bolum)];

    private static readonly string[] KisaModuller = ["ada", "dock", "baslat", "hizli-ayarlar", "sol-panel", "sag-panel"];

    private IReadOnlyList<Tema> TemaSirasi => [.. Tema.Hazir, .. _depo.Simdiki.OzelTemalar.Where(o => o.Gecerli)];
    public IReadOnlyList<string> Temalar => [.. TemaSirasi.Select(t => t.Gorunen)];
    public int SeciliTema { get => TemaSirasi.ToList().FindIndex(t => t.Ad == _depo.Simdiki.Tema); set { if (value >= 0 && TemaSirasi[value].Ad is var ad && ad != _depo.Simdiki.Tema) _depo.Degistir(a => a.Tema = ad); } }

    public double YaziBoyu { get => Math.Round(_depo.Simdiki.YaziBoyu * 100); set { _depo.Degistir(a => a.YaziBoyu = Olcek.YaziCarpani(value / 100)); Bildir(); Bildir(nameof(YaziBoyuYazisi)); } }
    public int ArayuzDili { get => Math.Max(0, Array.IndexOf(Diller, _depo.Simdiki.ArayuzDili)); set { if (value >= 0) _depo.Degistir(a => a.ArayuzDili = Diller[value]); } }
    private static readonly string[] Diller = ["", "tr", "en"];
    public string YaziBoyuYazisi => Dil.B($"%{YaziBoyu:0}");
    public int Yogunluk { get => (int)_depo.Simdiki.Yogunluk; set { if (value >= 0) _depo.Degistir(a => a.Yogunluk = (Yogunluk)value); } }

    public IReadOnlyList<string> HapEkleri { get; } = [.. Ada.HapEkleri.Secenekler.Select(s => s.Ad)];
    public int HapEki
    {
        get => Math.Max(0, Ada.HapEkleri.Secenekler.ToList().FindIndex(s => s.Kimlik == _depo.Simdiki.HapEki));
        set { if (value >= 0) _depo.Degistir(a => a.HapEki = Ada.HapEkleri.Secenekler[value].Kimlik); }
    }
    public int SaatYuzu { get => (int)_depo.Simdiki.SaatYuzu; set { if (value >= 0) _depo.Degistir(a => a.SaatYuzu = (SaatYuzu)value); } }

    private static readonly string KomutYok = Dil.C("Kapalı");
    public Baglam Baglam { get; }
    public IReadOnlyList<string> SaatListesi { get; } = [.. Enumerable.Range(0, 24).Select(s => $"{s:00}.00")];
    public IReadOnlyList<string> SesPaketleri { get; } = [Dil.C("Su"), Dil.C("Ahşap"), "Retro"];
    public int SesPaketi { get => _depo.Simdiki.SesPaketi; set { _depo.Degistir(a => a.SesPaketi = value); Bildir(); Sesler.Cal(Tidebar.Core.SesTuru.Rozet, paket: (Tidebar.Core.SesPaketi)value); } }
    public string PanikDosyasi { get => _depo.Simdiki.PanikDosyasi; set { _depo.Degistir(a => a.PanikDosyasi = value?.Trim() ?? ""); Bildir(); } }
    public int GeceBas { get => _depo.Simdiki.GeceBas; set { if (value >= 0) _depo.Degistir(a => a.GeceBas = value); } }
    public int GeceBit { get => _depo.Simdiki.GeceBit; set { if (value >= 0) _depo.Degistir(a => a.GeceBit = value); } }
    public int IzgaraDuzeni { get => _depo.Simdiki.IzgaraDuzeni; set { if (value >= 0) _depo.Degistir(a => a.IzgaraDuzeni = value); } }
    public int ImlecPaketi { get => _depo.Simdiki.ImlecPaketi; set { if (value >= 0) _depo.Degistir(a => a.ImlecPaketi = value); } }
    public string BeklemeDakika { get => _depo.Simdiki.BeklemeDakika.ToString(); set { if (int.TryParse(value, out var d) && d is >= 1 and <= 120) _depo.Degistir(a => a.BeklemeDakika = d); Bildir(); } }

    public sealed record KomutSecenegi(string Kimlik, string Ad) { public override string ToString() => Ad; }
    /// <summary>Pencere açıkken modül listesi değişse de seçim kaybolmasın diye bir kez okunur.</summary>
    public IReadOnlyList<KomutSecenegi> KoseKomutlari => _koseKomutlari ??= [new("", KomutYok), .. Baglam.Komutlar.Select(k => new KomutSecenegi(k.Kimlik, k.Ad)), .. KayipKomutlar()];
    private IReadOnlyList<KomutSecenegi>? _koseKomutlari;
    private IEnumerable<KomutSecenegi> KayipKomutlar() { var var_ = Baglam.Komutlar.Select(k => k.Kimlik).ToHashSet(); return _depo.Simdiki.Koseler.Where(k => k.Length > 0 && !var_.Contains(k)).Distinct().Select(k => new KomutSecenegi(k, k + Dil.C(" (şu an kapalı)"))); }
    public string Kose0 { get => KoseAl(0); set => KoseYaz(0, value); }
    public string Kose1 { get => KoseAl(1); set => KoseYaz(1, value); }
    public string Kose2 { get => KoseAl(2); set => KoseYaz(2, value); }
    public string Kose3 { get => KoseAl(3); set => KoseYaz(3, value); }
    private string KoseAl(int i) => _depo.Simdiki.Koseler.ElementAtOrDefault(i) ?? "";
    private void KoseYaz(int i, string? k)
    {
        if (k is null || k == KoseAl(i)) return;
        // Liste yerinde değişirse ayar geçmişi farkı görür; yeni liste daha güvenli.
        _depo.Degistir(a => { var l = a.Koseler.Concat(Enumerable.Repeat("", 4)).Take(4).ToList(); l[i] = k; a.Koseler = l; });
    }
    public string Surum => Dil.B($"Sürüm {UygulamaBilgisi.Surum}");
    public bool GuvenliMod => _yonetici.GuvenliMod;

    public bool WindowsIleBasla
    {
        get => BaslangicKaydi.Acik;
        set { BaslangicKaydi.Acik = value; Bildir(); }
    }

    public bool TumEkranlar
    {
        get => _depo.Simdiki.TumEkranlar;
        set { _depo.Degistir(a => a.TumEkranlar = value); Bildir(); }
    }

    public bool HareketAzalt
    {
        get => _depo.Simdiki.HareketAzalt;
        set { _depo.Degistir(a => a.HareketAzalt = value); Bildir(); }
    }

    public int DockGizlenme
    {
        get => (int)_depo.Simdiki.DockGizlenme;
        set { _depo.Degistir(a => a.DockGizlenme = (DockGizlenme)value); Bildir(); }
    }

    public string EkOyunlar
    {
        get => string.Join(", ", _depo.Simdiki.EkOyunlar);
        set
        {
            _depo.Degistir(a => a.EkOyunlar = [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]);
            Bildir();
        }
    }

    public int DockKenar { get => (int)_depo.Simdiki.DockKenar; set { _depo.Degistir(a => a.DockKenar = (DockKenar)value); Bildir(); } }
    public int DockZemini { get => (int)_depo.Simdiki.DockZemini; set { _depo.Degistir(a => a.DockZemini = (DockZemini)value); Bildir(); } }
    public int DockGosterge { get => (int)_depo.Simdiki.DockGosterge; set { _depo.Degistir(a => a.DockGosterge = (DockGosterge)value); Bildir(); } }
    public int DockAcilim { get => (int)_depo.Simdiki.DockAcilim; set { _depo.Degistir(a => a.DockAcilim = (DockAcilim)value); Bildir(); } }
    public IReadOnlyList<string> DockKenarlari => DockAlani.DockMenusu.Kenarlar;
    public IReadOnlyList<string> DockZeminleri => DockAlani.DockMenusu.Zeminler;
    public IReadOnlyList<string> DockGostergeleri => DockAlani.DockMenusu.Gostergeler;
    public IReadOnlyList<string> DockAcilimlari => DockAlani.DockMenusu.Acilimlar;
    public IReadOnlyList<string> DockProfilleri { get; } = [.. DockDuzeni.HazirProfiller.Select(p => Dil.C(p))];
    public int DockProfili { get => Math.Max(0, DockDuzeni.HazirProfiller.ToList().IndexOf(_depo.Simdiki.DockProfili)); set { if (value >= 0) _depo.Degistir(a => DockDuzeni.ProfilSec(a, DockDuzeni.HazirProfiller[value])); Bildir(); } }
    public double DockBoyu { get => _depo.Simdiki.DockBoyu; set { _depo.Degistir(a => a.DockBoyu = (int)value); Bildir(); } }
    public double DockEnBuyuk { get => _depo.Simdiki.DockEnBuyuk; set { _depo.Degistir(a => a.DockEnBuyuk = (int)value); Bildir(); } }
    public double DockYaricap { get => _depo.Simdiki.DockYaricap; set { _depo.Degistir(a => a.DockYaricap = (int)value); Bildir(); } }
    public double DockSertlik { get => _depo.Simdiki.DockSertlik; set { _depo.Degistir(a => a.DockSertlik = (int)value); Bildir(); } }
    public double DockSonum { get => _depo.Simdiki.DockSonum; set { _depo.Degistir(a => a.DockSonum = (int)value); Bildir(); } }
    public string IkonPaketi { get => _depo.Simdiki.IkonPaketi is { Length: > 0 } p ? p : Paketsiz; set { _depo.Degistir(a => a.IkonPaketi = value is null || value == Paketsiz ? "" : value); Bildir(); } }
    private static readonly string Paketsiz = Dil.C("Windows ikonları");
    public IReadOnlyList<string> IkonPaketleri => [Paketsiz, .. System.IO.Directory.Exists(Tidebar.Core.Yollar.Varsayilan.IkonPaketleri) ? new System.IO.DirectoryInfo(Tidebar.Core.Yollar.Varsayilan.IkonPaketleri).EnumerateDirectories().Select(d => d.Name) : []];

    public string GithubDeposu
    {
        get => _depo.Simdiki.GithubDeposu;
        set
        {
            _depo.Degistir(a => a.GithubDeposu = Tidebar.Core.GithubIsleri.DepoAdi(value) ?? "");
            Bildir();
        }
    }

    public bool YerelApi
    {
        get => _depo.Simdiki.YerelApi;
        set
        {
            _depo.Degistir(a => a.YerelApi = value);
            if (!value) EslesmeYazisi = "";
            Bildir("");
        }
    }

    public bool KomuttanGemini
    {
        get => _depo.Simdiki.KomuttanGemini;
        set => _depo.Degistir(a => a.KomuttanGemini = value);
    }

    public string EslesmeYazisi { get; private set; } = "";

    public string EslesmeSayisi => _defter.Sayi == 0 ? Dil.C("Eşleşmiş araç yok.") : Dil.B($"{_defter.Sayi} eşleşme var.");

    public void KodUret()
    {
        EslesmeYazisi = Dil.B($"Beş dakika içinde çalıştır:  tidebar eslestir {_defter.KodUret()}");
        Bildir("");
    }

    public void EslesmeleriKaldir()
    {
        _defter.HepsiniKaldir();
        EslesmeYazisi = "";
        Bildir("");
    }

    public bool OtomatikGuncelleme
    {
        get => _depo.Simdiki.OtomatikGuncelleme;
        set => _depo.Degistir(a => a.OtomatikGuncelleme = value);
    }

    public bool BetaKanali
    {
        get => _depo.Simdiki.BetaKanali;
        set => _depo.Degistir(a => a.BetaKanali = value);
    }

    public bool GuncellemeVar => _guncelleyici.Kurulu;
    public string GuncellemeDurumu => _guncelleyici.Durum;
    public bool GuncellemeHazir => _guncelleyici.HazirSurum is not null;
    public Task GuncellemeKontrol() => _guncelleyici.KontrolEt(elle: true);
    public void GuncellemeKur() => _guncelleyici.SimdiKur();
    public void GuncellemeAtla() => _guncelleyici.Atla();

    public IReadOnlyList<DateTime> Gecmis => _depo.Gecmis();

    public DateTime? SeciliGecmis { get; set; }

    public bool GecmiseDon() => SeciliGecmis is { } z && _depo.GeriDon(z);

    public void Dispose()
    {
        _yonetici.DurumDegisti -= Yenile;
        _depo.Degisti -= AyarDegisti;
        _guncelleyici.Degisti -= AyarDegisti;
    }

    private void AyarDegisti() => Bildir("");

    private void Yenile() { foreach (var m in _moduller) m.Yenile(); }
}
