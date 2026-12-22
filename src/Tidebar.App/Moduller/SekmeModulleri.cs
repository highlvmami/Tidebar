using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

internal sealed class MuzikModulu(Baglam baglam) : IModul
{
    private readonly AdaSekmesi _sekme = new("muzik", "Müzik", "\uE8D6", () => new MuzikIcerik());

    public void Baslat() => baglam.SekmeEkle(_sekme);
    public void Durdur() => baglam.SekmeCikar(_sekme);
}

internal sealed class SayacModulu(Baglam baglam) : IModul
{
    private SayacHizmeti? _hizmet;
    private AdaSekmesi? _sekme;

    public void Baslat()
    {
        _hizmet = new SayacHizmeti(baglam);
        _sekme = new AdaSekmesi("sayac", "Sayaç", "\uE916", () => new SayacIcerik(_hizmet));
        baglam.SekmeEkle(_sekme);
    }

    public void Durdur()
    {
        if (_sekme is not null) baglam.SekmeCikar(_sekme);
        _hizmet?.Dispose();
    }
}
