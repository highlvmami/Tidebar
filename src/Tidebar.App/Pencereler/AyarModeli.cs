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
    public string Ad => tanim.Ad;
    public string Aciklama => tanim.Aciklama;

    public bool Acik
    {
        get => yonetici.AcikMi(tanim);
        set => yonetici.AcKapat(tanim, value);
    }

    public string Durum => yonetici.Durum(tanim) switch
    {
        ModulDurumu.OyunIcinDurdu => "Oyun açık olduğu için durdu, oyun bitince geri açılacak.",
        ModulDurumu.GuvenliModdaKapali => "Güvenli modda kapalı.",
        ModulDurumu.Uyutuldu => "Çok CPU kullandığı için uyutuldu. Kapatıp açarsan hemen uyanır.",
        ModulDurumu.Hatali => $"Çalıştırılamadı: {yonetici.Hata(tanim)}",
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
        Moduller = [.. yonetici.Tanimlar.Select(t => new ModulSatiri(yonetici, t))];
        yonetici.DurumDegisti += Yenile;
        _depo.Degisti += AyarDegisti;
    }

    public IReadOnlyList<ModulSatiri> Moduller { get; }
    public string Surum => $"Sürüm {UygulamaBilgisi.Surum}";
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

    public double DockEnBuyuk { get => _depo.Simdiki.DockEnBuyuk; set { _depo.Degistir(a => a.DockEnBuyuk = (int)value); Bildir(); } }
    public double DockYaricap { get => _depo.Simdiki.DockYaricap; set { _depo.Degistir(a => a.DockYaricap = (int)value); Bildir(); } }
    public double DockSertlik { get => _depo.Simdiki.DockSertlik; set { _depo.Degistir(a => a.DockSertlik = (int)value); Bildir(); } }
    public double DockSonum { get => _depo.Simdiki.DockSonum; set { _depo.Degistir(a => a.DockSonum = (int)value); Bildir(); } }
    public string IkonPaketi { get => _depo.Simdiki.IkonPaketi is { Length: > 0 } p ? p : Paketsiz; set { _depo.Degistir(a => a.IkonPaketi = value is null or Paketsiz ? "" : value); Bildir(); } }
    private const string Paketsiz = "Windows ikonları";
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

    public string EslesmeSayisi => _defter.Sayi == 0 ? "Eşleşmiş araç yok." : $"{_defter.Sayi} eşleşme var.";

    public void KodUret()
    {
        EslesmeYazisi = $"Beş dakika içinde çalıştır:  tidebar eslestir {_defter.KodUret()}";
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

    private void Yenile() { foreach (var m in Moduller) m.Yenile(); }
}
