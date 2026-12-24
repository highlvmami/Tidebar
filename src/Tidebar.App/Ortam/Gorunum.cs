using System.Windows;
using Microsoft.Win32;
using Tidebar.Core.Ayar;
using Tidebar.Render;

namespace Tidebar.App.Ortam;

/// <summary>Cam, kare hızı ve hareket kararlarını tek yerde toplar: pil, yüksek kontrast, Windows ayarları, kullanıcı tercihi.</summary>
public sealed class Gorunum : IDisposable
{
    private const int PildeKare = 30;
    private readonly AyarDeposu _ayarlar;
    private string _parcalar = "";

    public Gorunum(AyarDeposu ayarlar)
    {
        _ayarlar = ayarlar;
        SystemEvents.PowerModeChanged += GucDegisti;
        SystemEvents.UserPreferenceChanged += TercihDegisti;
        _ayarlar.Degisti += Yenile;
        Yenile();
    }

    public bool CamAcik { get; private set; }
    public bool YuksekKontrast { get; private set; }
    public bool Pilde { get; private set; }

    public event Action? Degisti;

    private bool _odak;
    /// <summary>Odak süresi: dock ve panel kulpları soluklaşır.</summary>
    public bool Odak { get => _odak; set { if (_odak == value) return; _odak = value; OdakDegisti?.Invoke(); } }
    public event Action? OdakDegisti;

    /// <summary>Baglam'daki aç/kapat seçenekleri. Pencereler Baglam'ı bilmeden bakabilsin diye buradadır.</summary>
    public Func<string, bool> Bayrak { get; set; } = _ => false;
    public event Action? SusDegisti;
    /// <summary>Bir parçanın rengi veya doluluğu değişti.</summary>
    public event Action? ParcaDegisti;
    private static readonly Tidebar.Core.ParcaBicimi Temadaki = new();
    public Tidebar.Core.ParcaBicimi Parca(string kimlik) => _ayarlar.Simdiki.ParcaBicimleri.GetValueOrDefault(kimlik) ?? Temadaki;
    /// <summary>Pencereler oynamış olabilir; cam arkasına yeniden bakar. İki saniyede bir gelir.</summary>
    public event Action? OrtamDegisti;
    public void OrtamBildir() => OrtamDegisti?.Invoke();
    public void BayraklarDegisti() { SusDegisti?.Invoke(); Yenile(); }

    /// <summary>Etkileşim sesleri açıksa çalar. Yön -1 sol, 1 sağ.</summary>
    public void SesCal(Tidebar.Core.SesTuru tur, double yon = 0)
    {
        if (!Bayrak("sesler") || Bayrak("gizle")) return;
        var a = _ayarlar.Simdiki;
        var gece = Bayrak("ses-gece") && Tidebar.Core.Zamanli.Arada(DateTime.Now.Hour, a.GeceBas, a.GeceBit);
        Sesler.Cal(tur, gece ? 0.2 : 0.5, Bayrak("ses-yon") ? Math.Clamp(yon, -1, 1) : 0, (Tidebar.Core.SesPaketi)a.SesPaketi);
    }

    public void Dispose()
    {
        SystemEvents.PowerModeChanged -= GucDegisti;
        SystemEvents.UserPreferenceChanged -= TercihDegisti;
        _ayarlar.Degisti -= Yenile;
    }

    private void GucDegisti(object s, PowerModeChangedEventArgs e) => Application.Current?.Dispatcher.InvokeAsync(Yenile);
    private void TercihDegisti(object s, UserPreferenceChangedEventArgs e) => Application.Current?.Dispatcher.InvokeAsync(Yenile);

    private void Yenile()
    {
        var once = (CamAcik, YuksekKontrast, Pilde);
        Pilde = SystemParameters.PowerLineStatus == PowerLineStatus.Offline;
        YuksekKontrast = SystemParameters.HighContrast;
        CamAcik = CamKatmani.Destekleniyor && !YuksekKontrast && !Pilde && !Bayrak("dusuk-kaynak") && SaydamlikAcik();
        AnimasyonMotoru.EnFazlaKare = Pilde || Bayrak("dusuk-kaynak") ? PildeKare : 0;
        AnimasyonMotoru.Hiz = Math.Clamp(_ayarlar.Simdiki.HareketHizi, Tidebar.Core.Ayar.Ayarlar.EnAzHiz, Tidebar.Core.Ayar.Ayarlar.EnCokHiz) / 100.0;
        AnimasyonMotoru.HareketAzalt = _ayarlar.Simdiki.HareketAzalt || !SystemParameters.ClientAreaAnimation;
        if (once != (CamAcik, YuksekKontrast, Pilde)) Degisti?.Invoke();
        var parcalar = System.Text.Json.JsonSerializer.Serialize(_ayarlar.Simdiki.ParcaBicimleri);
        if (parcalar == _parcalar) return;
        _parcalar = parcalar;
        ParcaDegisti?.Invoke();
    }

    private static bool SaydamlikAcik() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "EnableTransparency", 1) is not 0;
}
