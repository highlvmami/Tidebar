using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

internal sealed class AdaModulu(Baglam baglam) : IModul
{
    private readonly EkranPencereleri<AdaPenceresi> _adalar =
        new(baglam, ekran => new AdaPenceresi(ekran, baglam, TemelSekmeler.Olustur(baglam)));

    public void Baslat()
    {
        _adalar.Baslat();
        baglam.AdaIletisi += Goster;
    }

    public void Durdur()
    {
        baglam.AdaIletisi -= Goster;
        _adalar.Dispose();
    }

    private void Goster(string metin)
    {
        foreach (var a in _adalar.Pencereler) a.IletiGoster(metin);
    }
}
