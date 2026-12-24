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
    private BaslatPenceresi? _pencere;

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
        _pencere?.Kapan();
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
