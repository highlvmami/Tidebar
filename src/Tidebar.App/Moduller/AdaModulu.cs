using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

internal sealed class AdaModulu(Baglam baglam) : IModul
{
    private readonly EkranPencereleri<AdaPenceresi> _adalar =
        new(baglam, ekran => new AdaPenceresi(ekran, baglam, TemelSekmeler.Olustur(baglam)));

    private readonly EkranPencereleri<AdaBalonu> _balonlar = new(baglam, ekran => new AdaBalonu(ekran, baglam));

    private bool _bekleyen;
    private bool _durdu;
    private bool _gruplu, _notlarPanelde;

    public void Baslat()
    {
        // Balon önce açılır ki adanın altından çıksın.
        _balonlar.Baslat();
        _adalar.Baslat();
        baglam.SekmelerDegisti += SekmelerDegisti;
        (_gruplu, _notlarPanelde) = (baglam.Bayrak("ada-grup"), baglam.NotlarPanelde);
        baglam.BayrakDegisti += BayrakDegisti;
        baglam.AdaIletisi += Goster;
    }

    public void Durdur()
    {
        _durdu = true;
        baglam.SekmelerDegisti -= SekmelerDegisti;
        baglam.BayrakDegisti -= BayrakDegisti;
        baglam.AdaIletisi -= Goster;
        _adalar.Dispose();
        baglam.AdaAcik = false;
        _balonlar.Dispose();
    }

    private void BayrakDegisti()
    {
        var yeni = (baglam.Bayrak("ada-grup"), baglam.NotlarPanelde);
        if (yeni == (_gruplu, _notlarPanelde)) return;
        (_gruplu, _notlarPanelde) = yeni;
        SekmelerDegisti();
    }

    /// <summary>Açılışta birçok modül art arda sekme ekler; hepsi için ada bir kez kurulur.</summary>
    private void SekmelerDegisti()
    {
        if (_bekleyen) return;
        _bekleyen = true;
        System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            _bekleyen = false;
            if (_durdu) return;
            (baglam.AdaSade, baglam.AdaAcik) = (true, false);
            _adalar.Kur();
        });
    }

    private void Goster(AdaIletisi ileti)
    {
        foreach (var a in _adalar.Pencereler) a.IletiGoster(ileti);
    }
}
