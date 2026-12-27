using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Ada;

/// <summary>Sabitlenen müzik: çalan bir şey varken ekranda duran küçük oynatıcı.</summary>
internal sealed class MiniOynaticiModulu(Baglam baglam) : IModul
{
    private Medya? _medya;
    private EkranPencereleri<MiniOynatici>? _pencereler;

    public void Baslat()
    {
        baglam.MuzikSabit = true;
        var m = _medya = new Medya { KapakIste = true };
        _pencereler = new(baglam, e => new MiniOynatici(e, baglam, m));
        _pencereler.Baslat();
        m.Baslat();
    }

    public void Durdur()
    {
        baglam.MuzikSabit = false;
        _pencereler?.Dispose();
        _medya?.Dispose();
        (_pencereler, _medya) = (null, null);
    }
}

/// <summary>Kapak, şarkının adı ve düğmeler. Adanın altında durur, sürüklenince bırakıldığı yerde kalır.</summary>
internal sealed class MiniOynatici : KatmanPenceresi
{
    protected override string Parca => "ada";
    protected override bool OdaktaSoluk => true;

    private const double En = 336, Boy = 60, Pay = 10, KapakBoyu = 44, AdaArasi = 8, UstBosluk = 8, SesAdimi = 0.04;
    private readonly Baglam _baglam;
    private readonly Medya _medya;
    private readonly ImageBrush _kapak = new() { Stretch = Stretch.UniformToFill };
    private readonly Border _renk = new() { Opacity = 0.26, IsHitTestVisible = false };
    private readonly TextBlock _ad = Yazi(FontWeights.SemiBold, 1), _sanatci = Yazi(FontWeights.Normal, 0.8);
    private readonly TextBlock _nota = new() { Text = "\uE8D6", FontSize = 20, Opacity = 0.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly ScaleTransform _oran = new(0, 1);
    private readonly Grid _ilerleme;
    private readonly DispatcherTimer _saniye = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) }, _sesYazisi = new() { Interval = TimeSpan.FromSeconds(1.2) };
    private readonly Button _oynat;
    private readonly Grid _ic;
    private readonly Yay _acik = new(0, sertlik: 260, sonum: 26, esik: 0.002);
    private readonly Func<double, bool> _kare;
    private ImageSource? _sonKapak;
    private (int X, int Y)? _basildi;
    private (int Orta, int Ust) _basilanYer;
    private (int Orta, int Ust)? _suruklenen;

    public MiniOynatici(Ekran ekran, Baglam baglam, Medya medya) : base(ekran, baglam.Gorunum)
    {
        (_baglam, _medya, _kare) = (baglam, medya, Kare);
        Title = Dil.C("Tidebar sabitlenen müzik");
        AutomationProperties.SetName(Govde, Dil.C("Sabitlenen müzik"));
        _nota.SetResourceReference(TextBlock.FontFamilyProperty, "Simgeler");
        var kapak = new Grid
        {
            Width = KapakBoyu, Height = KapakBoyu, Margin = new Thickness(7, 0, 10, 0),
            Children = { new Border { Kose = 12, Background = Palet.OrtuFircasi(30) }, _nota, new Border { Kose = 12, Background = _kapak } },
        };
        _oynat = Dugme("\uE768", Dil.C("Oynat"), medya.CalDuraklat, 18);
        var cik = Dugme("\uE77A", Dil.C("Sabitlemeyi kaldır"), baglam.MuzikSabitle, 13);
        cik.Opacity = 0.7;
        var dugmeler = new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 8, 0),
            Children = { Dugme("\uE892", Dil.C("Önceki"), medya.Onceki, 14), _oynat, Dugme("\uE893", Dil.C("Sonraki"), medya.Sonraki, 14), cik },
        };
        DockPanel.SetDock(kapak, Dock.Left);
        DockPanel.SetDock(dugmeler, Dock.Right);
        var satir = new DockPanel { Children = { kapak, dugmeler, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _ad, _sanatci } } } };
        var dolu = new Border { CornerRadius = new CornerRadius(1), RenderTransform = _oran };
        dolu.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        _ilerleme = new Grid
        {
            Height = 2, Margin = new Thickness(7 + KapakBoyu + 10, 0, 20, 4), VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false,
            Children = { new Border { CornerRadius = new CornerRadius(1), Background = Palet.OrtuFircasi(40) }, dolu },
        };
        _saniye.Tick += (_, _) => IlerlemeyiYaz();
        _sesYazisi.Tick += (_, _) => { _sesYazisi.Stop(); SanatciyiYaz(); };
        _ic = new Grid { Width = En - 2, Height = Boy - 2, Children = { _renk, satir, _ilerleme } };
        Govde.Child = _ic;
        Govde.Cursor = Cursors.Hand;

        Govde.MouseLeftButtonDown += (_, e) =>
        {
            (_basildi, _basilanYer) = (Pencere.Imlec(), Konum());
            Govde.CaptureMouse();
            e.Handled = true;
        };
        Govde.MouseMove += (_, _) => Suruklendi();
        Govde.MouseLeftButtonUp += (_, _) =>
        {
            if (_basildi is null) return;
            var tasindi = _suruklenen is not null;
            Birak();
            if (!tasindi) _baglam.SekmeIste("muzik");
        };
        Govde.MouseWheel += (_, e) => { e.Handled = true; SesiDegistir(e.Delta > 0 ? SesAdimi : -SesAdimi); };
        // Yakalama başka bir pencereye geçerse pencere imlece yapışık kalmasın.
        Govde.LostMouseCapture += (_, _) => Birak();

        medya.Degisti += Yaz;
        baglam.AdaAcikDegisti += Gorun;
        baglam.Ayarlar.Degisti += AyarDegisti;
        Yaz();
        Yerles();
    }

    protected override void OnClosed(EventArgs e)
    {
        _saniye.Stop();
        _sesYazisi.Stop();
        _medya.Degisti -= Yaz;
        _baglam.AdaAcikDegisti -= Gorun;
        _baglam.Ayarlar.Degisti -= AyarDegisti;
        base.OnClosed(e);
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var (orta, ust) = _suruklenen ?? Konum();
            var (en, boy, pay) = ((int)Math.Ceiling((En + 2 * Pay) * Ekran.Olcek), (int)Math.Ceiling((Boy + 2 * Pay) * Ekran.Olcek), (int)(Pay * Ekran.Olcek));
            return new(orta - en / 2, ust - pay, orta - en / 2 + en, ust - pay + boy);
        }
    }

    /// <summary>Oynatıcının ortası ve üst kenarı, fiziksel piksel.</summary>
    private (int Orta, int Ust) Konum()
    {
        var (a, e) = (_baglam.Ayarlar.Simdiki, Ekran.Alan);
        return a.MuzikYatay is { } x ? Sigdir(e.Sol + (int)(e.Genislik * x), e.Ust + (int)(e.Yukseklik * a.MuzikDikey)) : Ev();
    }

    /// <summary>Kendi yeri: adanın hemen altı.</summary>
    private (int Orta, int Ust) Ev()
    {
        var a = _baglam.Ayarlar.Simdiki;
        var (orta, ust) = AdaPenceresi.Konum(Ekran, a);
        return Sigdir(orta, ust + (int)((UstBosluk + AdaPenceresi.OlcuAl(a).HapBoyu + AdaArasi) * Ekran.Olcek));
    }

    private (int, int) Sigdir(int orta, int ust)
    {
        var (e, yarim, boy) = (Ekran.Alan, (int)((En / 2 + 8) * Ekran.Olcek), (int)((Boy + 8) * Ekran.Olcek));
        return (Math.Clamp(orta, e.Sol + yarim, e.Sag - yarim), Math.Clamp(ust, e.Ust, e.Alt - boy));
    }

    private void Suruklendi()
    {
        if (_basildi is not { } b) return;
        var n = Pencere.Imlec();
        var (dx, dy) = (n.X - b.X, n.Y - b.Y);
        if (_suruklenen is null && Math.Abs(dx) + Math.Abs(dy) < 8 * Ekran.Olcek) return;
        _suruklenen = Sigdir(_basilanYer.Orta + dx, _basilanYer.Ust + dy);
        // Adanın altına yaklaşınca kendi yerine yapışır.
        var ev = Ev();
        if (Math.Abs(_suruklenen.Value.Orta - ev.Orta) < 30 * Ekran.Olcek && Math.Abs(_suruklenen.Value.Ust - ev.Ust) < 24 * Ekran.Olcek) _suruklenen = ev;
        Tasi();
    }

    private void Birak()
    {
        _basildi = null;
        if (_suruklenen is { } s)
        {
            var (e, evde) = (Ekran.Alan, s == Ev());
            _baglam.Ayarlar.Degistir(a => (a.MuzikYatay, a.MuzikDikey) = evde ? ((double?)null, 0d) : ((double)(s.Orta - e.Sol) / e.Genislik, (double)(s.Ust - e.Ust) / e.Yukseklik));
            _suruklenen = null;
            Tasi();
            Gorun();
        }
        if (Govde.IsMouseCaptured) Govde.ReleaseMouseCapture();
    }

    private void AyarDegisti()
    {
        if (_suruklenen is not null) return;
        Tasi();
        Yerles();
    }

    private void Yaz()
    {
        if (_medya.Var)
        {
            _ad.Text = string.IsNullOrWhiteSpace(_medya.Baslik) ? Dil.C("Adsız") : _medya.Baslik;
            if (!_sesYazisi.IsEnabled) SanatciyiYaz();
            ((TextBlock)_oynat.Content).Text = _medya.Caliyor ? "\uE769" : "\uE768";
            Adla(_oynat, _medya.Caliyor ? Dil.C("Duraklat") : Dil.C("Oynat"));
            if (_sonKapak != _medya.Kapak)
            {
                _kapak.ImageSource = _sonKapak = _medya.Kapak;
                _renk.Background = _sonKapak is BitmapSource r && Moduller.DalgaModulu.Canli(r) is { } f ? new LinearGradientBrush(f.Color, Color.FromArgb(0, f.Color.R, f.Color.G, f.Color.B), 0) : null;
            }
        }
        Gorun();
    }

    private void SanatciyiYaz() => AltYaz(_medya.Sanatci);

    private void AltYaz(string metin)
    {
        _sanatci.Text = metin;
        _sanatci.Visibility = metin.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Tekerlek Windows'un sesini değiştirir, yeni düzey kısa süre sanatçının yerinde yazar.</summary>
    private void SesiDegistir(double fark)
    {
        if (Ses.Oku() is not { } s) return;
        if (s.Sessiz) Ses.SessizYaz(false);
        var duzey = Math.Clamp(s.Duzey + fark, 0, 1);
        Ses.DuzeyYaz(duzey);
        AltYaz(Dil.B($"Ses %{duzey * 100:0}"));
        _sesYazisi.Stop();
        _sesYazisi.Start();
    }

    private void IlerlemeyiYaz()
    {
        var oran = _medya.Oran;
        _ilerleme.Visibility = oran is null ? Visibility.Collapsed : Visibility.Visible;
        _oran.ScaleX = oran ?? 0;
    }

    /// <summary>Çalan bir şey yokken ve açık ada üstüne gelecekken geri çekilir.</summary>
    private void Gorun()
    {
        _acik.Hedef = _medya.Var && !(_baglam.AdaAcik && AdayaDeger()) ? 1 : 0;
        // Gizliyken veya şarkı duruyorken saniyede bir uyanmaya gerek yok.
        _saniye.IsEnabled = _acik.Hedef > 0 && _medya.Caliyor;
        if (_acik.Hedef > 0) IlerlemeyiYaz();
        if (AnimasyonMotoru.HareketAzalt) { _acik.Atla(_acik.Hedef); Yerles(); }
        else AnimasyonMotoru.Baslat(_kare, "ada");
    }

    private bool AdayaDeger()
    {
        var (ada, ben, o) = (AdaPenceresi.Konum(Ekran, _baglam.Ayarlar.Simdiki), Konum(), Ekran.Olcek);
        return Math.Abs(ada.Orta - ben.Orta) < (AdaPenceresi.AcikBoy.Width + En) / 2 * o && ben.Ust < ada.Ust + (AdaPenceresi.AcikBoy.Height + UstBosluk) * o && ben.Ust + Boy * o > ada.Ust;
    }

    private bool Kare(double saniye)
    {
        _acik.Ilerle(saniye);
        Yerles();
        return !_acik.Durdu;
    }

    private void Yerles()
    {
        var a = Math.Max(0, _acik.Deger);
        Govde.Visibility = a > 0.02 ? Visibility.Visible : Visibility.Hidden;
        var (en, boy) = a > 0.02 ? (En * (0.8 + 0.2 * a), Boy * (0.6 + 0.4 * a)) : (0, 0);
        _ic.Opacity = Math.Clamp(a * 2 - 1, 0, 1);
        var kose = 20.0 * AdaPenceresi.OlcuAl(_baglam.Ayarlar.Simdiki).Kose / 100;
        _renk.CornerRadius = new CornerRadius(Math.Max(0, kose * Palet.Tek.Tema.Kose - 1));
        SekilAyarla(Pay + (En - en) / 2, Pay, en, boy, kose);
    }

    private Button Dugme(string simge, string ad, Action yap, double boy)
    {
        var d = new Button { Style = (Style)FindResource("SimgeDugmesi"), Width = 32, Height = 32, Content = new TextBlock { Text = simge, Style = (Style)FindResource("Simge"), FontSize = boy } };
        Adla(d, ad);
        d.Click += (_, _) => yap();
        return d;
    }

    private static void Adla(Button d, string ad) { d.ToolTip = ad; AutomationProperties.SetName(d, ad); }
    private static TextBlock Yazi(FontWeight kalinlik, double opaklik) => new() { Boy = 13, FontWeight = kalinlik, Opacity = opaklik, TextTrimming = TextTrimming.CharacterEllipsis };
}
