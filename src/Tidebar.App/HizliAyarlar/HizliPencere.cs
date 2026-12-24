using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.HizliAyarlar;

/// <summary>Sağ altta açılan hızlı ayarlar. Her açılışta oluşturulur, odağı kaybedince kapanır.</summary>
internal sealed class HizliPencere : KatmanPenceresi
{
    protected override string Parca => "menu";

    private const double Genislik = 380, EnBoy = 680, KenarPayi = 12, KoseCapi = 22, IlkBoy = 80;

    private readonly double _dockPayi;
    private readonly HizliIcerik _icerik;
    private readonly Yay _acilma = new(IlkBoy, sertlik: 380, sonum: 36);
    private readonly DispatcherTimer _yenileme = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _kapandi;

    public HizliPencere(Ekran ekran, Baglam baglam) : base(ekran, baglam.Gorunum)
    {
        _dockPayi = DockAlani.DockPenceresi.Pay(baglam.Ayarlar.Simdiki);
        Title = Dil.C("Tidebar hızlı ayarlar");
        AutomationProperties.SetName(this, Dil.C("Hızlı ayarlar paneli"));
        _icerik = new HizliIcerik(baglam, Kapan) { Width = Genislik - 2 };
        // Yükseklik içeriğe göre: pil, parlaklık veya Bluetooth olmayan bilgisayarda panel kısalır.
        _icerik.SizeChanged += (_, e) => BoyAyarla(e.NewSize.Height);
        // Tuval içeriği sınırsız ölçer; yoksa içerik açılıştaki küçük boya sıkışıp öyle kalır.
        Govde.Child = new Canvas { Children = { _icerik } };
        Govde.ClipToBounds = true;
        Yerles();
        Deactivated += (_, _) => Kapan();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
        _yenileme.Tick += async (_, _) => await _icerik.Yenile();
    }

    protected override bool Odaklanir => true;

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var sag = Ekran.CalismaAlani.Sag - (int)(KenarPayi * o);
            var alt = Ekran.CalismaAlani.Alt - (int)(_dockPayi * o);
            return new Dikdortgen(sag - (int)(Genislik * o), alt - (int)(EnBoy * o), sag, alt);
        }
    }

    public async void Goster()
    {
        Show();
        Activate();
        _yenileme.Start();
        await _icerik.Yenile();
    }

    public void Kapan()
    {
        if (_kapandi) return;
        _kapandi = true;
        _yenileme.Stop();
        Close();
    }

    private void BoyAyarla(double boy)
    {
        _acilma.Hedef = Math.Min(boy + 2, EnBoy);
        if (AnimasyonMotoru.HareketAzalt) { _acilma.Atla(_acilma.Hedef); Yerles(); }
        else AnimasyonMotoru.Baslat(Kare, "hizli-ayarlar");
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
        var b = Math.Min(_acilma.Deger, EnBoy);
        SekilAyarla(0, EnBoy - b, Genislik, b, KoseCapi);
    }
}
