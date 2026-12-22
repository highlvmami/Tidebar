using Tidebar.App.Ortam;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

/// <summary>Kendi işi olmayan, başka bir parçanın bakıp uyguladığı aç/kapat seçeneği.</summary>
internal sealed class BayrakModulu(Baglam baglam, string kimlik, Action? durunca = null) : IModul
{
    public void Baslat() => baglam.BayrakYaz(kimlik, true);

    public void Durdur()
    {
        baglam.BayrakYaz(kimlik, false);
        durunca?.Invoke();
    }
}
