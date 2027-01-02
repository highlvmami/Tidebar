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
        var m = _medya = new Medya { KapakEni = 176 };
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

/// <summary>
/// Kapak, şarkının adı ve düğmeler. Adanın altında durur, sürüklenince bırakıldığı yerde kalır.
/// Köşeye bırakılınca kare kapağa, yan kenara bırakılınca dikey şeride, dışarı itilince küçük bir uca dönüşür.
/// </summary>
internal sealed class MiniOynatici : KatmanPenceresi
{
    protected override string Parca => "ada";
    protected override bool OdaktaSoluk => true;

    private const double En = 336, Boy = 60, Pay = 10, KapakBoyu = 44, AdaArasi = 8, UstBosluk = 8, SesAdimi = 0.04, Taban = 160;
    private readonly Baglam _baglam;
    private readonly Medya _medya;
    private readonly ImageBrush _kapak = new() { Stretch = Stretch.UniformToFill };
    private readonly Border _renk = new() { Opacity = 0.26, IsHitTestVisible = false };
    private readonly TextBlock _ad = Yazi(FontWeights.SemiBold, 1), _sanatci = Yazi(FontWeights.Normal, 0.8), _koseSanatci = Yazi(FontWeights.Normal, 0.85);
    private readonly KayanYazi _koseAdi = new(Yazi(FontWeights.SemiBold, 1));
    private readonly ScaleTransform _oran = new(0, 1), _dikOran = new(1, 0);
    private readonly DispatcherTimer _saniye = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) }, _sesYazisi = new() { Interval = TimeSpan.FromSeconds(1.2) };
    private readonly List<Button> _oynatlar = [];
    private readonly List<FrameworkElement> _ilerlemeler = [];
    private readonly Grid _serbest, _kose, _serit, _uc, _koseOrtu;
    private readonly Grid _ic = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private MuzikBicimi _bicim;
    private int _boy = 1, _tekerlek;
    private MuzikBicimi _birakilinca;
    private YapismaIzi? _iz;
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
        (_serbest, _kose, _serit, _uc) = (SerbestKur(), KoseKur(out _koseOrtu), SeritKur(), UcKur());
        _saniye.Tick += (_, _) => IlerlemeyiYaz();
        _sesYazisi.Tick += (_, _) => { _sesYazisi.Stop(); SanatciyiYaz(); };
        foreach (var g in (Grid[])[_serbest, _kose, _serit, _uc]) _ic.Children.Add(g);
        Govde.Child = _ic;
        // Kapak temiz dursun diye düğmeler yalnızca imleç üstündeyken görünür.
        Govde.MouseEnter += (_, _) => KoseOrtusu(1);
        Govde.MouseLeave += (_, _) => KoseOrtusu(0);
        Govde.Cursor = Cursors.Hand;

        Govde.MouseLeftButtonDown += (_, e) =>
        {
            (_basildi, _basilanYer) = (Pencere.Imlec(), _bicim == MuzikBicimi.Serbest ? Konum() : ImlecinYeri());
            Govde.CaptureMouse();
            e.Handled = true;
        };
        Govde.MouseMove += (_, _) => Suruklendi();
        Govde.MouseLeftButtonUp += (_, _) =>
        {
            if (_basildi is null) return;
            var tasindi = _suruklenen is not null;
            Birak();
            if (tasindi) return;
            if (MiniMuzik.Sakli(_bicim)) _baglam.Ayarlar.Degistir(a => a.MuzikBicimi = MiniMuzik.Ac(a.MuzikBicimi));
            else _baglam.SekmeIste("muzik");
        };
        Govde.MouseWheel += (_, e) => { e.Handled = true; if (Keyboard.Modifiers == ModifierKeys.Control) SesiDegistir(e.Delta > 0 ? SesAdimi : -SesAdimi); else BoyDegistir(e.Delta); };
        // Yakalama başka bir pencereye geçerse pencere imlece yapışık kalmasın.
        Govde.LostMouseCapture += (_, _) => Birak();

        medya.Degisti += Yaz;
        baglam.AdaAcikDegisti += Gorun;
        baglam.Ayarlar.Degisti += AyarDegisti;
        BicimUygula();
        Yaz();
        Yerles();
    }

    // Arkadaki sayfanın yazıları şarkının adına karışmasın.
    protected override double EnAzDoluluk => 0.9;

    protected override void OnClosed(EventArgs e)
    {
        _iz?.Close();
        _saniye.Stop();
        _sesYazisi.Stop();
        _medya.Degisti -= Yaz;
        _baglam.AdaAcikDegisti -= Gorun;
        _baglam.Ayarlar.Degisti -= AyarDegisti;
        base.OnClosed(e);
    }

    /// <summary>Saklı uç ekranın kenarında kesilir; öbür ekrana taşmaz.</summary>
    protected override Dikdortgen Yer
    {
        get
        {
            var (g, p) = (GovdeYeri, (int)(Pay * Ekran.Olcek));
            return new(g.Sol - (_bicim == MuzikBicimi.SolSakli ? 0 : p), g.Ust - p, g.Sag + (_bicim == MuzikBicimi.SagSakli ? 0 : p), g.Alt + p);
        }
    }

    /// <summary>Gövdenin ekrandaki yeri, fiziksel piksel.</summary>
    private Dikdortgen GovdeYeri
    {
        get
        {
            if (_bicim != MuzikBicimi.Serbest) return Yapisik(_bicim, _baglam.Ayarlar.Simdiki.MuzikDikey);
            var (orta, ust) = _suruklenen ?? Konum();
            var (en, boy) = Boyut;
            return new(orta - en / 2, ust, orta - en / 2 + en, ust + boy);
        }
    }

    /// <summary>Serbest biçimin eni ve boyu, fiziksel piksel.</summary>
    private (int En, int Boy) Boyut
    {
        get
        {
            var (en, boy) = MiniMuzik.Olcu(MuzikBicimi.Serbest, _boy);
            return ((int)Math.Ceiling(en * Ekran.Olcek), (int)Math.Ceiling(boy * Ekran.Olcek));
        }
    }

    private Dikdortgen Yapisik(MuzikBicimi b, double orta)
    {
        var (c, o) = (Ekran.CalismaAlani, Ekran.Olcek);
        var y = MiniMuzik.Yer(b, _boy, orta, c.Genislik / o, c.Yukseklik / o, Bosluk());
        var (sol, ust) = (c.Sol + (int)Math.Round(y.X * o), c.Ust + (int)Math.Round(y.Y * o));
        return new(sol, ust, sol + (int)Math.Ceiling(y.En * o), ust + (int)Math.Ceiling(y.Boy * o));
    }

    /// <summary>Dock, sol alttaki araçlar ve sağ alttaki masaüstü düğmesi açılınca oynatıcı altlarında kalmaz.</summary>
    private MiniBosluk Bosluk()
    {
        var a = _baglam.Ayarlar.Simdiki;
        bool Acik(string m) => a.Moduller.GetValueOrDefault(m, true);
        double Dock(DockKenar k) => Acik("dock") && a.DockKenar == k ? DockAlani.DockPenceresi.Pay(a) : MiniMuzik.Ust;
        return new(Dock(DockKenar.Sol), Dock(DockKenar.Sag), Dock(DockKenar.Alt), Math.Max(MiniMuzik.Ust, Acik("masaustu-dugmesi") ? 72 : 0));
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
        var (e, yarim, boy) = (Ekran.Alan, Boyut.En / 2 + (int)(8 * Ekran.Olcek), Boyut.Boy + (int)(8 * Ekran.Olcek));
        return (Math.Clamp(orta, e.Sol + yarim, e.Sag - yarim), Math.Clamp(ust, e.Ust, e.Alt - boy));
    }

    /// <summary>Yapışıkken sürüklemeye başlanınca yatay oynatıcı imlecin altına gelir.</summary>
    private (int, int) ImlecinYeri() { var n = Pencere.Imlec(); return (n.X, n.Y - Boyut.Boy / 2); }

    private void Suruklendi()
    {
        if (_basildi is not { } b) return;
        var n = Pencere.Imlec();
        var (dx, dy) = (n.X - b.X, n.Y - b.Y);
        if (_suruklenen is null && Math.Abs(dx) + Math.Abs(dy) < 8 * Ekran.Olcek) return;
        var (orta, ust) = (_basilanYer.Orta + dx, _basilanYer.Ust + dy);
        _suruklenen = Sigdir(orta, ust);
        // Adanın altına yaklaşınca kendi yerine yapışır.
        var ev = Ev();
        if (Math.Abs(_suruklenen.Value.Orta - ev.Orta) < 30 * Ekran.Olcek && Math.Abs(_suruklenen.Value.Ust - ev.Ust) < 24 * Ekran.Olcek) _suruklenen = ev;
        if (_bicim != MuzikBicimi.Serbest) { _bicim = MuzikBicimi.Serbest; BicimGoster(); }
        IzGoster(orta, ust, n.X);
        Tasi();
        Yerles();
    }

    /// <summary>Bırakılınca yapışacağı yeri soluk bir çerçeveyle gösterir.</summary>
    private void IzGoster(int orta, int ust, int imlec)
    {
        var (c, o, (en, boy)) = (Ekran.CalismaAlani, Ekran.Olcek, Boyut);
        _birakilinca = MiniMuzik.Sec(new((orta - en / 2 - c.Sol) / o, (ust - c.Ust) / o, en / o, boy / o), (imlec - c.Sol) / o, c.Genislik / o, c.Yukseklik / o);
        if (_birakilinca == MuzikBicimi.Serbest) { _iz?.Hide(); return; }
        _iz ??= new YapismaIzi();
        _iz.Goster(Yapisik(_birakilinca, Ortasi(ust)), MiniMuzik.Koseli(_birakilinca) ? KoseYaricapi * MiniMuzik.Oran(_boy) : 20);
    }

    private double Ortasi(int ust) => Math.Clamp((ust + Boyut.Boy / 2.0 - Ekran.CalismaAlani.Ust) / Ekran.CalismaAlani.Yukseklik, 0, 1);

    private void Birak()
    {
        _basildi = null;
        if (_suruklenen is { } s)
        {
            var (e, evde) = (Ekran.Alan, s == Ev());
            var yeni = _birakilinca;
            _birakilinca = MuzikBicimi.Serbest;
            _iz?.Hide();
            _suruklenen = null;
            _baglam.Ayarlar.Degistir(a =>
            {
                a.MuzikBicimi = yeni;
                if (yeni != MuzikBicimi.Serbest) a.MuzikDikey = Ortasi(s.Ust);
                else (a.MuzikYatay, a.MuzikDikey) = evde ? ((double?)null, 0d) : ((double)(s.Orta - e.Sol) / e.Genislik, (double)(s.Ust - e.Ust) / e.Yukseklik);
            });
            Tasi();
            Gorun();
        }
        if (Govde.IsMouseCaptured) Govde.ReleaseMouseCapture();
    }

    private void AyarDegisti()
    {
        if (_suruklenen is not null) return;
        BicimUygula();
        Tasi();
        Yerles();
    }

    /// <summary>Ayardaki biçime ve boya geçer. Değiştiyse yeni yerinde küçükten büyüyerek belirir.</summary>
    private void BicimUygula()
    {
        var a = _baglam.Ayarlar.Simdiki;
        if (_bicim == a.MuzikBicimi && _boy == a.MuzikBoyu && _ic.Width > 0) return;
        var yer = _bicim != a.MuzikBicimi;
        (_bicim, _boy) = (a.MuzikBicimi, a.MuzikBoyu);
        BicimGoster();
        if (!IsLoaded || AnimasyonMotoru.HareketAzalt || _acik.Hedef == 0) return;
        _acik.Atla(yer ? 0.35 : 0.86);
        Gorun();
    }

    private void BicimGoster()
    {
        foreach (var (g, acik) in ((Grid, bool)[])[(_serbest, _bicim == MuzikBicimi.Serbest), (_kose, MiniMuzik.Koseli(_bicim)), (_serit, MiniMuzik.Kenarli(_bicim)), (_uc, MiniMuzik.Sakli(_bicim))])
            g.Visibility = acik ? Visibility.Visible : Visibility.Collapsed;
        var (en, boy) = MiniMuzik.Olcu(_bicim, 1);
        (_ic.Width, _ic.Height) = (en - 2, boy - 2);
        var o = MiniMuzik.Sakli(_bicim) ? 1 : MiniMuzik.Oran(_boy);
        _ic.LayoutTransform = o == 1 ? null : new ScaleTransform(o, o);
        KoseOrtusu(IsMouseOver ? 1 : 0);
    }

    private void KoseOrtusu(double hedef) => _koseOrtu.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(hedef, AnimasyonMotoru.HareketAzalt ? TimeSpan.Zero : TimeSpan.FromMilliseconds(160)));

    /// <summary>Küçük, orta ve büyük boy arasında geçer. Dokunmatik yüzeyin küçük adımları birikir.</summary>
    private void BoyDegistir(int delta)
    {
        if (MiniMuzik.Sakli(_bicim) || _basildi is not null) return;
        if (Math.Sign(delta) != Math.Sign(_tekerlek)) _tekerlek = 0;
        _tekerlek += delta;
        if (Math.Abs(_tekerlek) < Mouse.MouseWheelDeltaForOneLine) return;
        var yeni = MiniMuzik.BoySec(_boy, Math.Sign(_tekerlek));
        _tekerlek = 0;
        if (yeni != _boy) _baglam.Ayarlar.Degistir(a => a.MuzikBoyu = yeni);
    }

    private void Yaz()
    {
        if (_medya.Var)
        {
            _koseAdi.Metin = _ad.Text = string.IsNullOrWhiteSpace(_medya.Baslik) ? Dil.C("Adsız") : _medya.Baslik;
            _serit.ToolTip = _uc.ToolTip = _medya.Sanatci.Length > 0 ? $"{_ad.Text}\n{_medya.Sanatci}" : _ad.Text;
            if (!_sesYazisi.IsEnabled) SanatciyiYaz();
            foreach (var d in _oynatlar)
            {
                ((TextBlock)d.Content).Text = _medya.Caliyor ? "\uE769" : "\uE768";
                SimgeOrtala.Yap((TextBlock)d.Content, dolu: true);
                Adla(d, _medya.Caliyor ? Dil.C("Duraklat") : Dil.C("Oynat"));
            }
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
        _sanatci.Text = _koseSanatci.Text = metin;
        _koseSanatci.Visibility = _sanatci.Visibility = metin.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Ctrl ile tekerlek Windows'un sesini değiştirir, yeni düzey kısa süre sanatçının yerinde yazar.</summary>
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
        foreach (var i in _ilerlemeler) i.Visibility = oran is null ? Visibility.Collapsed : Visibility.Visible;
        _oran.ScaleX = _dikOran.ScaleY = oran ?? 0;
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
        var (ada, ben, o) = (AdaPenceresi.Konum(Ekran, _baglam.Ayarlar.Simdiki), GovdeYeri, Ekran.Olcek);
        return ben.Sol < ada.Orta + AdaPenceresi.AcikBoy.Width / 2 * o && ben.Sag > ada.Orta - AdaPenceresi.AcikBoy.Width / 2 * o && ben.Ust < ada.Ust + (AdaPenceresi.AcikBoy.Height + UstBosluk) * o && ben.Alt > ada.Ust;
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
        var (tamEn, tamBoy) = MiniMuzik.Olcu(_bicim, _boy);
        var (en, boy) = a > 0.02 ? (tamEn * (0.8 + 0.2 * a), tamBoy * (0.6 + 0.4 * a)) : (0, 0);
        _ic.Opacity = Math.Clamp(a * 2 - 1, 0, 1);
        var koseli = MiniMuzik.Koseli(_bicim);
        var kose = koseli ? KoseYaricapi * MiniMuzik.Oran(_boy) : 20.0 * AdaPenceresi.OlcuAl(_baglam.Ayarlar.Simdiki).Kose / 100;
        // İçerik boya göre büyütülür, köşesi büyümeden önceki ölçüdedir.
        var ic = new CornerRadius(Math.Max(0, (kose * Palet.Tek.Tema.Kose - 1) / MiniMuzik.Oran(_boy)));
        _renk.CornerRadius = ic;
        foreach (var k in _koseZeminleri) k.CornerRadius = ic;
        // Yapışık biçim ait olduğu köşeden veya kenardan büyür.
        var (sol, sakli) = (MiniMuzik.Solda(_bicim), MiniMuzik.Sakli(_bicim));
        var x = _bicim == MuzikBicimi.Serbest ? Pay + (tamEn - en) / 2 : sakli ? (sol ? -UcTasma - (tamEn - en) : Pay + tamEn - en) : sol ? Pay : Pay + tamEn - en;
        var y = _bicim is MuzikBicimi.SolAlt or MuzikBicimi.SagAlt ? Pay + tamBoy - boy : MiniMuzik.Kenarli(_bicim) || sakli ? Pay + (tamBoy - boy) / 2 : Pay;
        SekilAyarla(x, y, en + (sakli ? UcTasma : 0), boy, sakli ? 12 : kose);
    }

    /// <summary>Saklı ucun ekranın dışında kalan parçası; kenara bakan köşeleri düz görünür.</summary>
    private const double UcTasma = 14, KoseYaricapi = 24;
    private readonly List<Border> _koseZeminleri = [];

    private TextBlock Nota(double boy)
    {
        var n = new TextBlock { Text = "\uE8D6", FontSize = boy, Opacity = 0.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        n.SetResourceReference(TextBlock.FontFamilyProperty, "Simgeler");
        return n;
    }

    private Grid Kapak(double boy, Thickness pay) => new()
    {
        Width = boy, Height = boy, Margin = pay,
        Children = { new Border { Kose = 12, Background = Palet.OrtuFircasi(30) }, Nota(20), new Border { Kose = 12, Background = _kapak } },
    };

    private Button Oynat(double simge) { var d = Dugme("\uE768", Dil.C("Oynat"), _medya.CalDuraklat, simge); _oynatlar.Add(d); return d; }
    private Button OncekiDugme() => Dugme("\uE892", Dil.C("Önceki"), _medya.Onceki, 14);
    private Button SonrakiDugme() => Dugme("\uE893", Dil.C("Sonraki"), _medya.Sonraki, 14);
    private Button Birakan() { var d = Dugme("\uE77A", Dil.C("Sabitlemeyi kaldır"), _baglam.MuzikSabitle, 13); d.Opacity = 0.7; return d; }

    private Grid Cizgi(bool dik, Thickness pay, bool beyaz = false)
    {
        var dolu = new Border { CornerRadius = new CornerRadius(1), RenderTransform = dik ? _dikOran : _oran, RenderTransformOrigin = new Point(0, dik ? 1 : 0) };
        // Vurgu rengi kapaktan gelir; kapağın üstünde görünmez, orada çizgi beyazdır.
        if (beyaz) dolu.Background = Brushes.White; else dolu.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        var g = new Grid { Margin = pay, IsHitTestVisible = false, Children = { new Border { CornerRadius = new CornerRadius(1), Background = Palet.OrtuFircasi(40) }, dolu } };
        if (dik) g.Width = 3; else (g.Height, g.VerticalAlignment) = (2, VerticalAlignment.Bottom);
        _ilerlemeler.Add(g);
        return g;
    }

    private Grid SerbestKur()
    {
        var (kapak, dugmeler) = (Kapak(KapakBoyu, new Thickness(7, 0, 10, 0)), new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 8, 0),
            Children = { OncekiDugme(), Oynat(18), SonrakiDugme(), Birakan() },
        });
        DockPanel.SetDock(kapak, Dock.Left);
        DockPanel.SetDock(dugmeler, Dock.Right);
        var satir = new DockPanel { Children = { kapak, dugmeler, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _ad, _sanatci } } } };
        return new Grid { Children = { _renk, satir, Cizgi(false, new Thickness(7 + KapakBoyu + 10, 0, 20, 4)) } };
    }

    /// <summary>Kare kapak. Ad ve düğmeler imleç gelince kapağın üstünde belirir.</summary>
    private Grid KoseKur(out Grid ortu)
    {
        var (bos, kapak, karart) = (new Border { Background = Palet.OrtuFircasi(30) }, new Border { Background = _kapak }, new Border { Background = new SolidColorBrush(Color.FromArgb(178, 0, 0, 0)) });
        _koseZeminleri.AddRange([bos, kapak, karart]);
        var cik = Birakan();
        (cik.HorizontalAlignment, cik.VerticalAlignment, cik.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(6));
        var dugmeler = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { OncekiDugme(), Oynat(24), SonrakiDugme() } };
        foreach (Button d in dugmeler.Children) (d.Width, d.Height) = (40, 40);
        foreach (var d in (Button[])[cik, .. dugmeler.Children.OfType<Button>()]) d.Foreground = Brushes.White;
        var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(14, 0, 14, 14), Children = { _koseAdi, _koseSanatci } };
        System.Windows.Documents.TextElement.SetForeground(yazi, Brushes.White);
        var golge = new Border { Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(130, 0, 0, 0), new Point(0, 0.8), new Point(0, 1)), IsHitTestVisible = false };
        _koseZeminleri.Add(golge);
        ortu = new Grid { Opacity = 0, Children = { karart, dugmeler, cik, yazi } };
        return new Grid { Children = { bos, Nota(40), kapak, golge, ortu, Cizgi(false, new Thickness(18, 0, 18, 7), beyaz: true) } };
    }

    /// <summary>Kenardaki dikey şerit: üstte kapak, altında düğmeler.</summary>
    private Grid SeritKur() => new()
    {
        Children = { new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Children = { Kapak(KapakBoyu, new Thickness(0, 7, 0, 12)), OncekiDugme(), Oynat(18), SonrakiDugme(), Birakan() } } },
    };

    /// <summary>Ekranın kenarında kalan uç: şarkının ilerlemesi dik bir çizgide durur.</summary>
    private Grid UcKur() => new() { Children = { Cizgi(true, new Thickness(0, 14, 0, 14)) } };

    private Button Dugme(string simge, string ad, Action yap, double boy)
    {
        var d = new Button { Style = (Style)FindResource("SimgeDugmesi"), Width = 32, Height = 32, Content = new TextBlock { Text = simge, Style = (Style)FindResource("Simge"), FontSize = boy } };
        SimgeOrtala.Yap((TextBlock)d.Content, dolu: false);
        Adla(d, ad);
        d.Click += (_, _) => yap();
        return d;
    }

    private static void Adla(Button d, string ad) { d.ToolTip = ad; AutomationProperties.SetName(d, ad); }
    private static TextBlock Yazi(FontWeight kalinlik, double opaklik) => new() { Boy = 13, FontWeight = kalinlik, Opacity = opaklik, TextTrimming = TextTrimming.CharacterEllipsis };
}
