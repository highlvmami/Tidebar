using System.ComponentModel;
using System.Runtime.CompilerServices;
using Tidebar.Core;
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
        ModulDurumu.Hatali => $"Çalıştırılamadı: {yonetici.Hata(tanim)}",
        _ => "",
    };

    public void Yenile() => Bildir("");
}

public sealed class AyarModeli : Bildiren, IDisposable
{
    private readonly ModulYoneticisi _yonetici;

    public AyarModeli(ModulYoneticisi yonetici)
    {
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

    public void Dispose() => _yonetici.DurumDegisti -= Yenile;

    private void Yenile() { foreach (var m in Moduller) m.Yenile(); }
}
