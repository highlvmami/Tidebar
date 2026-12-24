using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

internal sealed class DockModulu(Baglam baglam) : IModul
{
    private DockListesi? _liste;
    private EkranPencereleri<DockPenceresi>? _docklar;
    private EkranPencereleri<KoseGrubu>? _koseler;

    public void Baslat()
    {
        var liste = _liste = new DockListesi(baglam);
        _docklar = new EkranPencereleri<DockPenceresi>(baglam, e => new DockPenceresi(e, baglam, liste));
        _docklar.Baslat();
        _koseler = new EkranPencereleri<KoseGrubu>(baglam, e => new KoseGrubu(e, baglam, liste));
        _koseler.Baslat();
    }

    public void Durdur()
    {
        _koseler?.Dispose();
        _docklar?.Dispose();
        _liste?.Dispose();
    }
}
