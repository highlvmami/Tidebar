using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.YapayZeka;

/// <summary>Sağ kenarın üstünde duran ince kulp. Tıklanınca panel açılır.</summary>
internal sealed class KulpPenceresi : KatmanPenceresi
{
    /// <summary>Büyütülmüş pencerelerin kapat düğmesinin altında kalacak kadar aşağıda.</summary>
    public const double Ust = 56;
    private const double Boy = 76, En = 14, Dar = 5;

    public KulpPenceresi(Ekran ekran, Baglam baglam, Action<Ekran> ac) : base(ekran, baglam.Gorunum)
    {
        Title = Dil.C("Tidebar yapay zekâ kulpu");
        var dugme = new Button { Opacity = 0, Cursor = Cursors.Hand, Focusable = false };
        AutomationProperties.SetName(dugme, Dil.C("Yapay zekâ paneli"));
        dugme.Click += (_, _) => ac(ekran);
        Govde.Child = dugme;
        ToolTip = Dil.C("Claude ve Gemini");
        MouseEnter += (_, _) => Yerles(En);
        MouseLeave += (_, _) => Yerles(Dar);
        Yerles(Dar);
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var ust = Ekran.CalismaAlani.Ust + (int)(Ust * o);
            return new Dikdortgen(Ekran.CalismaAlani.Sag - (int)(En * o), ust, Ekran.CalismaAlani.Sag, ust + (int)(Boy * o));
        }
    }

    private void Yerles(double en) => SekilAyarla(En - en, 0, en, Boy, en / 2);
}

/// <summary>Sağdan kayarak açılan panel. Her açılışta oluşturulur, odağı kaybedince kapanır.</summary>
internal sealed class PanelPenceresi : KatmanPenceresi
{
    private const double Genislik = 380, EnBoy = 760, KenarPayi = 12, AltPay = 90, KoseCapi = 22;
    private readonly Yay _kayma = new(Genislik + KenarPayi, sertlik: 340, sonum: 36) { Hedef = 0 };
    private readonly DispatcherTimer _yenileme = new() { Interval = TimeSpan.FromSeconds(20) };
    private readonly double _boy;
    private bool _kapandi;

    public PanelPenceresi(Ekran ekran, Baglam baglam, PanelModeli model) : base(ekran, baglam.Gorunum)
    {
        Title = Dil.C("Tidebar yapay zekâ paneli");
        AutomationProperties.SetName(this, Dil.C("Yapay zekâ paneli"));
        _boy = Math.Min(EnBoy, (ekran.CalismaAlani.Alt - ekran.CalismaAlani.Ust) / ekran.Olcek - KulpPenceresi.Ust - AltPay);
        Govde.Child = new PanelIcerigi(model) { Width = Genislik - 2, Height = _boy - 2, HorizontalAlignment = HorizontalAlignment.Left };
        Govde.ClipToBounds = true;
        if (AnimasyonMotoru.HareketAzalt) _kayma.Atla(0);
        Yerles();
        Deactivated += (_, _) => Kapan();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
        _yenileme.Tick += async (_, _) => await model.Yenile();
        _yenileme.Start();
    }

    protected override bool Odaklanir => true;

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var ust = Ekran.CalismaAlani.Ust + (int)(KulpPenceresi.Ust * o);
            return new Dikdortgen(Ekran.CalismaAlani.Sag - (int)((Genislik + KenarPayi) * o), ust, Ekran.CalismaAlani.Sag, ust + (int)Math.Ceiling(_boy * o));
        }
    }

    public void Goster()
    {
        Show();
        Activate();
        if (!_kayma.Durdu) AnimasyonMotoru.Baslat(Kare, "yapay-zeka");
    }

    public void Kapan()
    {
        if (_kapandi) return;
        _kapandi = true;
        _yenileme.Stop();
        Close();
    }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _kayma.Ilerle(saniye);
        Yerles();
        return !_kayma.Durdu;
    }

    private void Yerles() => SekilAyarla(Math.Max(0, _kayma.Deger), 0, Genislik, _boy, KoseCapi);
}
