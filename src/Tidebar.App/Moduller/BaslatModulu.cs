using System.Windows.Interop;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

internal sealed class BaslatModulu(Baglam baglam) : IModul
{
    private UygulamaDeposu? _depo;
    private GenelKisayol? _kisayol;
    private KatmanPenceresi? _pencere;
    private Action? _kapan;

    public void Baslat()
    {
        _depo = baglam.Uygulamalar;
        _kisayol = new GenelKisayol(baglam, "baslat", () => AcKapat(Ekran.Hepsi().First(e => e.Ana)));
        baglam.BaslatMenusu = AcKapat;
    }

    public void Durdur()
    {
        baglam.BaslatMenusu = null;
        _kisayol?.Dispose();
        _kapan?.Invoke();
    }

    private void AcKapat(Ekran ekran)
    {
        if (_pencere is not null) { _kapan!(); return; }
        // Eldeki liste hemen gösterilir, yeni kurulan uygulamalar arkadan gelir.
        _depo!.Yenile();
        if (baglam.Ayarlar.Simdiki.EskiGorunum.Contains("baslat")) { var p = new BaslatPenceresi(ekran, baglam, _depo); Ac(p, p.Goster, p.Kapan); }
        else { var p = new BaslatKapsulPenceresi(ekran, baglam, _depo); Ac(p, p.Goster, p.Kapan); }
    }

    private void Ac(KatmanPenceresi p, Action goster, Action kapan)
    {
        (_pencere, _kapan) = (p, kapan);
        p.Closed += (_, _) => (_pencere, _kapan) = (null, null);
        goster();
    }
}
