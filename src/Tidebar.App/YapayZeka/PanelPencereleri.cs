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

/// <summary>Sağ kenarın üstünde duran ince kulp. Claude limitinden kalanı gösterir: ince hâlde doluluk, imleç gelince yüzde. Tıklanınca panel açılır.</summary>
internal sealed class KulpPenceresi : KatmanPenceresi
{
    protected override string Parca => "panel";

    /// <summary>Büyütülmüş pencerelerin kapat düğmesinin altında kalacak kadar aşağıda.</summary>
    public const double Ust = 56;
    private const double Boy = 84, En = 76, Dar = 6;
    private readonly PanelModeli _model;
    private readonly Border _dolu = new() { Width = Dar - 2, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(2) };
    private readonly StackPanel _yazilar = new() { VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private bool _genis;

    public KulpPenceresi(Ekran ekran, Baglam baglam, PanelModeli model, Action<Ekran> ac) : base(ekran, baglam.Gorunum)
    {
        _model = model;
        Title = Dil.C("Tidebar yapay zekâ kulpu");
        var dugme = new Button { Opacity = 0, Cursor = Cursors.Hand, Focusable = false };
        AutomationProperties.SetName(dugme, Dil.C("Yapay zekâ paneli"));
        dugme.Click += (_, _) => ac(ekran);
        Govde.Child = new Grid { Children = { _dolu, _yazilar, dugme } };
        MouseEnter += (_, _) => { Genislet(true); _ = _model.LimitYenile(); };
        MouseLeave += (_, _) => Genislet(false);
        _model.PropertyChanged += Degisti;
        Genislet(false);
    }

    protected override void OnClosed(EventArgs e)
    {
        _model.PropertyChanged -= Degisti;
        base.OnClosed(e);
    }

    private void Degisti(object? s, System.ComponentModel.PropertyChangedEventArgs e) => Yaz();

    private void Genislet(bool genis)
    {
        _genis = genis;
        Yaz();
    }

    private void Yaz()
    {
        // Limit bilinmiyorsa kulp eskisi gibi yalnızca bir tutamaktır.
        var genis = _genis && _model.LimitVar;
        var az = _model.BesSaatVar ? _model.BesSaatAz : _model.HaftaAz;
        var kalan = _model.BesSaatVar ? _model.BesSaatKalan : _model.HaftaKalan;
        _dolu.Visibility = _model.LimitVar && !_genis ? Visibility.Visible : Visibility.Collapsed;
        _dolu.Height = Math.Max(4, (Boy - 4) * kalan / 100);
        _dolu.Margin = new Thickness(0, 0, 0, 1);
        _dolu.SetResourceReference(Border.BackgroundProperty, az ? "Uyari" : "Vurgu");
        _yazilar.Visibility = genis ? Visibility.Visible : Visibility.Collapsed;
        _yazilar.Children.Clear();
        if (genis && _model.BesSaatVar) Satir(_model.BesSaatYuzde, Dil.C("5 saat"), _model.BesSaatAz);
        if (genis && _model.HaftaVar) Satir(_model.HaftaYuzde, Dil.C("hafta"), _model.HaftaAz);
        // İpucu yüzdelerin üstünü örterdi; yalnızca yüzde yokken çıkar.
        ToolTip = _model.LimitVar ? null : Dil.C("Claude ve Gemini");
        AutomationProperties.SetHelpText(this, _model.Ozet);
        Yerles(genis ? En : _genis ? 14 : Dar);
    }

    private void Satir(string yuzde, string ad, bool az)
    {
        var y = new TextBlock { Text = yuzde, FontSize = 16, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
        y.SetResourceReference(TextBlock.ForegroundProperty, az ? "Uyari" : "Vurgu");
        _yazilar.Children.Add(y);
        _yazilar.Children.Add(new TextBlock { Text = ad, FontSize = 12, Opacity = 0.85, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, -2, 0, 1) });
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

    private void Yerles(double en) => SekilAyarla(En - en, 0, en, Boy, Math.Min(en / 2, 16));
}

/// <summary>Sağdan kayarak açılan panel. Her açılışta oluşturulur, odağı kaybedince kapanır.</summary>
internal sealed class PanelPenceresi : KatmanPenceresi
{
    protected override string Parca => "panel";

    private const double Genislik = 470, EnBoy = 760, KenarPayi = 12, AltPay = 90, KoseCapi = 22;
    private readonly Yay _kayma = new(Genislik + KenarPayi, sertlik: 340, sonum: 36) { Hedef = 0 };
    private readonly DispatcherTimer _yenileme = new() { Interval = TimeSpan.FromSeconds(20) };
    private readonly double _boy;
    private double _icerikBoyu;
    private bool _kapandi;

    public PanelPenceresi(Ekran ekran, Baglam baglam, PanelModeli model, bool sohbet) : base(ekran, baglam.Gorunum)
    {
        Title = Dil.C("Tidebar yapay zekâ paneli");
        AutomationProperties.SetName(this, Dil.C("Yapay zekâ paneli"));
        _boy = Math.Min(EnBoy, (ekran.CalismaAlani.Alt - ekran.CalismaAlani.Ust) / ekran.Olcek - KulpPenceresi.Ust - AltPay);
        // Panel içeriği kadar uzar, sığmazsa kaydırılır.
        var icerik = new PanelIcerigi(model, baglam, sohbet) { Width = Genislik - 2, MaxHeight = _boy - 2 };
        icerik.SizeChanged += (_, e) => { _icerikBoyu = e.NewSize.Height + 2; Yerles(); };
        Govde.Child = new Canvas { Children = { icerik } };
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

    private void Yerles() => SekilAyarla(Math.Max(0, _kayma.Deger), 0, Genislik, Math.Clamp(_icerikBoyu, 120, _boy), KoseCapi);
}
