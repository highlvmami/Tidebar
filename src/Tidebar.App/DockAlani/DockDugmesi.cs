using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.App.Gorsel;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'taki tek düğme. Boyutunu yayı belirler, yerini dock penceresi ayarlar.</summary>
internal sealed class DockDugmesi : Button
{
    internal static readonly ControlTemplate BosSablon = SablonOlustur();
    private readonly StackPanel _gosterge = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false };
    private (int, bool, DockGosterge)? _gostergeHali;

    private DockDugmesi(string kimlik, string ad, double boyut, UIElement gorsel)
    {
        Kimlik = kimlik;
        Boyut = new Yay(boyut, sertlik: 420, sonum: 36);
        Template = BosSablon;
        Focusable = false;
        SetBinding(ForegroundProperty, new System.Windows.Data.Binding(nameof(Foreground)) { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Window), 1) });
        Cursor = Cursors.Hand;
        _kok = new Grid { Background = Brushes.Transparent, Children = { _hale, gorsel, _gosterge } };
        Content = _kok;
        RenderTransform = _zipla;
        AdAyarla(ad);
    }

    public string Kimlik { get; }
    public string Ad { get; private set; } = "";
    public Yay Boyut { get; }
    public DockOgesi? Oge { get; private set; }

    /// <summary>Enin boya oranı; saat gibi bilgi kutuları ikondan geniştir.</summary>
    public double Oran { get; private init; } = 1;
    public bool Ayrac { get; private init; }
    /// <summary>Çizgisi olmayan ayraç: iki kapsülün arası.</summary>
    public bool Bosluk { get; private init; }
    /// <summary>Klasör düğmesinde klasörün kendisi.</summary>
    public DockKlasoru? Klasoru { get; private init; }
    /// <summary>Sıra değişince eski yerinden yenisine kayması.</summary>
    public Yay Kay { get; } = new(0, sertlik: 380, sonum: 32);
    /// <summary>Dock ortaya çıkarken ikonun ekran kenarına doğru uzaklığı.</summary>
    public Yay Gel { get; } = new(0, sertlik: 420, sonum: 24);
    private double _gelBekle;
    private readonly Grid _kok;

    /// <summary>Düğmeleri kenardan sırayla getirir.</summary>
    public static void SiraylaGetir(IReadOnlyList<DockDugmesi> l, double uzaklik)
    {
        var ara = Math.Min(0.03, 0.32 / Math.Max(1, l.Count));
        for (var i = 0; i < l.Count; i++) { l[i].Gel.Atla(uzaklik); l[i]._gelBekle = 0.02 + i * ara; }
    }

    /// <returns>Hareket sürüyor mu.</returns>
    public bool GelIlerle(double saniye)
    {
        if (_gelBekle > 0)
        {
            _gelBekle -= saniye;
            if (_gelBekle > 0) return true;
            Gel.Hedef = 0;
        }
        Gel.Ilerle(saniye);
        return !Gel.Durdu;
    }

    public void Boyla(double ikon) => (Width, Height) = (ikon * Oran, ikon + AltPay);

    /// <summary>Bütün ikonların arkasındaki ortak kutu.</summary>
    private static Viewbox KutuCiz(double kose, UIElement? ic = null)
    {
        var b = new Border { Width = 46, Height = 46, CornerRadius = new CornerRadius(kose), BorderThickness = new Thickness(1), Child = ic };
        b.SetResourceReference(Border.BackgroundProperty, "Ortu26");
        b.SetResourceReference(Border.BorderBrushProperty, "Ortu1A");
        return new Viewbox { Margin = new Thickness(0, 0, 0, AltPay), Child = b };
    }

    public void Kutula(double kose) => _kok.Children.Insert(0, KutuCiz(kose));

    private Border? _baloncuk, _ses;
    private TextBlock? _sesSimgesi;

    /// <summary>Noktanın kapladığı alt boşluk; ikon bunun üstünde durur.</summary>
    public const double AltPay = 9;
    private const double SimgeBoyu = 25;

    private TextBlock? _simge;
    private FrameworkElement? _golge, _yansima, _toz;
    private readonly Ellipse _hale = new() { IsHitTestVisible = false, Opacity = 0, Margin = new Thickness(-5, -5, -5, AltPay - 5), Fill = new RadialGradientBrush([new(Color.FromArgb(230, 255, 70, 50), 0.35), new(Color.FromArgb(0, 255, 70, 50), 1)]) };
    private readonly TranslateTransform _zipla = new();

    /// <summary>Simgeli düğmede yazıyı ve büyüklüğü değiştirir (çöp kutusu doldukça şişer).</summary>
    /// <param name="vurgulu">Açık duran bir anahtar vurgu renginde görünür.</param>
    public void SimgeYaz(string simge, string ad, double sisme = 1, bool vurgulu = false)
    {
        if (_simge is not null)
        {
            _simge.Text = simge;
            _simge.Boy = SimgeBoyu * sisme;
            if (vurgulu) _simge.SetResourceReference(TextBlock.ForegroundProperty, "VurguYazi"); else _simge.ClearValue(TextBlock.ForegroundProperty);
        }
        AdAyarla(ad);
    }

    public void Sus(bool golge, bool toz, double yuk, (double Kaydir, double Uza) gunes)
    {
        // Gölge güneşle birlikte sabah bir yana, akşam öbür yana uzar.
        if (_golge is not null) _golge.RenderTransform = new TransformGroup { Children = { new ScaleTransform(gunes.Uza, 1, 20, 4), new TranslateTransform(gunes.Kaydir * 13, 0) } };
        if (_golge is not null) _golge.Visibility = golge ? Visibility.Visible : Visibility.Collapsed;
        if (_yansima is not null) _yansima.Visibility = golge ? Visibility.Visible : Visibility.Collapsed;
        if (_toz is not null) _toz.Visibility = toz ? Visibility.Visible : Visibility.Collapsed;
        _hale.Opacity = yuk < 0.08 ? 0 : Math.Min(0.9, yuk * 1.4);
    }

    /// <summary>Uygulama açılırken birkaç kez zıplar.</summary>
    public void Zipla()
    {
        var a = new System.Windows.Media.Animation.DoubleAnimation(0, -20, Hareket.Sure(260))
        {
            AutoReverse = true, RepeatBehavior = new(3), EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut },
        };
        _zipla.BeginAnimation(TranslateTransform.YProperty, a);
    }

    /// <summary>Kapsülün içindeki düğme: ikon kenara değmesin diye biraz küçülür, kapsülden taşan gölge ve yansıma çizilmez.</summary>
    public void Kapsulde()
    {
        if (Ayrac) return;
        _kapsulde = true;
        _gosterge.Margin = new Thickness(0, 0, 0, 3);
        foreach (var e in (FrameworkElement?[])[_golge, _yansima]) if (e is not null) e.Visibility = Visibility.Collapsed;
        (_golge, _yansima) = (null, null);
        if (Oge is not null && _kok.Children[1] is FrameworkElement g) g.Margin = new Thickness(1.5, 0.5, 1.5, 2.5);
    }
    private bool _kapsulde;

    /// <summary>İkonun arkasındaki ayrı baloncuk.</summary>
    public void Baloncuk(bool acik)
    {
        if (acik == _baloncuk is not null || Ayrac) return;
        if (!acik) { _kok.Children.Remove(_baloncuk); _baloncuk = null; return; }
        _baloncuk = new Border { Margin = new Thickness(-4, -4, -4, AltPay - 4), Kose = 15, Opacity = 0.86, BorderThickness = new Thickness(1) };
        _baloncuk.SetResourceReference(Border.BackgroundProperty, "Zemin");
        _baloncuk.SetResourceReference(Border.BorderBrushProperty, "Ortu33");
        _kok.Children.Insert(0, _baloncuk);
    }

    /// <summary>Ses çalan uygulamanın köşesindeki hoparlör. Tıklayınca susar, üstünde tekerlek sesi ayarlar.</summary>
    public void SesYaz(bool var, bool sessiz, Action sustur)
    {
        if (!var) { if (_ses is not null) { _kok.Children.Remove(_ses); _ses = null; } return; }
        if (_ses is null)
        {
            _sesSimgesi = new TextBlock { FontFamily = (FontFamily)Application.Current.FindResource("Simgeler"), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _sesSimgesi.SetResourceReference(TextBlock.ForegroundProperty, "Metin");
            _ses = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -4, -4, 0), Child = _sesSimgesi, ToolTip = Dil.C("Tıkla: sustur. Tekerlek: sesini ayarla.") };
            _ses.SetResourceReference(Border.BackgroundProperty, "Zemin");
            _ses.SetResourceReference(Border.BorderBrushProperty, "Vurgu");
            _ses.PreviewMouseLeftButtonDown += (_, e) => { e.Handled = true; sustur(); };
            _kok.Children.Add(_ses);
        }
        _sesSimgesi!.Text = sessiz ? "\uE74F" : "\uE767";
    }

    private Grid? _halka;
    private TextBlock? _halkaSayisi;

    /// <summary>İndirme sürerken ikonun çevresinde dönen yay ve köşede indirme sayısı.</summary>
    public void Indiriyor(int adet)
    {
        if (adet == 0) { if (_halka is not null) { _kok.Children.Remove(_halka); _halka = null; } return; }
        if (_halka is null)
        {
            var yay = new Path { Data = Geometry.Parse("M23,3 A20,20 0 1 1 3,23"), StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            yay.SetResourceReference(Shape.StrokeProperty, "Vurgu");
            var don = new RotateTransform(0, 23, 23);
            yay.RenderTransform = don;
            if (!Tidebar.Render.AnimasyonMotoru.HareketAzalt)
            {
                var a = new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.6)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
                System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(a, 24);
                don.BeginAnimation(RotateTransform.AngleProperty, a);
            }
            _halkaSayisi = new TextBlock { FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _halkaSayisi.SetResourceReference(TextBlock.ForegroundProperty, "Zemin");
            var rozet = new Border { MinWidth = 17, Height = 17, Padding = new Thickness(4, 0, 4, 0), CornerRadius = new CornerRadius(8.5), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Child = _halkaSayisi };
            rozet.SetResourceReference(Border.BackgroundProperty, "Vurgu");
            _halka = new Grid { IsHitTestVisible = false, Children = { new Viewbox { Margin = new Thickness(0, 0, 0, AltPay), Child = new Canvas { Width = 46, Height = 46, Children = { yay } } }, rozet } };
            _kok.Children.Add(_halka);
        }
        _halkaSayisi!.Text = adet.ToString();
    }

    public bool SesUstunde => _ses?.IsMouseOver == true;

    public static DockDugmesi AyracYap(string kimlik)
    {
        var cizgi = new Rectangle { Width = 2, RadiusX = 1, RadiusY = 1, Margin = new Thickness(0, 6, 0, AltPay + 6), HorizontalAlignment = HorizontalAlignment.Center };
        cizgi.SetResourceReference(Shape.FillProperty, "Ortu38");
        return new DockDugmesi(kimlik, Dil.C("Ayraç"), 14, cizgi) { Ayrac = true, _cizgi = cizgi };
    }
    private Rectangle? _cizgi;

    /// <summary>Kapsüllerin arası. Neredeyse saydamdır, imleç aradan geçerken dock'tan çıkmış sayılmaz.</summary>
    public static DockDugmesi BoslukYap(string kimlik)
    {
        var d = new DockDugmesi(kimlik, "", 14, new Grid()) { Ayrac = true, Bosluk = true, Cursor = Cursors.Arrow };
        d._kok.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        return d;
    }

    /// <summary>Yandaki dock'ta ayraç yatay durur.</summary>
    public void AyracYonu(bool dikey)
    {
        if (_cizgi is null) return;
        (_cizgi.Width, _cizgi.Height, _cizgi.Margin) = dikey ? (double.NaN, 2d, new Thickness(6, 0, 6, 0)) : (2d, double.NaN, new Thickness(0, 6, 0, AltPay + 6));
        (_cizgi.HorizontalAlignment, _cizgi.VerticalAlignment) = dikey ? (HorizontalAlignment.Stretch, VerticalAlignment.Center) : (HorizontalAlignment.Center, VerticalAlignment.Stretch);
    }

    /// <summary>Saat, hava, pil ve şarkı kutusu. Yazılar ikonla birlikte büyür.</summary>
    public static DockDugmesi Kutu(string kimlik, double oran, double boyut)
    {
        var ust = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 46 * oran - 8 };
        var alt = new TextBlock { FontSize = 11, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 46 * oran - 8 };
        return new DockDugmesi(kimlik, "", boyut, new Viewbox { StretchDirection = StretchDirection.Both, Margin = new Thickness(0, 0, 0, AltPay), Child = new Grid { Width = 46 * oran, Height = 46, Children = { new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { ust, alt } } } } }) { Oran = oran, _ust = ust, _alt = alt };
    }
    private TextBlock? _ust, _alt;

    /// <summary>Saat, ağ, ses ve pil tek parçada.</summary>
    public static DockDugmesi Durum(string kimlik, double boyut)
    {
        TextBlock Simge(double boy) => new() { FontFamily = (FontFamily)Application.Current.FindResource("Simgeler"), FontSize = boy, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0) };
        var (ag, ses, pil) = (Simge(19), Simge(19), Simge(22));
        var saat = new TextBlock { FontSize = 18, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right };
        var gun = new TextBlock { FontSize = 13, Opacity = 0.82, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, -2, 0, 0) };
        var satir = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { ag, ses, pil, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), Children = { saat, gun } } } };
        return new DockDugmesi(kimlik, "", boyut, new Viewbox { Margin = new Thickness(0, 0, 0, AltPay), Child = new Grid { Width = 46 * DurumOrani, Height = 46, Children = { satir } } }) { Oran = DurumOrani, _ust = saat, _alt = gun, _simgeler = [ag, ses, pil] };
    }
    private const double DurumOrani = 3.7, AkilliOrani = 4.1;
    private TextBlock[] _simgeler = [];

    public void DurumYaz(string ag, string ses, string? pil, string saat, string gun, string ad)
    {
        (_simgeler[0].Text, _simgeler[1].Text, _simgeler[2].Text) = (ag, ses, pil ?? "");
        _simgeler[2].Visibility = pil is null ? Visibility.Collapsed : Visibility.Visible;
        (_ust!.Text, _alt!.Text) = (saat, gun);
        AdAyarla(ad);
    }

    /// <summary>O an en gerekli bilgi: süren iş, çalan şarkı veya sıradaki ders.</summary>
    public static DockDugmesi Akilli(string kimlik, double boyut)
    {
        var simge = new TextBlock { FontFamily = (FontFamily)Application.Current.FindResource("Simgeler"), FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var kapak = new Border { Width = 38, Height = 38, Kose = 10, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 10, 0), Background = Palet.OrtuFircasi(38), Child = simge };
        const double yer = 46 * AkilliOrani - 58;
        var ust = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, Width = yer };
        var alt = new TextBlock { FontSize = 13, Opacity = 0.82, TextTrimming = TextTrimming.CharacterEllipsis, Width = yer, Margin = new Thickness(0, -1, 0, 0) };
        var satir = new StackPanel { Orientation = Orientation.Horizontal, Children = { kapak, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { ust, alt } } } };
        return new DockDugmesi(kimlik, "", boyut, new Viewbox { Margin = new Thickness(0, 0, 0, AltPay), Child = new Grid { Width = 46 * AkilliOrani, Height = 46, Children = { satir } } }) { Oran = AkilliOrani, _ust = ust, _alt = alt, _simgeler = [simge], _kapakYeri = kapak };
    }
    private Border? _kapakYeri;

    public void AkilliYaz(string simge, ImageSource? kapak, string ust, string alt)
    {
        _simgeler[0].Text = kapak is null ? simge : "";
        _kapakYeri!.Background = kapak is null ? Palet.OrtuFircasi(38) : new ImageBrush(kapak) { Stretch = Stretch.UniformToFill };
        (_ust!.Text, _alt!.Text) = (ust, alt);
        _alt.Visibility = alt.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        AdAyarla(alt.Length == 0 ? ust : $"{ust}, {alt}");
    }

    public void KutuYaz(string ust, string alt, string ad, bool simge = false)
    {
        if (_ust is null) return;
        _ust.FontFamily = simge ? (FontFamily)Application.Current.FindResource("Simgeler") : FontFamily;
        (_ust.Text, _alt!.Text) = (ust, alt);
        AdAyarla(ad);
    }

    /// <summary>Kapağı açılan çöp kutusu.</summary>
    public static DockDugmesi Cop(string kimlik, double boyut)
    {
        var don = new RotateTransform(0, 34.5, 14);
        var sis = new ScaleTransform(1, 1, 23, 24);
        var govde = new Path { Data = Geometry.Parse("M13.5,17.5 L15.4,35.6 Q15.7,38 18,38 L28,38 Q30.3,38 30.6,35.6 L32.5,17.5 M20,22.5 L20.7,33 M26,22.5 L25.3,33") };
        var kapak = new Path { Data = Geometry.Parse("M11.5,14 L34.5,14 M18.8,14 L18.8,11 Q18.8,9 20.8,9 L25.2,9 Q27.2,9 27.2,11 L27.2,14"), RenderTransform = don };
        var d = new DockDugmesi(kimlik, Dil.C("Çöp kutusu"), boyut, new Viewbox { Margin = new Thickness(3, 3, 3, AltPay + 3), Child = new Canvas { Width = 46, Height = 46, RenderTransform = sis, Children = { govde, kapak } } }) { _kapak = don, _sis = sis };
        foreach (var p in (Path[])[govde, kapak])
        {
            (p.StrokeThickness, p.StrokeStartLineCap, p.StrokeEndLineCap, p.StrokeLineJoin) = (2.2, PenLineCap.Round, PenLineCap.Round, PenLineJoin.Round);
            p.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = d });
        }
        return d;
    }
    private RotateTransform? _kapak;
    private ScaleTransform? _sis;
    private bool _kapakAcik;

    public void CopYaz(string ad, double sisme) { _sis!.ScaleX = _sis.ScaleY = sisme; AdAyarla(ad); }

    public void KapakAc(bool acik)
    {
        if (_kapak is null || _kapakAcik == acik) return;
        _kapakAcik = acik;
        var hedef = acik ? 38 : 0;
        if (Tidebar.Render.AnimasyonMotoru.HareketAzalt) { _kapak.BeginAnimation(RotateTransform.AngleProperty, null); _kapak.Angle = hedef; }
        else _kapak.BeginAnimation(RotateTransform.AngleProperty, new System.Windows.Media.Animation.DoubleAnimation(hedef, TimeSpan.FromMilliseconds(acik ? 260 : 340)) { EasingFunction = acik ? new System.Windows.Media.Animation.BackEase { Amplitude = 0.6 } : new System.Windows.Media.Animation.BounceEase { Bounces = 2, Bounciness = 4 } });
    }

    public static DockDugmesi Klasor(DockKlasoru klasor, string kimlik, IEnumerable<ImageSource?> ikonlar, double boyut)
    {
        var izgara = new System.Windows.Controls.Primitives.UniformGrid { Rows = 2, Columns = 2, Margin = new Thickness(5) };
        foreach (var i in ikonlar.Take(4)) izgara.Children.Add(new Image { Source = i, Margin = new Thickness(1.5) });
        return new DockDugmesi(kimlik, klasor.Ad, boyut, new Border { Child = izgara, Kose = 11, Background = Gorsel.Palet.OrtuFircasi(60), Margin = new Thickness(2, 2, 2, AltPay) }) { Klasoru = klasor };
    }

    /// <param name="simge">Windows simge yazı tipindeki karakter. null ise dört noktalı Başlat simgesi çizilir.</param>
    public static DockDugmesi Simgeli(string kimlik, string ad, string? simge, double boyut)
    {
        if (simge is null)
        {
            var noktalar = new Path { Data = Geometry.Parse("M12,17a5,5 0 1 0 10,0a5,5 0 1 0 -10,0 M24,17a5,5 0 1 0 10,0a5,5 0 1 0 -10,0 M12,29a5,5 0 1 0 10,0a5,5 0 1 0 -10,0 M24,29a5,5 0 1 0 10,0a5,5 0 1 0 -10,0") };
            var d = new DockDugmesi(kimlik, ad, boyut, new Viewbox { Child = new Canvas { Width = 46, Height = 46, Children = { noktalar } }, Margin = new Thickness(0, 0, 0, AltPay) });
            noktalar.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = d });
            return d;
        }
        var yazi = new TextBlock
        {
            Text = simge, FontFamily = (FontFamily)Application.Current.FindResource("Simgeler"), FontSize = SimgeBoyu,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        return new DockDugmesi(kimlik, ad, boyut, new Viewbox { Child = new Grid { Width = 46, Height = 46, Children = { yazi } }, Margin = new Thickness(0, 0, 0, AltPay) }) { _simge = yazi };
    }

    /// <param name="kutu">Ortak kutunun köşesi, 46 birimlik ikona göre. null: ikon kutusuz durur.</param>
    public static DockDugmesi Uygulama(DockOgesi oge, double boyut, double? kutu)
    {
        UIElement gorsel;
        FrameworkElement? golge = null, yansima = null, toz = null;
        if (IkonDeposu.Al(oge.Yol) is { } ikon)
        {
            var resim = new Image { Source = ikon, Margin = new Thickness(2, 2, 2, AltPay) };
            RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.HighQuality);
            golge = new Ellipse { Height = 9, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(3, 0, 3, AltPay - 5), Visibility = Visibility.Collapsed, Fill = new RadialGradientBrush([new(Color.FromArgb(150, 0, 0, 0), 0), new(Color.FromArgb(0, 0, 0, 0), 1)]) };
            if (kutu is { } kose)
            {
                // Kendisi kare olan ikon kutuyu doldurur, ötekiler ortasında durur.
                var kare = IkonDeposu.KareMi(oge.Yol);
                resim.Margin = new Thickness(kare ? 0 : 6);
                toz = TozOlustur(ikon);
                toz.Margin = resim.Margin;
                var ic = new Grid { Children = { resim, toz } };
                if (kare) ic.Clip = new RectangleGeometry(new Rect(0, 0, 44, 44), Math.Max(0, kose - 1), Math.Max(0, kose - 1));
                // Kutu yarı saydam olduğu için gölge altında değil, hemen aşağısında durur.
                (golge.Height, golge.Margin) = (7, new Thickness(3, 0, 3, AltPay - 7));
                gorsel = new Grid { Children = { golge, KutuCiz(kose, ic) } };
                return Bitir();
            }
            yansima = new Rectangle { Height = AltPay - 1, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(2, 0, 2, 0), Opacity = 0.28, Visibility = Visibility.Collapsed, Fill = new ImageBrush(ikon) { Viewbox = new Rect(0, 0.8, 1, 0.2), RelativeTransform = new ScaleTransform(1, -1, 0.5, 0.5) } };
            toz = TozOlustur(ikon);
            gorsel = new Grid { Children = { golge, resim, yansima, toz } };
        }
        else
        {
            gorsel = new Viewbox { Margin = new Thickness(6, 6, 6, AltPay), Child = new TextBlock { Text = oge.Ad[..1].ToUpper(), FontWeight = FontWeights.Bold } };
        }
        return Bitir();

        DockDugmesi Bitir() => new(oge.Yol, oge.Ad, boyut, gorsel) { _golge = golge, _yansima = yansima, _toz = toz, Oge = oge };
    }

    public void Guncelle(DockOgesi oge, bool onde, DockGosterge bicim)
    {
        Oge = oge;
        var acik = oge.Pencereler.Count;
        if (_gostergeHali != (acik, onde, bicim)) { _gostergeHali = (acik, onde, bicim); GostergeCiz(acik, onde, bicim); }
        AdAyarla(oge.Ad);
        AutomationProperties.SetItemStatus(this, acik == 0 ? Dil.C("kapalı") : acik == 1 ? Dil.C("açık") : Dil.B($"{acik} pencere açık"));
    }

    private void GostergeCiz(int acik, bool onde, DockGosterge bicim)
    {
        _gosterge.Children.Clear();
        if (acik == 0) return;
        switch (bicim)
        {
            case DockGosterge.Cizgi: Ekle(onde ? 30 : 18, 3); break;
            case DockGosterge.HerPencere:
                for (var i = 0; i < Math.Min(acik, 5); i++) Ekle(4, 4, onde).Margin = new Thickness(1.5, 0, 1.5, 0);
                break;
            case DockGosterge.Isilti:
                var v = Palet.Tek.Vurgu;
                _gosterge.Children.Add(new Ellipse { Width = 40, Height = 13, Margin = new Thickness(0, 0, 0, -4), Opacity = onde ? 1 : 0.55, Fill = new RadialGradientBrush(Color.FromArgb(255, v.R, v.G, v.B), Color.FromArgb(0, v.R, v.G, v.B)) });
                break;
            default: Ekle(onde ? 16 : acik > 1 ? 9 : 4, 4, onde && _kapsulde); break;
        }

        Rectangle Ekle(double en, double boy, bool vurgulu = false)
        {
            var r = new Rectangle { Width = en, Height = boy, RadiusX = boy / 2, RadiusY = boy / 2 };
            if (vurgulu) r.SetResourceReference(Shape.FillProperty, "Vurgu");
            else r.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding(nameof(Foreground)) { Source = this });
            _gosterge.Children.Add(r);
            return r;
        }
    }

    /// <summary>İkonun biçiminde gri bir tabaka ve köşede örümcek ağı.</summary>
    private static Grid TozOlustur(ImageSource ikon) => new()
    {
        Margin = new Thickness(2, 2, 2, AltPay), Visibility = Visibility.Collapsed, IsHitTestVisible = false,
        Children =
        {
            new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(120, 150, 140, 125)), OpacityMask = new ImageBrush(ikon) },
            new Viewbox
            {
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Child = new Path
                {
                    Data = Geometry.Parse("M40,0 L8,3 M40,0 L16,20 M40,0 L37,32 M30,1 Q29,7 32,8 Q33,12 39,10 M22,2 Q20,12 26,13 Q28,20 38,19 M13,3 Q11,17 20,17 Q25,28 37,27"),
                    Stroke = new SolidColorBrush(Color.FromArgb(210, 235, 235, 235)), StrokeThickness = 1, Width = 40, Height = 46,
                },
            },
        },
    };

    private void AdAyarla(string ad)
    {
        Ad = ad;
        AutomationProperties.SetName(this, ad);
    }

    private static ControlTemplate SablonOlustur()
    {
        var t = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };
        t.Seal();
        return t;
    }
}
