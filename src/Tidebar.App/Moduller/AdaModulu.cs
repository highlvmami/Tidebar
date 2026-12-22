using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

internal sealed class AdaModulu(Baglam baglam) : IModul
{
    private readonly EkranPencereleri<AdaPenceresi> _adalar =
        new(baglam, ekran => new AdaPenceresi(ekran, baglam, TemelSekmeler.Olustur(baglam)));

    private bool _bekleyen;
    private bool _durdu;

    public void Baslat()
    {
        _adalar.Baslat();
        baglam.SekmelerDegisti += SekmelerDegisti;
        baglam.AdaIletisi += Goster;
    }

    public void Durdur()
    {
        _durdu = true;
        baglam.SekmelerDegisti -= SekmelerDegisti;
        baglam.AdaIletisi -= Goster;
        _adalar.Dispose();
    }

    /// <summary>Açılışta birçok modül art arda sekme ekler; hepsi için ada bir kez kurulur.</summary>
    private void SekmelerDegisti()
    {
        if (_bekleyen) return;
        _bekleyen = true;
        System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            _bekleyen = false;
            if (!_durdu) _adalar.Kur();
        });
    }

    private void Goster(AdaIletisi ileti)
    {
        foreach (var a in _adalar.Pencereler) a.IletiGoster(ileti);
    }
}
