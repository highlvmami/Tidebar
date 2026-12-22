using System.Windows.Interop;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

internal sealed class BaslatModulu(Baglam baglam) : IModul
{
    private const int KisayolKimligi = 0x7B01;
    private UygulamaDeposu? _depo;
    private KisayolTusu? _kisayol;
    private BaslatPenceresi? _pencere;

    public void Baslat()
    {
        _depo = new UygulamaDeposu();
        // Başka bir uygulama bu kısayolu almışsa menü dock düğmesiyle açılmaya devam eder.
        _kisayol = KisayolTusu.WinAltBosluk(KisayolKimligi);
        ComponentDispatcher.ThreadFilterMessage += IletiGeldi;
        baglam.BaslatMenusu = AcKapat;
    }

    public void Durdur()
    {
        baglam.BaslatMenusu = null;
        ComponentDispatcher.ThreadFilterMessage -= IletiGeldi;
        _kisayol?.Dispose();
        _pencere?.Kapan();
        _depo?.Dispose();
    }

    private void IletiGeldi(ref MSG ileti, ref bool islendi)
    {
        if (ileti.message != KisayolTusu.Ileti || ileti.wParam != KisayolKimligi) return;
        islendi = true;
        AcKapat(Ekran.Hepsi().First(e => e.Ana));
    }

    private void AcKapat(Ekran ekran)
    {
        if (_pencere is not null) { _pencere.Kapan(); return; }
        // Eldeki liste hemen gösterilir, yeni kurulan uygulamalar arkadan gelir.
        _depo!.Yenile();
        _pencere = new BaslatPenceresi(ekran, baglam, _depo);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Goster();
    }
}
