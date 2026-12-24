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
    protected override string Parca => "menu";

    private const double DarEn = 660, IzgaraEni = 860, EnBoy = 680, UstPay = 60, KoseCapi = 24, IlkBoy = 120, ListesizBoy = 400;

    private readonly BaslatIcerigi _icerik;
    private readonly Yay _acilma;
    private double _boy, _en;
    private bool _tam;
    private readonly Baglam _baglam;
    private bool _kapandi;

    public BaslatPenceresi(Ekran ekran, Baglam baglam, UygulamaDeposu depo) : base(ekran, baglam.Gorunum)
    {
        Title = Dil.C("Tidebar başlat menüsü");
        AutomationProperties.SetName(this, Dil.C("Başlat menüsü"));
        _baglam = baglam;
        Olc(baglam.Ayarlar.Simdiki.BaslatGorunumu);
        _icerik = new BaslatIcerigi(baglam, depo, Kapan, IcerikEni, DuzenDegisti) { Height = _boy, Width = IcerikEni, VerticalAlignment = VerticalAlignment.Top };
        Govde.Child = _icerik;
        Govde.ClipToBounds = true;
        _acilma = new Yay(IlkBoy, sertlik: 380, sonum: 36) { Hedef = _boy };
        if (AnimasyonMotoru.HareketAzalt) _acilma.Atla(_boy);
        Yerles();

        Deactivated += (_, _) => Kapan();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
        Loaded += (_, _) => _icerik.Odaklan();
    }

    // Tam ekranda satırlar göz takip edemeyecek kadar uzamasın.
    private double IcerikEni => Math.Min(_en, 1160);

    private void Olc(BaslatGorunumu g)
    {
        var (en, boy) = (Ekran.CalismaAlani.Genislik / Ekran.Olcek, (Ekran.CalismaAlani.Alt - Ekran.CalismaAlani.Ust) / Ekran.Olcek - Pay);
        _tam = g == BaslatGorunumu.TamEkran;
        (_en, _boy) = _tam ? (en - 32, boy - 16) : (Math.Min(g == BaslatGorunumu.Izgara ? IzgaraEni : DarEn, en - 32), Math.Min(_baglam.Ayarlar.Simdiki.BaslatGizli.Contains("liste") ? ListesizBoy : EnBoy, boy - UstPay));
    }

    /// <summary>Alttaki dock'a bırakılan yer.</summary>
    private double Pay => _baglam.Ayarlar.Simdiki.DockKenar == DockKenar.Alt ? DockAlani.DockPenceresi.Pay(_baglam.Ayarlar.Simdiki) : 16;

    private void DuzenDegisti(BaslatGorunumu g)
    {
        Olc(g);
        (_icerik.Width, _icerik.Height) = (IcerikEni, _boy);
        _icerik.EnDegisti(IcerikEni);
        _acilma.Hedef = _boy;
        _acilma.Atla(_boy);
        Tasi();
        Yerles();
    }

    protected override bool Odaklanir => true;

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var orta = (Ekran.Alan.Sol + Ekran.Alan.Sag) / 2;
            var alt = Ekran.CalismaAlani.Alt - (int)(Pay * o);
            var yari = (int)(_en * o / 2);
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
        SekilAyarla(0, _boy - b, _en, b, KoseCapi);
    }
}
