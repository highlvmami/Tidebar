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
        CamAcik = CamKatmani.Destekleniyor && !YuksekKontrast && !Pilde && SaydamlikAcik();
        AnimasyonMotoru.EnFazlaKare = Pilde ? PildeKare : 0;
        AnimasyonMotoru.HareketAzalt = _ayarlar.Simdiki.HareketAzalt || !SystemParameters.ClientAreaAnimation;
        if (once != (CamAcik, YuksekKontrast, Pilde)) Degisti?.Invoke();
    }

    private static bool SaydamlikAcik() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "EnableTransparency", 1) is not 0;
}
