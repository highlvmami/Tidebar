using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.BaslatMenusu;

/// <summary>Dock'un üstünde açılan başlat menüsü. Her açılışta oluşturulur, odağı kaybedince kapanır.</summary>
internal sealed class BaslatPenceresi : KatmanPenceresi
{
    private const double Genislik = 660, EnBoy = 680, DockPayi = 88, UstPay = 60, KoseCapi = 24, IlkBoy = 120;

    private readonly BaslatIcerigi _icerik;
    private readonly Yay _acilma;
    private readonly double _boy;
    private bool _kapandi;

    public BaslatPenceresi(Ekran ekran, Baglam baglam, UygulamaDeposu depo) : base(ekran, baglam.Gorunum)
    {
        Title = "Tidebar başlat menüsü";
        AutomationProperties.SetName(this, "Başlat menüsü");
        _boy = Math.Min(EnBoy, (ekran.CalismaAlani.Alt - ekran.CalismaAlani.Ust) / ekran.Olcek - DockPayi - UstPay);
        _icerik = new BaslatIcerigi(baglam, depo, Kapan) { Height = _boy, VerticalAlignment = VerticalAlignment.Top };
        Govde.Child = _icerik;
        Govde.ClipToBounds = true;
        _acilma = new Yay(IlkBoy, sertlik: 380, sonum: 36) { Hedef = _boy };
        if (AnimasyonMotoru.HareketAzalt) _acilma.Atla(_boy);
        Yerles();

        Deactivated += (_, _) => Kapan();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
        Loaded += (_, _) => _icerik.Odaklan();
    }

    protected override bool Odaklanir => true;

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var orta = (Ekran.Alan.Sol + Ekran.Alan.Sag) / 2;
            var alt = Ekran.CalismaAlani.Alt - (int)(DockPayi * o);
            var yari = (int)(Genislik * o / 2);
            return new Dikdortgen(orta - yari, alt - (int)Math.Ceiling(_boy * o), orta + yari, alt);
        }
    }

    public void Goster()
    {
        Show();
        Activate();
        if (!_acilma.Durdu) AnimasyonMotoru.Baslat(Kare, "baslat");
    }

    /// <summary>Kapanırken Deactivated yeniden gelir; ikinci Close hata verir.</summary>
    public void Kapan()
    {
        if (_kapandi) return;
        _kapandi = true;
        Close();
    }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _acilma.Ilerle(saniye);
        Yerles();
        return !_acilma.Durdu;
    }

    private void Yerles()
    {
        var b = Math.Min(_acilma.Deger, _boy);
        SekilAyarla(0, _boy - b, Genislik, b, KoseCapi);
    }
}
