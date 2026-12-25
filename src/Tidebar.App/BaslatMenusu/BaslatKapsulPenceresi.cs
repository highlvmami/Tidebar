using System.Windows.Automation;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.BaslatMenusu;

/// <summary>Dock'un hemen üstünde duran küçük Başlat: ikon kartı ve altında arama kapsülü.</summary>
internal sealed class BaslatKapsulPenceresi : KapsulPenceresi
{
    private const double EnBoy = 640;
    private readonly Baglam _baglam;

    public BaslatKapsulPenceresi(Ekran ekran, Baglam baglam, UygulamaDeposu depo) : base(ekran, baglam)
    {
        _baglam = baglam;
        Title = Dil.C("Tidebar başlat menüsü");
        AutomationProperties.SetName(this, Dil.C("Başlat menüsü"));
        var icerik = new BaslatIcerigi(baglam, depo, Kapan, BaslatIcerigi.KapsulEni, _ => { }, kapsullu: true);
        Kur(icerik, 24, () => icerik.Kapsuller);
        Loaded += (_, _) => icerik.Odaklan();
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, a) = (Ekran.Olcek, _baglam.Ayarlar.Simdiki);
            var orta = (Ekran.Alan.Sol + Ekran.Alan.Sag) / 2;
            var alt = Ekran.CalismaAlani.Alt - (int)(((a.DockKenar == DockKenar.Alt ? DockAlani.DockPenceresi.Pay(a) : 16) - Pay) * o);
            var yari = (int)((BaslatIcerigi.AramaEni / 2 + Pay) * o);
            return new Dikdortgen(orta - yari, alt - (int)(EnBoy * o), orta + yari, alt);
        }
    }
}
