using Tidebar.App.HizliAyarlar;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

internal sealed class HizliAyarModulu(Baglam baglam) : IModul
{
    private KatmanPenceresi? _pencere;
    private Action? _kapan;

    public void Baslat() => baglam.HizliAyarlar = AcKapat;

    public void Durdur()
    {
        baglam.HizliAyarlar = null;
        _kapan?.Invoke();
    }

    private void AcKapat(Ekran ekran)
    {
        if (_pencere is not null) { _kapan!(); return; }
        if (baglam.Ayarlar.Simdiki.EskiGorunum.Contains("hizli")) { var p = new HizliPencere(ekran, baglam); Ac(p, p.Goster, p.Kapan); }
        else { var p = new HizliKapsulPenceresi(ekran, baglam); Ac(p, p.Goster, p.Kapan); }
    }

    private void Ac(KatmanPenceresi p, Action goster, Action kapan)
    {
        (_pencere, _kapan) = (p, kapan);
        p.Closed += (_, _) => (_pencere, _kapan) = (null, null);
        goster();
    }
}
