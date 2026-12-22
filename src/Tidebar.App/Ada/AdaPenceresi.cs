using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ada;

/// <summary>Üstteki dinamik ada. Boştayken saati gösteren bir hap, üstüne gelince sekmeli karttır.</summary>
internal sealed class AdaPenceresi : KatmanPenceresi
{
    private const double Pay = 24, UstBosluk = 8;
    private static readonly Size Hap = new(132, 34), Kart = new(440, 232);
    private static readonly TimeSpan IletiSuresi = TimeSpan.FromSeconds(5);

    private readonly Baglam _baglam;
    private readonly Yay _en = new(Hap.Width), _boy = new(Hap.Height), _kose = new(Hap.Height / 2);
    private readonly Yay _acik = new(0, sertlik: 260, sonum: 30, esik: 0.002);
    private readonly TextBlock _saat = new() { FontSize = 14, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock _ileti = new() { FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, Visibility = Visibility.Collapsed };
    private readonly Grid _hapIcerik;
    private readonly DockPanel _kartIcerik;
    private readonly ContentControl _sekmeIcerigi = new() { Focusable = false };
    private readonly Dictionary<string, FrameworkElement> _icerikler = [];
    private readonly DispatcherTimer _gecikme = new();
    private readonly DispatcherTimer _iletiSonu = new() { Interval = IletiSuresi };
    private readonly Func<double, bool> _kare;
    private bool _buyuk;

    public AdaPenceresi(Ekran ekran, Baglam baglam, IReadOnlyList<AdaSekmesi> sekmeler) : base(ekran, baglam.Gorunum)
    {
        _baglam = baglam;
        Title = "Tidebar adası";
        AutomationProperties.SetName(Govde, "Dinamik ada");
        _kare = Kare;

        _hapIcerik = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Height = Hap.Height - 2,
            Children = { _saat, _ileti },
        };
        _saat.VerticalAlignment = _ileti.VerticalAlignment = VerticalAlignment.Center;
        // Ekran okuyucu yeni iletiyi kendiliğinden okusun.
        AutomationProperties.SetLiveSetting(_ileti, AutomationLiveSetting.Polite);

        var cubuk = new SekmeCubugu(Siralama.Uygula(sekmeler, baglam.Ayarlar.Simdiki.AdaSekmeSirasi, s => s.Kimlik));
        cubuk.Secildi += SekmeSecildi;
        cubuk.SiraDegisti += sira => baglam.Ayarlar.Degistir(a => a.AdaSekmeSirasi = [.. sira]);
        // Sekmeler sığmayınca tekerlekle yana kayar.
        var serit = new ScrollViewer
        {
            Content = cubuk,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Margin = new Thickness(16, 0, 16, 10),
        };
        serit.PreviewMouseWheel += (_, e) => { serit.ScrollToHorizontalOffset(serit.HorizontalOffset - e.Delta / 2.0); e.Handled = true; };
        DockPanel.SetDock(serit, Dock.Bottom);
        _kartIcerik = new DockPanel
        {
            Width = Kart.Width - 2,
            Height = Kart.Height - 2,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Visibility = Visibility.Collapsed,
            Children = { serit, _sekmeIcerigi },
        };
        cubuk.Sec(0);

        Govde.ClipToBounds = true;
        Govde.Child = new Grid { Children = { _hapIcerik, _kartIcerik } };
        Govde.MouseEnter += (_, _) => Planla(true, 110);
        Govde.MouseLeave += (_, _) => Planla(false, 320);
        _gecikme.Tick += (_, _) => GecikmeBitti();
        _iletiSonu.Tick += (_, _) => IletiyiKaldir();
        Saat.Dakika += SaatiYaz;
        baglam.HapDegisti += SaatiYaz;
        Yerles();
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var o = Ekran.Olcek;
            var en = (int)Math.Ceiling((Kart.Width + 2 * Pay) * o);
            var boy = (int)Math.Ceiling((Kart.Height + UstBosluk + Pay) * o);
            var sol = Ekran.Alan.Sol + (Ekran.Alan.Genislik - en) / 2;
            return new Dikdortgen(sol, Ekran.Alan.Ust, sol + en, Ekran.Alan.Ust + boy);
        }
    }

    /// <summary>Kısa bir iletiyi adada gösterir.</summary>
    public void IletiGoster(string metin)
    {
        _ileti.Text = metin;
        _ileti.Visibility = Visibility.Visible;
        _saat.Visibility = Visibility.Collapsed;
        _ileti.MaxWidth = Kart.Width - 40;
        _ileti.Measure(new Size(_ileti.MaxWidth, double.PositiveInfinity));
        _iletiSonu.Stop();
        _iletiSonu.Start();
        Hedefle();
    }

    protected override void OnClosed(EventArgs e)
    {
        Saat.Dakika -= SaatiYaz;
        _baglam.HapDegisti -= SaatiYaz;
        _gecikme.Stop();
        _iletiSonu.Stop();
        base.OnClosed(e);
    }

    private void SaatiYaz() => _saat.Text = _baglam.HapYazisi ?? DateTime.Now.ToString("HH:mm");

    private void IletiyiKaldir()
    {
        _iletiSonu.Stop();
        _ileti.Visibility = Visibility.Collapsed;
        _saat.Visibility = Visibility.Visible;
        Hedefle();
    }

    private void SekmeSecildi(AdaSekmesi s)
    {
        if (!_icerikler.TryGetValue(s.Kimlik, out var icerik)) _icerikler[s.Kimlik] = icerik = s.Olustur();
        _sekmeIcerigi.Content = icerik;
    }

    private void Planla(bool buyuk, int ms)
    {
        _gecikme.Stop();
        if (_buyuk == buyuk) return;
        _gecikme.Tag = buyuk;
        _gecikme.Interval = TimeSpan.FromMilliseconds(ms);
        _gecikme.Start();
    }

    private void GecikmeBitti()
    {
        _gecikme.Stop();
        // Sekme sürüklenirken imleç dışarı taşabilir; bırakılana kadar açık kal.
        if (_gecikme.Tag is false && Mouse.LeftButton == MouseButtonState.Pressed) { _gecikme.Start(); return; }
        _buyuk = _gecikme.Tag is true;
        Hedefle();
    }

    private void Hedefle()
    {
        var hapEni = _ileti.Visibility == Visibility.Visible ? Math.Max(Hap.Width, _ileti.DesiredSize.Width + 36) : Hap.Width;
        _en.Hedef = _buyuk ? Kart.Width : hapEni;
        _boy.Hedef = _buyuk ? Kart.Height : Hap.Height;
        _kose.Hedef = _buyuk ? 30 : Hap.Height / 2;
        _acik.Hedef = _buyuk ? 1 : 0;
        if (AnimasyonMotoru.HareketAzalt)
        {
            foreach (var y in (Yay[])[_en, _boy, _kose, _acik]) y.Atla(y.Hedef);
            Yerles();
        }
        else AnimasyonMotoru.Baslat(_kare, "ada");
    }

    private bool Kare(double saniye)
    {
        _en.Ilerle(saniye);
        _boy.Ilerle(saniye);
        _kose.Ilerle(saniye);
        _acik.Ilerle(saniye);
        Yerles();
        return !(_en.Durdu && _boy.Durdu && _kose.Durdu && _acik.Durdu);
    }

    private void Yerles()
    {
        var a = Math.Clamp(_acik.Deger, 0, 1);
        _hapIcerik.Opacity = 1 - Math.Min(1, a * 2.5);
        _kartIcerik.Opacity = Math.Max(0, a * 1.6 - 0.6);
        _kartIcerik.Visibility = a > 0.02 ? Visibility.Visible : Visibility.Collapsed;
        var kose = Math.Min(_kose.Deger, Math.Min(_en.Deger, _boy.Deger) / 2);
        SekilAyarla(Pay + (Kart.Width - _en.Deger) / 2, UstBosluk, _en.Deger, _boy.Deger, kose);
    }
}
