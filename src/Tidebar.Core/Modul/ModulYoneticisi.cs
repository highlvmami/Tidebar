using Tidebar.Core.Ayar;

namespace Tidebar.Core.Modul;

public enum ModulDurumu { Kapali, Calisiyor, OyunIcinDurdu, GuvenliModdaKapali, Hatali }

/// <summary>Modülleri ayarlara, oyun durumuna ve güvenli moda göre açıp kapatır. Tek iş parçacığından çağrılır.</summary>
public sealed class ModulYoneticisi : IDisposable
{
    private readonly AyarDeposu _ayarlar;
    private readonly Action<string> _gunluk;
    private readonly Dictionary<string, IModul> _calisan = [];
    private readonly Dictionary<string, string> _hatalar = [];
    private bool _oyunVar;
    private bool _kapandi;

    public ModulYoneticisi(
        IReadOnlyList<ModulTanimi> tanimlar, AyarDeposu ayarlar, bool guvenliMod, Action<string>? gunluk = null)
    {
        Tanimlar = tanimlar;
        _ayarlar = ayarlar;
        GuvenliMod = guvenliMod;
        _gunluk = gunluk ?? (_ => { });
        _ayarlar.Degisti += Uygula;
    }

    public IReadOnlyList<ModulTanimi> Tanimlar { get; }
    public bool GuvenliMod { get; }
    public event Action? DurumDegisti;

    public bool OyunVar
    {
        get => _oyunVar;
        set { if (_oyunVar != value) { _oyunVar = value; Uygula(); } }
    }

    public bool AcikMi(ModulTanimi t) =>
        _ayarlar.Simdiki.Moduller.GetValueOrDefault(t.Kimlik, t.VarsayilanAcik);

    public void AcKapat(ModulTanimi t, bool acik)
    {
        _hatalar.Remove(t.Kimlik);
        _ayarlar.Degistir(a => a.Moduller[t.Kimlik] = acik);
    }

    public string? Hata(ModulTanimi t) => _hatalar.GetValueOrDefault(t.Kimlik);

    public ModulDurumu Durum(ModulTanimi t) =>
        _calisan.ContainsKey(t.Kimlik) ? ModulDurumu.Calisiyor
        : !AcikMi(t) ? ModulDurumu.Kapali
        : GuvenliEngel(t) ? ModulDurumu.GuvenliModdaKapali
        : OyunEngeli(t) ? ModulDurumu.OyunIcinDurdu
        : _hatalar.ContainsKey(t.Kimlik) ? ModulDurumu.Hatali
        : ModulDurumu.Kapali;

    public void Uygula()
    {
        if (_kapandi) return;
        foreach (var t in Tanimlar)
        {
            var istenen = AcikMi(t) && !GuvenliEngel(t) && !OyunEngeli(t) && !_hatalar.ContainsKey(t.Kimlik);
            var calisiyor = _calisan.ContainsKey(t.Kimlik);
            if (istenen && !calisiyor) Baslat(t);
            else if (!istenen && calisiyor) Durdur(t.Kimlik);
        }
        DurumDegisti?.Invoke();
    }

    public void Dispose()
    {
        if (_kapandi) return;
        _kapandi = true;
        _ayarlar.Degisti -= Uygula;
        foreach (var kimlik in _calisan.Keys.ToArray()) Durdur(kimlik);
    }

    private bool GuvenliEngel(ModulTanimi t) => GuvenliMod && !t.Etiketler.HasFlag(ModulEtiketi.GuvenliModdaCalis);
    private bool OyunEngeli(ModulTanimi t) => _oyunVar && t.Etiketler.HasFlag(ModulEtiketi.OyundaKapan);

    private void Baslat(ModulTanimi t)
    {
        IModul? modul = null;
        try
        {
            modul = t.Olustur();
            modul.Baslat();
            _calisan[t.Kimlik] = modul;
        }
        catch (Exception h)
        {
            _hatalar[t.Kimlik] = h.Message;
            _gunluk($"{t.Kimlik} başlatılamadı: {h}");
            if (modul is not null) GuvenliDurdur(t.Kimlik, modul);
        }
    }

    private void Durdur(string kimlik)
    {
        if (_calisan.Remove(kimlik, out var modul)) GuvenliDurdur(kimlik, modul);
    }

    private void GuvenliDurdur(string kimlik, IModul modul)
    {
        try { modul.Durdur(); }
        catch (Exception h) { _gunluk($"{kimlik} durdurulurken hata: {h}"); }
    }
}
