using System.Windows.Automation;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Native;

namespace Tidebar.App.HizliAyarlar;

/// <summary>Hızlı ayarların ayrı kapsüllerden oluşan görünümü.</summary>
internal sealed class HizliKapsulPenceresi : KapsulPenceresi
{
    private const double Genislik = 340, EnBoy = 560, KenarPayi = 14;
    private readonly double _dockPayi;
    private readonly HizliKapsuller _icerik;
    private readonly DispatcherTimer _yenileme = new() { Interval = TimeSpan.FromSeconds(2) };

    public HizliKapsulPenceresi(Ekran ekran, Baglam baglam) : base(ekran, baglam)
    {
        _dockPayi = DockAlani.DockPenceresi.Pay(baglam.Ayarlar.Simdiki);
        Title = Dil.C("Tidebar hızlı ayarlar");
        AutomationProperties.SetName(this, Dil.C("Hızlı ayarlar paneli"));
        _icerik = new HizliKapsuller(baglam, Kapan);
        Kur(_icerik, 29, () => _icerik.Kapsuller);
        _yenileme.Tick += async (_, _) => await _icerik.Yenile();
        Closed += (_, _) => _yenileme.Stop();
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, c) = (Ekran.Olcek, Ekran.CalismaAlani);
            var sag = c.Sag - (int)((KenarPayi - Pay) * o);
            var alt = c.Alt - (int)((_dockPayi - Pay) * o);
            return new Dikdortgen(sag - (int)((Genislik + 2 * Pay) * o), alt - (int)(EnBoy * o), sag, alt);
        }
    }

    public override async void Goster()
    {
        await _icerik.Yenile();
        base.Goster();
        _yenileme.Start();
    }
}
