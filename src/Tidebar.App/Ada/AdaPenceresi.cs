using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Ada;

/// <summary>Üstteki dinamik ada. Boştayken saati gösteren bir hap, üstüne gelince sekmeli karttır.</summary>
internal sealed partial class AdaPenceresi : KatmanPenceresi
{
    protected override string Parca => "ada";

    private const double CubukEni = 110, Pay = 24, UstBosluk = 8;
    private static readonly Size IlkHap = new(132, 34), Panel = new(640, 420), Nokta = new(16, 16);
    private static readonly System.Windows.Media.Brush Yesil = System.Windows.Media.Brushes.LightGreen, Kirmizi = System.Windows.Media.Brushes.Salmon,
        Mavi = Firca(0x7C, 0xC4, 0xFF), Turuncu = Firca(0xFF, 0xB0, 0x4D);
    private static System.Windows.Media.SolidColorBrush Firca(byte r, byte g, byte b) { var f = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b)); f.Freeze(); return f; }
    private static readonly TimeSpan IletiSuresi = TimeSpan.FromSeconds(5), GostergeSuresi = TimeSpan.FromSeconds(1.8);

    private readonly Baglam _baglam;
    private const double KartBoyu = 232, KartKosesi = 30, PanelKosesi = 36;
    private (int HapEni, int HapBoyu, int KartEni, int Kose, double Yazi) _olcu;
    private Size Hap => new(_olcu.HapEni, _olcu.HapBoyu);
    private Size Kart => new(Math.Min(Panel.Width, _olcu.KartEni * Yakin), KartBoyu * Yakin);
    /// <summary>Büyük yazıda kartın içi bütünüyle büyür; sekmelerin ölçüleri normal yazıya göredir.</summary>
    private double Yakin => Math.Max(1, _olcu.Yazi);
    private double HapKosesi => Hap.Height / 2 * _olcu.Kose / 100;
    internal static (int HapEni, int HapBoyu, int KartEni, int Kose, double Yazi) OlcuAl(Core.Ayar.Ayarlar a) => (Math.Clamp(a.AdaHapEni, 110, 260), Math.Clamp(a.AdaHapBoyu, 28, 46), Math.Clamp(a.AdaKartEni, 380, 620), Math.Clamp(a.AdaKose, 0, 100), Olcek.YaziCarpani(a.YaziBoyu));
    private readonly Yay _en = new(IlkHap.Width), _boy = new(IlkHap.Height), _kose = new(IlkHap.Height / 2);
    private readonly Yay _acik = new(0, sertlik: 260, sonum: 30, esik: 0.002);
    private readonly DonenYazi _saat = new();
    // Saatin yanındaki seçmeli bilgi: hava, pil, sıradaki ders veya tarih.
    private readonly TextBlock _ekSimge = new() { Style = (Style)Application.Current.FindResource("Simge"), FontSize = 13, Margin = new Thickness(10, 0, 5, 0) };
    private readonly TextBlock _ek = new() { Boy = 13, Opacity = 0.9, MaxWidth = 130, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _saatSatiri;
    private readonly System.Windows.Media.ScaleTransform _cizgiOran = new(0, 1);
    private readonly Border _cizgi;
    private double _hapEni = IlkHap.Width;
    private readonly PilHalkasi _halka = new() { Margin = new Thickness(-1) }; // Gövdenin kenar çizgisinin üstüne oturur.
    private readonly DalgaCubuklari _dalga = new() { Margin = new Thickness(0, 0, 12, 0) };
    // Müzik çalarken solda duran küçük pikap. Çubuklarla aynı anda çizilir, ayrıca kare harcamaz.
    private readonly Pikap _pikap = new(kucuk: true) { Caliyor = true };
    private readonly Viewbox _pikapKutusu;
    private const double PikapBoyu = 26, PikapPayi = 46, PlakAdimi = 3.2;
    private readonly AdaYuzu _yuz = new() { Margin = new Thickness(13, 0, 0, 0) };
    private readonly DispatcherTimer _naz = new() { Interval = TimeSpan.FromMilliseconds(900) };
    private readonly System.Windows.Media.TranslateTransform _kayma = new();
    private int _sekmeYeri = -1;
    private long _sonTekerlek;
    private readonly TextBlock _ileti = new() { Boy = 14, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _iletiSimgesi = new() { Style = (Style)Application.Current.FindResource("Simge"), FontSize = 16, Margin = new Thickness(0, 0, 10, 0) };
    private readonly Border _dolu = new() { HorizontalAlignment = HorizontalAlignment.Left, Kose = 3, Background = (System.Windows.Media.Brush)Application.Current.FindResource("Vurgu") };
    private readonly Border _cubuk = new() { Width = CubukEni, Height = 6, Kose = 3, Margin = new Thickness(0, 0, 10, 0), Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(0x33, 255, 255, 255)) };
    private readonly StackPanel _iletiSatiri;
    private readonly Grid _hapIcerik;
    private readonly DockPanel _kartIcerik;
    private readonly ContentControl _sekmeIcerigi = new() { Focusable = false };
    private readonly Dictionary<string, FrameworkElement> _icerikler = [];
    private readonly DispatcherTimer _gecikme = new();
    private readonly DispatcherTimer _iletiSonu = new();
    private readonly Func<double, bool> _kare;
    private readonly Action<string> _sekmeIste;
    private bool _buyuk;
    private bool _panel;
    private bool _nokta;
    private bool _caliyor;
    private readonly DispatcherTimer _basiliTut = new() { Interval = TimeSpan.FromMilliseconds(550) };
    private readonly DispatcherTimer _kuculme = new() { Interval = TimeSpan.FromSeconds(8) };
    private nint _oncekiPencere;
    private bool _yaziliyor;
    private Action? _eylem;
    private const double Yakinlik = 170, Egilme = 3, NefesSuresi = 3;
    private readonly Yay _x = new(0, sertlik: 300, sonum: 14, esik: 0.02), _y = new(0, sertlik: 300, sonum: 20, esik: 0.02);
    // Yalnızca nokta boyunda: küçülme koşulu çalan müziğe ve haplara da bağlı.
    private readonly DispatcherTimer _imlec = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(250) };
    private double _nefes = NefesSuresi;
    private (int X, int Y)? _basildi;
    private (int Orta, int Ust) _basilanYer;
    private (int Orta, int Ust)? _suruklenen;

    public AdaPenceresi(Ekran ekran, Baglam baglam, IReadOnlyList<AdaSekmesi> sekmeler) : base(ekran, baglam.Gorunum)
    {
        _baglam = baglam;
        _alan = (Grid)Content;
        _adacik = !baglam.Ayarlar.Simdiki.EskiGorunum.Contains("ada");
        _olcu = OlcuAl(baglam.Ayarlar.Simdiki);
        _hapEni = Hap.Width;
        baglam.HapEniYaz(_hapEni);
        _en.Atla(Hap.Width);
        _boy.Atla(Hap.Height);
        _kose.Atla(HapKosesi);
        Title = Dil.C("Tidebar adası");
        AutomationProperties.SetName(Govde, Dil.C("Dinamik ada"));
        _kare = Kare;

        _cubuk.Child = _dolu;
        _saatSatiri = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { _saat, _ekSimge, _ek } };
        _cizgi = new Border { Height = 2, Kose = 1, Margin = new Thickness(18, 0, 18, 3), VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = _cizgiOran, Visibility = Visibility.Collapsed };
        _cizgi.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        _iletiSatiri = new StackPanel { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed, Children = { _iletiSimgesi, _cubuk, _ileti } };
        _hapIcerik = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Height = Hap.Height - 2,
            Children = { _saatSatiri, _iletiSatiri },
        };
        _ileti.VerticalAlignment = _cubuk.VerticalAlignment = VerticalAlignment.Center;
        // Ekran okuyucu yeni iletiyi kendiliğinden okusun.
        AutomationProperties.SetLiveSetting(_ileti, AutomationLiveSetting.Polite);

        var cubuk = new SekmeCubugu(Siralama.Uygula(sekmeler, baglam.Ayarlar.Simdiki.AdaSekmeSirasi, s => s.Kimlik), baglam.Bayrak("ada-grup"), _adacik);
        cubuk.Secildi += s => SekmeSecildi(s, cubuk);
        _sekmeIcerigi.RenderTransform = _kayma;
        cubuk.SiraDegisti += sira => baglam.Ayarlar.Degistir(a => a.AdaSekmeSirasi = Yerlesim.SirayiKoru(a.AdaSekmeSirasi, sira));
        // Sekmeler sığmayınca tekerlekle yana kayar.
        var serit = new ScrollViewer
        {
            Content = new Border { Child = cubuk, Padding = new Thickness(0, _adacik ? 3 : 4, 0, _adacik ? 3 : 4) }, // Odak çizgisi kesilmesin.
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Margin = _adacik ? new Thickness(4, 0, 4, 0) : new Thickness(10, 0, 10, 6),
        };
        serit.PreviewMouseWheel += (_, e) => { serit.ScrollToHorizontalOffset(serit.HorizontalOffset - e.Delta / 2.0); e.Handled = true; };
        serit.ScrollChanged += (_, _) => KenarlariSoldur(serit);
        DockPanel.SetDock(serit, Dock.Bottom);
        _kartIcerik = new DockPanel
        {
            Width = Kart.Width - 2,
            Height = Kart.Height - 2,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Visibility = Visibility.Collapsed,
            Children = { _sekmeIcerigi },
        };
        if (!_adacik) _kartIcerik.Children.Insert(0, serit);
        IciniYakinlastir();
        cubuk.IlkiniSec();
        _sekmeIste = k =>
        {
            cubuk.Sec(k);
            if (_sekmeIcerigi.Content is Moduller.IYaziIsteyen y && Ekran == Ekran.Hepsi().First(e => e.Ana)) Dispatcher.InvokeAsync(() => { KlavyeyiAl(); y.YaziKutusu.Focus(); }, DispatcherPriority.Input);
            // Ada komutla açıldıysa her yeni sekme kapanma süresini baştan başlatır.
            if (_buyuk && _gecikme.IsEnabled && !_alan.IsMouseOver) Planla(false, _sekmeIcerigi.Content is Moduller.IYaziIsteyen ? 30000 : 5000);
            if (_buyuk || Ekran != Ekran.Hepsi().First(e => e.Ana)) return;
            _gecikme.Tag = true;
            GecikmeBitti();
            // Fare üstüne gelmezse birazdan kendiliğinden kapanır.
            if (!_alan.IsMouseOver) Planla(false, _sekmeIcerigi.Content is Moduller.IYaziIsteyen ? 30000 : 5000);
        };
        baglam.SekmeIstendi += _sekmeIste;
        baglam.AdaKapanmali += HemenKapan;

        Govde.ClipToBounds = true;
        _pikapKutusu = new Viewbox { Child = _pikap, Height = Math.Min(PikapBoyu, Hap.Height - 8), Margin = new Thickness(9, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var ic = new Grid { Children = { _halka, _yuz, _hapIcerik, _dikSaat, _cizgi } };
        Govde.Child = ic;
        if (_adacik) AdaciklariKur(cubuk, serit);
        else { ic.Children.Insert(1, _dalga); ic.Children.Insert(2, _pikapKutusu); ic.Children.Add(_kartIcerik); }
        _alan.MouseEnter += (_, _) => Planla(true, 110);
        _alan.MouseLeave += (_, _) => Planla(false, 320);
        _alan.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (_eylem is not { } i || _buyuk) return;
            e.Handled = true;
            IletiyiKaldir();
            i();
        };
        _alan.PreviewMouseLeftButtonDown += (_, e) => { if (YaziKutusu(e.OriginalSource as DependencyObject)) KlavyeyiAl(); };
        baglam.RuhDegisti += RuhuYaz;
        RuhuYaz();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && IsActive) { e.Handled = true; KlavyeyiBirak(); } };
        Deactivated += (_, _) => KlavyeBirakildi();
        BirakmayiAc(cubuk, sekmeler.FirstOrDefault(s => s.DosyaAl is not null));
        _alan.MouseRightButtonUp += (_, e) => { e.Handled = true; MenuyuAc(); };
        // İçerik kendisi kaymıyorsa tekerlek komşu sekmeye geçirir. Dokunmatik yüzey art arda çok ileti yollar.
        _alan.PreviewMouseWheel += (_, e) =>
        {
            if (!_buyuk || e.OriginalSource is not DependencyObject o || serit.IsAncestorOf(o)) return;
            var gecen = Environment.TickCount64 - _sonTekerlek;
            if (Kayabilir(o, e.Delta)) { _sonTekerlek = Environment.TickCount64 + 250; return; }
            e.Handled = true;
            // Listenin sonuna gelen el durmadan sekme değişmesin.
            if (gecen < 220) return;
            _sonTekerlek = Environment.TickCount64;
            cubuk.Kaydir(e.Delta < 0 ? 1 : -1);
        };
        _gecikme.Tick += (_, _) => GecikmeBitti();
        _iletiSonu.Tick += (_, _) => IletiyiKaldir();
        _naz.Tick += (_, _) => { _naz.Stop(); _sekmeIcerigi.Content = _naz.Tag; };
        _alan.MouseLeftButtonDown += (_, e) => SurukleBasla(e);
        _alan.MouseMove += (_, _) => Suruklendi();
        _alan.MouseLeftButtonUp += (_, _) => _alan.ReleaseMouseCapture();
        _alan.LostMouseCapture += (_, _) => { if (!_alan.IsMouseCaptured) SurukleBitti(); };
        // Basılı tutunca kart tam panele büyür, bir daha tutunca karta döner.
        _basiliTut.Tick += (_, _) => { _basiliTut.Stop(); _panel = !_panel; Hedefle(); };
        _kuculme.Tick += (_, _) => { _kuculme.Stop(); NoktayaBak(kuculebilir: true); };
        _imlec.Tick += (_, _) => NoktayaBak();
        CanliYaz();
        baglam.AdaCanliDegisti += CanliYaz;
        baglam.Ayarlar.Degisti += Tasi;
        baglam.Ayarlar.Degisti += BicimeBak;
        baglam.Ayarlar.Degisti += OlcuDegisti;
        baglam.Ayarlar.Degisti += SaatiYaz;
        baglam.CizgiDegisti += CizgiyiYaz;
        CizgiyiYaz();
        Saat.Dakika += NefesAl;
        Saat.Dakika += SaatiYaz;
        baglam.HapDegisti += SaatiYaz;
        baglam.PilDegisti += PiliYaz;
        baglam.Dalga += DalgayiYaz;
        PiliYaz();
        BicimeBak();
        Yerles();
    }

    protected override Dikdortgen Yer
    {
        get
        {
            if (Bicim != KutuBicimi.Serbest) return Yapisik(Ekran, _baglam.Ayarlar.Simdiki).Pencere;
            var o = Ekran.Olcek;
            var en = (int)Math.Ceiling((Panel.Width + 2 * Pay) * o);
            var boy = (int)Math.Ceiling((Panel.Height + UstBosluk + Pay) * o);
            var (orta, ust) = _suruklenen ?? Konum(Ekran, _baglam.Ayarlar.Simdiki);
            var sol = orta - en / 2;
            return new Dikdortgen(sol, ust, sol + en, ust + boy);
        }
    }

    /// <summary>Adanın ortası ve üst kenarı, fiziksel piksel. Açık kart ekrandan taşmayacak yere çekilir.</summary>
    internal static (int Orta, int Ust) Konum(Ekran e, Tidebar.Core.Ayar.Ayarlar a) =>
        a.AdaYatay is not { } x ? (e.Alan.Sol + e.Alan.Genislik / 2, e.Alan.Ust)
            : Sigdir(e, e.Alan.Sol + (int)(e.Alan.Genislik * x), e.Alan.Ust + (int)(e.Alan.Yukseklik * a.AdaDikey));

    private static (int Orta, int Ust) Sigdir(Ekran e, int orta, int ust)
    {
        var yarim = (int)((Panel.Width / 2 + 8) * e.Olcek);
        return (Math.Clamp(orta, e.Alan.Sol + yarim, e.Alan.Sag - yarim), Math.Clamp(ust, e.Alan.Ust, e.Alan.Alt - (int)((Panel.Height + UstBosluk + 8) * e.Olcek)));
    }

    private void SurukleBasla(MouseButtonEventArgs e)
    {
        _basildi = Pencere.Imlec();
        _basilanYer = Konum(Ekran, _baglam.Ayarlar.Simdiki);
        if (Bicim != KutuBicimi.Serbest)
        {
            // Yapışık ada tutulunca kart elin altında kalır, hap üstüne geçer.
            var d = Yapisik(Ekran, _baglam.Ayarlar.Simdiki);
            var k = Piksel(d, _adacik ? KartYeri(d, Bicim, _kartEn.Deger, _kartYuk.Deger, ParcaArasi + SekmeBoyu).Kart : GovdeYeri(d, Bicim, _en.Deger, _boy.Deger), Ekran.Olcek);
            _basilanYer = ((k.Sol + k.Sag) / 2, k.Ust - (int)((UstBosluk + (_adacik ? Hap.Height + ParcaArasi : 0)) * Ekran.Olcek));
        }
        if (_buyuk) _basiliTut.Start();
        _alan.CaptureMouse();
        e.Handled = true;
    }

    private void Suruklendi()
    {
        if (_basildi is not { } b) return;
        var n = Pencere.Imlec();
        var (dx, dy) = (n.X - b.X, n.Y - b.Y);
        // Kapalı adadaki ileti yana fırlatılınca kalkar.
        if (!_buyuk)
        {
            if (_iletiSatiri.Visibility == Visibility.Visible && Math.Abs(dx) > 30 * Ekran.Olcek) { _basildi = null; _alan.ReleaseMouseCapture(); _x.Durt(Math.Sign(dx) * 500); IletiyiKaldir(); }
            return;
        }
        if (_suruklenen is null && Math.Abs(dx) + Math.Abs(dy) < 14 * Ekran.Olcek) return;
        _basiliTut.Stop();
        _suruklenen = Sigdir(Ekran, _basilanYer.Orta + dx, _basilanYer.Ust + dy);
        // Üst ortaya yaklaşınca kendi yerine yapışır.
        var ev = (Orta: Ekran.Alan.Sol + Ekran.Alan.Genislik / 2, Ekran.Alan.Ust);
        if (Math.Abs(_suruklenen.Value.Orta - ev.Orta) < 40 * Ekran.Olcek && _suruklenen.Value.Ust - ev.Ust < 40 * Ekran.Olcek) _suruklenen = ev;
        IzGoster(n);
        BicimeBak();
        Tasi();
    }

    private void SurukleBitti()
    {
        _basildi = null;
        _basiliTut.Stop();
        if (_suruklenen is not { } s) return;
        var yeni = _birakilinca;
        (_suruklenen, _birakilinca) = (null, KutuBicimi.Serbest);
        _iz?.Hide();
        if (yeni != KutuBicimi.Serbest)
        {
            var orta = BirakmaOrtasi(Pencere.Imlec());
            _baglam.Ayarlar.Degistir(a => (a.AdaBicimi, a.AdaYatay, a.AdaDikey) = (yeni, null, Kutu.Kenarli(yeni) ? orta : 0));
            BicimeBak();
            _baglam.Gorunum.SesCal(SesTuru.Ac);
            if (!AnimasyonMotoru.HareketAzalt) { _x.Durt(Kutu.Solda(yeni) ? -260 : 260); AnimasyonMotoru.Baslat(_kare, "ada"); }
            return;
        }
        var evde = s == (Ekran.Alan.Sol + Ekran.Alan.Genislik / 2, Ekran.Alan.Ust);
        _baglam.Ayarlar.Degistir(a =>
        {
            a.AdaBicimi = KutuBicimi.Serbest;
            a.AdaYatay = evde ? null : (double)(s.Orta - Ekran.Alan.Sol) / Ekran.Alan.Genislik;
            a.AdaDikey = evde ? 0 : (double)(s.Ust - Ekran.Alan.Ust) / Ekran.Alan.Yukseklik;
        });
        BicimeBak();
        Tasi();
    }

    private void CanliYaz()
    {
        _imlec.IsEnabled = _baglam.AdaNokta;
        ImlecNabzi.Kipirdadi -= ImleceBak;
        if (_baglam.AdaCanli || _baglam.AdaNokta) ImlecNabzi.Kipirdadi += ImleceBak;
        ImleceBak(Pencere.Imlec());
        NoktayaBak();
    }

    /// <summary>Yaklaşan imlece birkaç piksel eğilir. İmleç uzaktayken yalnızca yerine bakılır, çizim yapılmaz.</summary>
    private void ImleceBak((int X, int Y) n)
    {
        if (_baglam.AdaNokta) NoktayaBak();
        var (hx, hy) = (0.0, 0.0);
        if (_baglam.AdaCanli && !_buyuk && !Gizli && !AnimasyonMotoru.HareketAzalt)
        {
            var h = HapYeri(Ekran, _baglam.Ayarlar.Simdiki, _hapEni);
            var (dx, dy) = ((n.X - (h.Sol + h.Sag) / 2.0) / Ekran.Olcek, (n.Y - (h.Ust + h.Alt) / 2.0) / Ekran.Olcek);
            var uzak = Math.Sqrt(dx * dx + dy * dy);
            if (uzak is > 1 and < Yakinlik) (hx, hy) = (dx / uzak * Egilme * (1 - uzak / Yakinlik), dy / uzak * Egilme * (1 - uzak / Yakinlik));
        }
        if (Math.Abs(_x.Hedef - hx) < 0.15 && Math.Abs(_y.Hedef - hy) < 0.15) return;
        (_x.Hedef, _y.Hedef) = (hx, hy);
        AnimasyonMotoru.Baslat(_kare, "ada");
    }

    /// <summary>Dakikada bir, üç saniyelik tek nefes. Arada hiçbir şey çizilmez.</summary>
    private void NefesAl()
    {
        if (!_baglam.AdaCanli || _buyuk || Gizli || AnimasyonMotoru.HareketAzalt || _iletiSatiri.Visibility == Visibility.Visible) return;
        _nefes = 0;
        AnimasyonMotoru.Baslat(_kare, "ada");
    }

    /// <summary>Kısa bir iletiyi adada gösterir.</summary>
    public void IletiGoster(AdaIletisi ileti)
    {
        _ileti.Text = ileti.Metin;
        _eylem = ileti.Eylem;
        _iletiSimgesi.ClearValue(TextBlock.ForegroundProperty);
        if (ileti.Basarili is { } iyi) _iletiSimgesi.Foreground = _baglam.Bayrak("renk-koru") ? iyi ? Mavi : Turuncu : iyi ? Yesil : Kirmizi;
        if (ileti.Basarili == false && !AnimasyonMotoru.HareketAzalt) _x.Durt(700);
        _alan.Cursor = _eylem is null || _buyuk ? null : Cursors.Hand;
        if (_eylem is not null && !_buyuk) _gecikme.Stop();
        _iletiSimgesi.Text = ileti.Simge ?? "";
        _iletiSimgesi.Visibility = ileti.Simge is null ? Visibility.Collapsed : Visibility.Visible;
        _cubuk.Visibility = ileti.Oran is null ? Visibility.Collapsed : Visibility.Visible;
        _dolu.Width = CubukEni * Math.Clamp(ileti.Oran ?? 0, 0, 1);
        // Yüzde değiştikçe hapın eni oynamasın.
        _ileti.MinWidth = ileti.Oran is null ? 0 : 38;
        _iletiSatiri.Visibility = Visibility.Visible;
        if (!_adacik) _dalga.Visibility = Visibility.Collapsed;
        _saatSatiri.Visibility = Visibility.Collapsed;
        YuzuYerlestir();
        _ileti.MaxWidth = Kart.Width - 70;
        _iletiSatiri.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        _iletiSonu.Stop();
        _iletiSonu.Interval = ileti.Oran is null ? IletiSuresi : GostergeSuresi;
        _iletiSonu.Start();
        Hedefle();
        // Düzey göstergeleri sık gelir; onlarda ışık dönmez.
        if (ileti.Oran is null) Dispatcher.InvokeAsync(IsikDondur, DispatcherPriority.Background);
    }

    protected override void OnClosed(EventArgs e)
    {
        Saat.Dakika -= SaatiYaz;
        Saat.Dakika -= NefesAl;
        _baglam.Ayarlar.Degisti -= Tasi;
        _baglam.Ayarlar.Degisti -= BicimeBak;
        _iz?.Close();
        _baglam.Ayarlar.Degisti -= OlcuDegisti;
        _baglam.Ayarlar.Degisti -= SaatiYaz;
        _baglam.CizgiDegisti -= CizgiyiYaz;
        _baglam.SekmeIstendi -= _sekmeIste;
        _baglam.AdaKapanmali -= HemenKapan;
        _baglam.AdaCanliDegisti -= CanliYaz;
        _imlec.Stop();
        ImlecNabzi.Kipirdadi -= ImleceBak;
        _naz.Stop();
        _baglam.RuhDegisti -= RuhuYaz;
        _baglam.HapDegisti -= SaatiYaz;
        _baglam.PilDegisti -= PiliYaz;
        _baglam.Dalga -= DalgayiYaz;
        _gecikme.Stop();
        _basiliTut.Stop();
        _kuculme.Stop();
        _iletiSonu.Stop();
        base.OnClosed(e);
    }

    /// <summary>İmlecin altındaki listede o yönde kayacak yer var mı.</summary>
    /// <summary>Tekerleği kendi kullanan parçanın etiketi; üstündeyken sekme değişmez.</summary>
    internal const string TekerlekSahibi = "tekerlek";

    private static bool Kayabilir(DependencyObject? o, int delta)
    {
        for (; o is System.Windows.Media.Visual; o = System.Windows.Media.VisualTreeHelper.GetParent(o))
            if (o is FrameworkElement { Tag: TekerlekSahibi }) return true;
            else if (o is ScrollViewer { ScrollableHeight: > 0 } s && (delta > 0 ? s.VerticalOffset > 0 : s.VerticalOffset < s.ScrollableHeight)) return true;
        return false;
    }

    private void PiliYaz() => _halka.Yaz(_baglam.Pil.Oran, _baglam.Pil.Sarjda);

    // Ada büyükken veya ileti varken çubuklara yer yoktur.
    private void DalgayiYaz(double? tepe, System.Windows.Media.Brush? renk)
    {
        if (_caliyor != tepe is not null) { _caliyor = tepe is not null; NoktayaBak(); }
        var yer = _adacik || !_buyuk && _iletiSatiri.Visibility != Visibility.Visible;
        _dalga.Yaz(yer ? tepe : null, renk ?? (System.Windows.Media.Brush)FindResource("Vurgu"));
        _pikapKutusu.Visibility = _dalga.Visibility;
        if (_dalga.Visibility == Visibility.Visible) { _pikap.Kapak = _baglam.CalanKapak; _pikap.Ilerlet(PlakAdimi); }
        // Uzun yazı pikaba ve çubuklara değmesin.
        YuzuYerlestir();
        if (_adacik) SarkiyiYaz();
    }

    private void SaatiYaz()
    {
        if (_adacik) IsiYaz();
        _saat.Metin = _adacik ? DateTime.Now.ToString("HH:mm") : _baglam.HapYazisi ?? DateTime.Now.ToString("HH:mm");
        // Süren işin yazısı uzundur; ek bilgi o sırada çekilir.
        var ek = _adacik || _baglam.HapYazisi is null ? HapEkleri.Al(_baglam, SaatiYaz) : _baglam.YandakiHap is { } y ? (HapSimgesi(y.Kimlik), y.Yazi) : null;
        (_ekSimge.Text, _ek.Text) = ek ?? ("", "");
        DikSaatiYaz();
        _ekSimge.Visibility = _ek.Visibility = ek is null ? Visibility.Collapsed : Visibility.Visible;
        HapEniniOlc();
        NoktayaBak();
    }

    private static string HapSimgesi(string kimlik) => kimlik switch { "indirme" => "\uE896", "kopya" => "\uE8C8", "baglanti" => "\uEB5E", "github" => "\uE774", _ => "\uE916" };

    private void IciniYakinlastir()
    {
        foreach (var (ad, boyut) in Olcek.Yazilar) if (Yakin > 1) _kartIcerik.Resources[ad] = boyut; else _kartIcerik.Resources.Remove(ad);
        _kartIcerik.LayoutTransform = Yakin > 1 ? new System.Windows.Media.ScaleTransform(Yakin, Yakin) : System.Windows.Media.Transform.Identity;
        KartBoyunuYaz(Kart);
    }

    private void KartBoyunuYaz(Size b) => (_kartIcerik.Width, _kartIcerik.Height) = ((b.Width - 2) / Yakin, (b.Height - 2) / Yakin);

    private void OlcuDegisti()
    {
        var o = OlcuAl(_baglam.Ayarlar.Simdiki);
        if (o == _olcu) return;
        _olcu = o;
        IciniYakinlastir();
        _hapIcerik.Height = Hap.Height - 2;
        _pikapKutusu.Height = Math.Min(PikapBoyu, Hap.Height - 8);
        HapEniniOlc();
        Hedefle();
    }

    /// <summary>Hap, içindeki yazıya göre genişler. Küçük değişikliklerde yerinden oynamaz.</summary>
    private void HapEniniOlc()
    {
        var en = Hap.Width + (Sarkili ? 20 : 0);
        if (_ek.Visibility == Visibility.Visible)
        {
            _saatSatiri.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            // Pikap ve yüz sol kenardadır; ortadaki yazı onlara değmesin diye iki yana da yer bırakılır.
            en = Math.Max(en, Math.Ceiling((_saatSatiri.DesiredSize.Width + (Sarkili ? PikapPayi * 2 - 30 : _saat.Margin.Left > 0 ? 24 : 0)) / 8) * 8 + 30);
        }
        if (en == _hapEni) return;
        _hapEni = en;
        BalonYeriniYaz();
        Hedefle();
    }

    private void CizgiyiYaz()
    {
        _cizgi.Visibility = _baglam.Cizgi is null ? Visibility.Collapsed : Visibility.Visible;
        _cizgiOran.ScaleX = _baglam.Cizgi ?? 0;
    }

    private void MenuyuAc()
    {
        _basildi = null;
        _basiliTut.Stop();
        var m = HapMenusu.Olustur(_baglam);
        (m.PlacementTarget, m.Placement) = (Govde, PlacementMode.Bottom);
        m.Closed += (_, _) => { if (!_alan.IsMouseOver) Planla(false, 320); };
        m.IsOpen = true;
    }

    /// <summary>İş yoksa küçülme süresini başlatır, iş gelince noktayı hapa çevirir.</summary>
    private void NoktayaBak(bool kuculebilir = false)
    {
        var bos = _baglam.AdaNokta && !_buyuk && !_caliyor && _baglam.HapYazisi is null && _iletiSatiri.Visibility != Visibility.Visible && !ImlecYakin();
        if (!bos) _kuculme.Stop();
        else if (!_nokta && !kuculebilir && !_kuculme.IsEnabled) _kuculme.Start();
        var nokta = bos && (_nokta || kuculebilir);
        if (nokta == _nokta) return;
        _nokta = nokta;
        Hedefle();
    }

    private bool ImlecYakin()
    {
        var n = Pencere.Imlec();
        if (Bicim != KutuBicimi.Serbest)
        {
            var (h, p) = (HapYeri(Ekran, _baglam.Ayarlar.Simdiki, _hapEni), 24 * Ekran.Olcek);
            return n.X >= h.Sol - p && n.X <= h.Sag + p && n.Y >= h.Ust - p && n.Y <= h.Alt + p;
        }
        var (orta, ust) = Konum(Ekran, _baglam.Ayarlar.Simdiki);
        return Math.Abs(n.X - orta) < (_hapEni / 2 + 24) * Ekran.Olcek && n.Y - ust < 70 * Ekran.Olcek && n.Y >= ust;
    }

    private void IletiyiKaldir()
    {
        _iletiSonu.Stop();
        _iletiSatiri.Visibility = Visibility.Collapsed;
        _saatSatiri.Visibility = Visibility.Visible;
        YuzuYerlestir();
        if (_eylem is not null)
        {
            _eylem = null;
            _alan.Cursor = null;
            if (_alan.IsMouseOver) Planla(true, 400);
        }
        Hedefle();
    }

    /// <summary>O yönde başka sekme varsa kenar solar.</summary>
    internal static void KenarlariSoldur(ScrollViewer s)
    {
        var (sol, sag) = (s.HorizontalOffset > 1, s.HorizontalOffset < s.ScrollableWidth - 1);
        if (!sol && !sag) { s.OpacityMask = null; return; }
        var (dolu, bos) = (System.Windows.Media.Colors.Black, System.Windows.Media.Colors.Transparent);
        s.OpacityMask = new System.Windows.Media.LinearGradientBrush(
            [new(sol ? bos : dolu, 0), new(dolu, 0.14), new(dolu, 0.86), new(sag ? bos : dolu, 1)], 0);
    }

    private void SekmeSecildi(AdaSekmesi s, SekmeCubugu cubuk)
    {
        var yer = cubuk.Yeri(s);
        if (_buyuk && _sekmeYeri >= 0 && yer != _sekmeYeri && !AnimasyonMotoru.HareketAzalt) Esnet(yer > _sekmeYeri ? 1 : -1);
        _sekmeYeri = yer;
        if (!_icerikler.TryGetValue(s.Kimlik, out var icerik)) _icerikler[s.Kimlik] = icerik = s.Olustur();
        _naz.Stop();
        if (_buyuk && _baglam.KusmeKalan > 0) { Nazlan(icerik); return; }
        _sekmeIcerigi.Content = icerik;
        if (_buyuk) Dispatcher.InvokeAsync(() => Hareket.SiraylaGetir(icerik), DispatcherPriority.Loaded);
    }

    /// <summary>Küsen ada sekmeyi biraz bekletip açar.</summary>
    private void Nazlan(FrameworkElement icerik)
    {
        var kalan = --_baglam.KusmeKalan;
        _sekmeIcerigi.Content = new TextBlock { Text = kalan switch { 0 => Dil.C("Neyse, barıştık."), 1 => Dil.C("Peki, ama kırıldım."), _ => Dil.C("Günlerdir uğramadın. Hıh.") }, Boy = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (!AnimasyonMotoru.HareketAzalt) { _x.Durt(kalan == 0 ? 200 : 600); AnimasyonMotoru.Baslat(_kare, "ada"); }
        _naz.Tag = icerik;
        _naz.Start();
    }

    private void RuhuYaz()
    {
        _yuz.Ruh = _baglam.Ruh;
        if (_baglam.Ruh == Ruh.Panik && !AnimasyonMotoru.HareketAzalt) { _x.Durt(700); AnimasyonMotoru.Baslat(_kare, "ada"); }
        YuzuYerlestir();
    }

    /// <summary>Yüz, müzik dalgasıyla aynı yerdedir; müzik çalarken veya ileti varken görünmez.</summary>
    private void YuzuYerlestir()
    {
        var gorunur = _baglam.Ruh != Ruh.Sakin && !Sarkili && _iletiSatiri.Visibility != Visibility.Visible;
        _yuz.Visibility = gorunur ? Visibility.Visible : Visibility.Collapsed;
        _saat.Margin = new Thickness(gorunur ? 20 : Sarkili ? 8 : 0, 0, 0, 0);
        HapEniniOlc();
    }

    /// <summary>Sekme değişince kart jöle gibi esner, içerik o yönden kayarak gelir.</summary>
    private void Esnet(int yon)
    {
        (_adacik ? _kartEn : _en).Durt(420);
        (_adacik ? _kartYuk : _boy).Durt(-300);
        AnimasyonMotoru.Baslat(_kare, "ada");
        var yumusak = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
        var sure = TimeSpan.FromMilliseconds(240);
        _kayma.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(28 * yon, 0, sure) { EasingFunction = yumusak });
        _sekmeIcerigi.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0.2, 1, sure));
    }

    // Ada tıklanınca öndeki pencerenin odağını almaz; yalnızca yazı kutusuna tıklanınca klavyeyi ister.
    private static bool YaziKutusu(DependencyObject? o)
    {
        for (; o is System.Windows.Media.Visual; o = System.Windows.Media.VisualTreeHelper.GetParent(o))
            if (o is TextBoxBase or FrameworkElement { Tag: "klavye" }) return true;
        return false;
    }

    private void KlavyeyiAl()
    {
        OncekiniTut();
        Pencere.OdakIzni(new WindowInteropHelper(this).Handle, true);
        Activate();
        _yaziliyor = true;
    }

    /// <summary>Escape'e basınca klavye bu pencereye geri verilir.</summary>
    private void OncekiniTut()
    {
        var onde = Pencere.Ondeki();
        if (onde != new WindowInteropHelper(this).Handle) _oncekiPencere = onde;
    }

    private void KlavyeyiBirak()
    {
        Keyboard.ClearFocus();
        Pencere.OneGetir(_oncekiPencere);
        KlavyeBirakildi();
    }

    private void KlavyeBirakildi()
    {
        _yaziliyor = false;
        Pencere.OdakIzni(new WindowInteropHelper(this).Handle, false);
        if (!_alan.IsMouseOver) Planla(false, 320);
    }

    /// <summary>Dosya rafa gider. Metinle ne yapılacağı ise bırakınca sorulur.</summary>
    private void BirakmayiAc(SekmeCubugu cubuk, AdaSekmesi? raf)
    {
        _alan.AllowDrop = true;
        bool Dosya(DragEventArgs e) => raf is not null && e.Data.GetDataPresent(DataFormats.FileDrop);
        bool Metin(DragEventArgs e) => _baglam.Bayrak("ada-metin") && !e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetDataPresent(DataFormats.UnicodeText);
        void Bak(DragEventArgs e)
        {
            e.Handled = true;
            // Taşıma hiç seçilmez: seçilseydi metin kaynağından silinirdi. Yalnızca bağlantı veren kaynaklar da olur.
            e.Effects = !Dosya(e) && !Metin(e) ? DragDropEffects.None
                : e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.Link & e.AllowedEffects;
        }
        // Tidebar'ın kendi öğesi sürüklenirken ada açılır ve bırakılan yeri sekmenin kendisi seçer.
        Tasima.Hedef(_alan, m => { MetniSor(m); return false; });
        _alan.PreviewDragEnter += (_, e) =>
        {
            if (Tasima.Ic(e.Data)) { Planla(true, 60); return; }
            Bak(e);
            if (e.Effects == DragDropEffects.None) return;
            if (Dosya(e)) cubuk.Sec(raf!);
            Planla(true, 60);
        };
        _alan.PreviewDragOver += (_, e) => { if (!Tasima.Ic(e.Data)) Bak(e); };
        _alan.DragLeave += (_, _) => Planla(false, 500);
        _alan.PreviewDrop += (_, e) =>
        {
            if (Tasima.Ic(e.Data)) return;
            Bak(e);
            if (e.Effects == DragDropEffects.None) return;
            if (Dosya(e)) { if (e.Data.GetData(DataFormats.FileDrop) is string[] yollar) raf!.DosyaAl!(yollar); return; }
            if (e.Data.GetData(DataFormats.UnicodeText) is not string m || m.Trim().Length == 0) return;
            MetniSor(m.Trim());
        };
        void MetniSor(string m)
        {
            var onceki = _sekmeIcerigi.Content;
            _naz.Stop();
            _sekmeIcerigi.Content = new MetinBirakma(_baglam, m.Length > MetinBirakma.EnUzun ? m[..MetinBirakma.EnUzun] : m, () => { if (_sekmeIcerigi.Content is MetinBirakma) _sekmeIcerigi.Content = onceki; });
        }
    }

    /// <summary>Açık kartın ekranda kapladığı yer, fiziksel piksel.</summary>
    internal static Dikdortgen AcikYer(Ekran e, Tidebar.Core.Ayar.Ayarlar a)
    {
        if (a.AdaBicimi != KutuBicimi.Serbest) return Yapisik(e, a).Pencere;
        var ((orta, ust), yarim) = (Konum(e, a), (int)(Panel.Width / 2 * e.Olcek));
        return new(orta - yarim, ust, orta + yarim, ust + (int)((Panel.Height + UstBosluk) * e.Olcek));
    }
    private void HemenKapan() => Planla(false, 250);

    private void Planla(bool buyuk, int ms)
    {
        _gecikme.Stop();
        if (_buyuk == buyuk || buyuk && _eylem is not null) return;
        _gecikme.Tag = buyuk;
        _gecikme.Interval = TimeSpan.FromMilliseconds(ms);
        _gecikme.Start();
    }

    private void GecikmeBitti()
    {
        _gecikme.Stop();
        // Sekme sürüklenirken imleç dışarı taşabilir; bırakılana kadar açık kal.
        // Yazı yazarken veya sağ tık menüsü açıkken de kapanma.
        if (_gecikme.Tag is false && (Mouse.LeftButton == MouseButtonState.Pressed || Mouse.Captured is not null || _yaziliyor)) { _gecikme.Start(); return; }
        _buyuk = _gecikme.Tag is true;
        if (_buyuk) { OncekiniTut(); _baglam.AdaAcildiBildir(); if (_sekmeIcerigi.Content is FrameworkElement ic) Dispatcher.InvokeAsync(() => Hareket.SiraylaGetir(ic), DispatcherPriority.Loaded); } else _panel = false;
        Hedefle();
        // İmleç kıpırdamadan açılırsa eğik kalmasın.
        ImleceBak(Pencere.Imlec());
    }

    private void Hedefle()
    {
        var hapEni = _iletiSatiri.Visibility == Visibility.Visible ? Math.Max(Hap.Width, _iletiSatiri.DesiredSize.Width + 36) : _hapEni;
        _baglam.AdaAcik = _buyuk;
        _baglam.AdaSade = !_buyuk && _iletiSatiri.Visibility != Visibility.Visible;
        if (_buyuk || _iletiSatiri.Visibility == Visibility.Visible) _nokta = false;
        if (_adacik) AdaciklariHedefle();
        var b = !_buyuk || _adacik ? _nokta ? Nokta : Kenarda && _iletiSatiri.Visibility != Visibility.Visible ? new Size(DikEn, DikBoy) : new Size(hapEni, Hap.Height) : _panel ? Panel : Kart;
        // Kapanırken içerik eski boyunda kalır, yalnızca solar.
        if (_buyuk && !_adacik) KartBoyunuYaz(b);
        (_en.Hedef, _boy.Hedef) = (b.Width, b.Height);
        _kose.Hedef = _buyuk && !_adacik ? (_panel ? PanelKosesi : KartKosesi) * _olcu.Kose / 100 : _nokta ? b.Height / 2 : Math.Min(b.Width, b.Height) / 2 * _olcu.Kose / 100;
        _acik.Hedef = _buyuk ? 1 : 0;
        foreach (var y in (Yay[])[_en, _boy, _kose, _kartEn, _kartYuk]) Hareket.Ayarla(y, _buyuk || _iletiSatiri.Visibility == Visibility.Visible);
        (_acik.Sertlik, _acik.Sonum) = _buyuk ? (260, 30) : (520, 44);
        if (AnimasyonMotoru.HareketAzalt)
        {
            foreach (var y in (Yay[])[_en, _boy, _kose, _acik, _x, _y, .. AdacikYaylari]) y.Atla(y.Hedef);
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
        _x.Ilerle(saniye);
        _y.Ilerle(saniye);
        foreach (var y in AdacikYaylari) y.Ilerle(saniye);
        _nefes = Math.Min(NefesSuresi, _nefes + saniye);
        Yerles();
        return !(_en.Durdu && _boy.Durdu && _kose.Durdu && _acik.Durdu && _x.Durdu && _y.Durdu && _nefes >= NefesSuresi && Array.TrueForAll(AdacikYaylari, y => y.Durdu));
    }

    private void Yerles()
    {
        var a = Math.Clamp(_acik.Deger, 0, 1);
        _halka.Opacity = _adacik ? 1 : 1 - Math.Min(1, a * 2.5);
        if (!_adacik) _dalga.Opacity = _pikapKutusu.Opacity = _halka.Opacity * Math.Clamp((_en.Deger - 70) / 50, 0, 1);
        _hapIcerik.Opacity = _yuz.Opacity = _cizgi.Opacity = _halka.Opacity * Math.Clamp((_en.Deger - 70) / 50, 0, 1);
        _dikSaat.Opacity = (_adacik ? 1 : 1 - Math.Min(1, a * 2.5)) * Math.Clamp((_boy.Deger - 50) / 20, 0, 1);
        _kartIcerik.Opacity = Math.Max(0, a * 1.6 - 0.6);
        _kartIcerik.Visibility = a > 0.02 ? Visibility.Visible : Visibility.Collapsed;
        var kose = Math.Min(_kose.Deger, Math.Min(_en.Deger, _boy.Deger) / 2);
        _halka.Kose = kose * Palet.Tek.Tema.Kose;
        var n = 1 + 0.01 * Math.Sin(Math.PI * _nefes / NefesSuresi);
        var (en, boy) = (_en.Deger * n, _boy.Deger * n);
        var g = new Rect(Pay + (Panel.Width - en) / 2, UstBosluk, en, boy);
        if (Bicim is var b and not KutuBicimi.Serbest) g = GovdeYeri(Yapisik(Ekran, _baglam.Ayarlar.Simdiki), b, en, boy);
        g.Offset(_x.Deger, Math.Max(-g.Y, _y.Deger));
        SekilAyarla(g.X, g.Y, g.Width, g.Height, kose);
        if (_adacik) AdaciklariYerlestir(g, a);
    }
}
