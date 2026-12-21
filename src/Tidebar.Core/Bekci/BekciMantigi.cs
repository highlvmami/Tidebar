namespace Tidebar.Core.Bekci;

public interface IBekciEylemleri
{
    void CubuguGizle();
    void CubuguGeriGetir();
    void UygulamayiBaslat(bool guvenliMod);
    void UygulamayiKapat();
    void BekcidenCik();
}

/// <summary>Bekçinin karar kuralları. Windows'a dokunmaz, bu yüzden testlerle denetlenir. Tek iş parçacığından çağrılır.</summary>
public sealed class BekciMantigi(IBekciEylemleri eylem, CokmeSayaci sayac, bool kisayolVar)
{
    private bool _gizlemeIstendi;
    private bool _gizli;
    private bool _duzgunKapaniyor;
    private int _kacanNabiz;

    public void IletiGeldi(string ileti)
    {
        switch (ileti)
        {
            case BekciProtokolu.Nabiz:
                _kacanNabiz = 0;
                GizlilikUygula();
                break;
            case BekciProtokolu.Gizle:
                _gizlemeIstendi = true;
                GizlilikUygula();
                break;
            case BekciProtokolu.Goster:
                _gizlemeIstendi = false;
                GizlilikUygula();
                break;
            case BekciProtokolu.Kapaniyor:
                _duzgunKapaniyor = true;
                _gizlemeIstendi = false;
                GizlilikUygula();
                break;
        }
    }

    /// <summary>Her nabız aralığında bir çağrılır.</summary>
    public void Tik()
    {
        _kacanNabiz++;
        GizlilikUygula();
    }

    /// <summary>Explorer yeniden başladı veya çubuğu kendisi gösterdi.</summary>
    public void CubukGorundu()
    {
        if (_gizli) eylem.CubuguGizle();
    }

    public void AcilCikis()
    {
        _gizlemeIstendi = false;
        _duzgunKapaniyor = true;
        // Durum ne olursa olsun geri getir: bayrak yanlışsa bile çubuk gelmeli.
        _gizli = false;
        eylem.CubuguGeriGetir();
        eylem.UygulamayiKapat();
        eylem.BekcidenCik();
    }

    public void UygulamaBitti(TimeSpan calismaSuresi)
    {
        _gizlemeIstendi = false;
        _gizli = false;
        eylem.CubuguGeriGetir();

        if (_duzgunKapaniyor)
        {
            sayac.Sifirla();
            eylem.BekcidenCik();
            return;
        }

        _kacanNabiz = 0;
        switch (sayac.Coktu(calismaSuresi))
        {
            case YenidenBaslatma.Normal: eylem.UygulamayiBaslat(guvenliMod: false); break;
            case YenidenBaslatma.GuvenliMod: eylem.UygulamayiBaslat(guvenliMod: true); break;
            default:
                sayac.Sifirla();
                eylem.BekcidenCik();
                break;
        }
    }

    private void GizlilikUygula()
    {
        var donuk = _kacanNabiz > BekciProtokolu.EnFazlaKacanNabiz;
        var gizle = _gizlemeIstendi && kisayolVar && !donuk;
        if (gizle == _gizli) return;
        _gizli = gizle;
        if (gizle) eylem.CubuguGizle(); else eylem.CubuguGeriGetir();
    }
}
