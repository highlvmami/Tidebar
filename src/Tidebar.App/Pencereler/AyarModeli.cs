using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tidebar.App.Ortam;
using Tidebar.Core;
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

    public AyarModeli(ModulYoneticisi yonetici, Baglam baglam)
    {
        _depo = baglam.Ayarlar;
        _yonetici = yonetici;
        Moduller = [.. yonetici.Tanimlar.Select(t => new ModulSatiri(yonetici, t))];
        yonetici.DurumDegisti += Yenile;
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

    public void Dispose() => _yonetici.DurumDegisti -= Yenile;

    private void Yenile() { foreach (var m in Moduller) m.Yenile(); }
}
