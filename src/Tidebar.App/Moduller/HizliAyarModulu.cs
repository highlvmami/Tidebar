using Tidebar.App.HizliAyarlar;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

internal sealed class HizliAyarModulu(Baglam baglam) : IModul
{
    private HizliPencere? _pencere;

    public void Baslat() => baglam.HizliAyarlar = AcKapat;

    public void Durdur()
    {
        baglam.HizliAyarlar = null;
        _pencere?.Kapan();
    }

    private void AcKapat(Ekran ekran)
    {
        if (_pencere is not null) { _pencere.Kapan(); return; }
        _pencere = new HizliPencere(ekran, baglam);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Goster();
    }
}
