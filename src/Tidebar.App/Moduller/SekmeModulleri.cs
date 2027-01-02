using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

/// <summary>Arka planda işi olmayan, yalnızca adaya sekme ekleyen modül.</summary>
internal sealed class SekmeModulu(Baglam baglam, AdaSekmesi _sekme) : IModul
{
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
        _sekme = new AdaSekmesi("sayac", Dil.C("Sayaç"), "\uE916", () => new SayacIcerik(_hizmet));
        baglam.SekmeEkle(_sekme);
        baglam.SayacHizmeti = _hizmet;
    }

    public void Durdur()
    {
        baglam.SayacHizmeti = null;
        if (_sekme is not null) baglam.SekmeCikar(_sekme);
        _hizmet?.Dispose();
    }
}

internal sealed class TelefonModulu(Baglam baglam) : IModul
{
    private TelefonHizmeti? _hizmet;
    private AdaSekmesi? _sekme;

    public void Baslat()
    {
        _hizmet = new TelefonHizmeti(baglam);
        _sekme = new AdaSekmesi("telefon", Dil.C("Telefon"), "\uE8EA", () => new TelefonIcerik(_hizmet)) { DosyaAl = Yolla };
        baglam.SekmeEkle(_sekme);
        baglam.TelefonaYolla = Yolla;
    }

    public void Durdur()
    {
        baglam.TelefonaYolla = null;
        if (_sekme is not null) baglam.SekmeCikar(_sekme);
        _hizmet?.Dispose();
    }

    private void Yolla(IEnumerable<string> dosyalar)
    {
        var l = dosyalar.Where(System.IO.File.Exists).ToList();
        if (l.Count == 0) { baglam.AdadaGoster(Dil.C("Klasör yollanamaz, içindeki dosyaları seç")); return; }
        if (_hizmet!.Yolla(l) is { } hata) baglam.AdadaGoster(hata);
        else baglam.SekmeIste("telefon");
    }
}

internal sealed class PanoModulu(Baglam baglam) : IModul
{
    private PanoIzleyici? _izleyici;
    private AdaSekmesi? _sekme;

    public void Baslat()
    {
        _izleyici = new PanoIzleyici { ParolaAtla = () => baglam.Bayrak("pano-parola") };
        _sekme = new AdaSekmesi("pano", Dil.C("Pano geçmişi"), "\uE77F", () => new PanoIcerik(_izleyici.Gecmis));
        baglam.SekmeEkle(_sekme);
    }

    public void Durdur()
    {
        if (_sekme is not null) baglam.SekmeCikar(_sekme);
        _izleyici?.Dispose();
    }
}

internal sealed class RafModulu : IModul
{
    private readonly DosyaRafi _raf = new(Yollar.Varsayilan.DosyaRafi);
    private readonly Baglam _baglam;
    private readonly AdaSekmesi _sekme;

    public RafModulu(Baglam baglam)
    {
        _baglam = baglam;
        _sekme = new AdaSekmesi("raf", Dil.C("Dosya rafı"), "\uE8B7", () => new RafIcerik(_raf, baglam)) { DosyaAl = _raf.Ekle };
    }

    public void Baslat() { _baglam.SekmeEkle(_sekme); _baglam.RafaKoy = _raf.Ekle; }
    public void Durdur() { _baglam.SekmeCikar(_sekme); _baglam.RafaKoy = null; }
}
