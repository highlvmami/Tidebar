using Tidebar.Core.Ayar;

namespace Tidebar.Core.Modul;

public enum ModulDurumu { Kapali, Calisiyor, OyunIcinDurdu, GuvenliModdaKapali, Uyutuldu, Hatali }

/// <summary>Modülleri ayarlara, oyun durumuna ve güvenli moda göre açıp kapatır. Tek iş parçacığından çağrılır.</summary>
public sealed class ModulYoneticisi : IDisposable
{
    private readonly AyarDeposu _ayarlar;
    private readonly Action<string> _gunluk;
    private readonly Dictionary<string, IModul> _calisan = [];
    private readonly Dictionary<string, string> _hatalar = [];
    private readonly Dictionary<string, List<long>> _cokmeler = [];
    private readonly Dictionary<string, (long Uyanma, int Sayi)> _uyuyan = [];
    private bool _oyunVar;
    private bool _kapandi, _uygulaniyor, _turGerekli;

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

    private static readonly long CokmePenceresi = (long)TimeSpan.FromMinutes(5).TotalMilliseconds;
    private static readonly long UykuSuresi = (long)TimeSpan.FromMinutes(1).TotalMilliseconds;
    private const int EnFazlaCokme = 3, EnFazlaUyku = 3;

    /// <summary>Milisaniye sayacı. Testler değiştirir.</summary>
    public Func<long> Simdi { get; init; } = () => Environment.TickCount64;

    /// <summary>Çalışırken hata veren modülü tek başına yeniden başlatır. 5 dakikada üçüncü çökmede kapalı bırakır.</summary>
    /// <returns>Modül çalışıyorduysa true; değilse hatanın sahibi bu modül değildir.</returns>
    public bool Coktu(string kimlik, Exception hata)
    {
        if (!_calisan.ContainsKey(kimlik)) return false;
        _gunluk($"{kimlik} çöktü: {hata}");
        var kayit = _cokmeler.TryGetValue(kimlik, out var k) ? k : _cokmeler[kimlik] = [];
        kayit.RemoveAll(z => Simdi() - z > CokmePenceresi);
        kayit.Add(Simdi());
        Durdur(kimlik);
        if (kayit.Count >= EnFazlaCokme) _hatalar[kimlik] = Dil.B($"Üst üste {EnFazlaCokme} kez çöktü. {hata.Message}");
        Uygula();
        return true;
    }

    /// <summary>Bütçesini aşan modülü bir dakika uyutur. Üçüncü kez aşan, kullanıcı yeniden açana kadar kapalı kalır.</summary>
    public void Uyut(string kimlik)
    {
        if (!_calisan.ContainsKey(kimlik)) return;
        var sayi = _uyuyan.GetValueOrDefault(kimlik).Sayi + 1;
        _gunluk($"{kimlik} CPU bütçesini aştı, uyutuldu ({sayi}).");
        _uyuyan[kimlik] = (sayi >= EnFazlaUyku ? long.MaxValue : Simdi() + UykuSuresi, sayi);
        Uygula();
    }

    private bool Uyuyor(string kimlik) => _uyuyan.TryGetValue(kimlik, out var u) && Simdi() < u.Uyanma;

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
        _cokmeler.Remove(t.Kimlik);
        _uyuyan.Remove(t.Kimlik);
        _ayarlar.Degistir(a => a.Moduller[t.Kimlik] = acik);
    }

    /// <summary>Hata ve uyku kayıtlarını siler, modülleri yeniden başlatır.</summary>
    /// <param name="kimlik">null: hepsi.</param>
    public void Onar(string? kimlik = null)
    {
        foreach (var k in Tanimlar.Select(t => t.Kimlik).Where(k => kimlik is null || k == kimlik))
        {
            _hatalar.Remove(k);
            _cokmeler.Remove(k);
            _uyuyan.Remove(k);
            Durdur(k);
        }
        Uygula();
    }

    public string? Hata(ModulTanimi t) => _hatalar.GetValueOrDefault(t.Kimlik);

    public ModulDurumu Durum(ModulTanimi t) =>
        _calisan.ContainsKey(t.Kimlik) ? ModulDurumu.Calisiyor
        : !AcikMi(t) ? ModulDurumu.Kapali
        : GuvenliEngel(t) ? ModulDurumu.GuvenliModdaKapali
        : OyunEngeli(t) ? ModulDurumu.OyunIcinDurdu
        : Uyuyor(t.Kimlik) ? ModulDurumu.Uyutuldu
        : _hatalar.ContainsKey(t.Kimlik) ? ModulDurumu.Hatali
        : ModulDurumu.Kapali;

    public void Uygula()
    {
        // Modül açılırken ayar kaydederse bu yöntem iç içe çağrılır; aynı modül iki kez başlamasın diye tur sona bırakılır.
        _turGerekli = true;
        if (_uygulaniyor) return;
        _uygulaniyor = true;
        try
        {
            while (_turGerekli && !_kapandi) { _turGerekli = false; Tur(); }
        }
        finally { _uygulaniyor = false; }
        if (!_kapandi) DurumDegisti?.Invoke();
    }

    private void Tur()
    {
        foreach (var t in Tanimlar)
        {
            var istenen = AcikMi(t) && !GuvenliEngel(t) && !OyunEngeli(t) && !Uyuyor(t.Kimlik) && !_hatalar.ContainsKey(t.Kimlik);
            var calisiyor = _calisan.ContainsKey(t.Kimlik);
            if (istenen && !calisiyor) Baslat(t);
            else if (!istenen && calisiyor) Durdur(t.Kimlik);
        }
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
