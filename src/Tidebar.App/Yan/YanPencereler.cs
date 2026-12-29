using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Yan;

/// <param name="Kimlik">Bu sekmeyi açıp kapatan modülün kimliği.</param>
/// <param name="Baslik">Çekmecede sekmenin üstünde yazan özet; yoksa başlık çizilmez.</param>
internal sealed record YanSekme(string Kimlik, string Simge, string Ad, Func<FrameworkElement> Olustur, Func<string>? Baslik = null);

/// <summary>Kenardaki ince kulp. Tıklanınca veya içeri doğru çekilince panel açılır.</summary>
internal sealed class YanKulp : KatmanPenceresi
{
    protected override bool OdaktaSoluk => true;
    protected override string Parca => "panel";

    private const double Boy = 96, En = 14, Dar = 5;
    /// <summary>Sol üst köşe araç menüsünündür; sol kulp bu yüzden daha aşağıdadır.</summary>
    private const double SolOrta = 0.58, SagOrta = 0.42;
    private readonly bool _sol;
    private double? _basma;

    public YanKulp(Ekran ekran, Baglam baglam, bool sol, Action<Ekran, double?, bool> ac) : base(ekran, baglam.Gorunum)
    {
        _sol = sol;
        var ad = sol ? Dil.C("Sol panel") : Dil.C("Sağ panel");
        Title = Dil.B($"Tidebar {ad} kulpu");
        var dugme = new Button { Opacity = 0, Cursor = Cursors.Hand, Focusable = false };
        AutomationProperties.SetName(dugme, ad);
        dugme.Click += (_, _) => ac(ekran, null, false);
        dugme.PreviewMouseLeftButtonDown += (_, e) => _basma = PointToScreen(e.GetPosition(this)).X;
        dugme.PreviewMouseMove += (_, e) =>
        {
            if (_basma is not { } b || e.LeftButton != MouseButtonState.Pressed) return;
            var cekme = (PointToScreen(e.GetPosition(this)).X - b) / Ekran.Olcek * (sol ? 1 : -1);
            if (cekme < 6) return;
            _basma = null;
            dugme.ReleaseMouseCapture();
            ac(ekran, b, false);
        };
        dugme.PreviewMouseLeftButtonUp += (_, _) => _basma = null;
        Tasima.Bekleyince(dugme, () => ac(ekran, null, false), d => Tasima.Metin(d) || d.GetDataPresent(DataFormats.FileDrop));
        _ritim = () => { if (baglam.Bayrak("ritim") && !AnimasyonMotoru.HareketAzalt) Vur(); };
        baglam.AdaAcildi += _ritim;
        Closed += (_, _) => baglam.AdaAcildi -= _ritim;
        Govde.Child = dugme;
        ToolTip = ad;
        MouseEnter += (_, _) => Yerles(En);
        MouseLeave += (_, _) => Yerles(Dar);
        Yerles(Dar);
        _ayarlar = baglam.Ayarlar;
        _dockta = Dockta;
        _ayarlar.Degisti += AyarDegisti;
        _bekle.Tick += (_, _) =>
        {
            _bekle.Stop();
            if (!_kurulu || !Yakin(Pencere.Imlec())) return;
            _kurulu = false;
            ac(ekran, null, true);
        };
        ImlecNabzi.Kipirdadi += ImleceBak;
    }

    private const double YakinEn = 12, YakinBoy = 0.2;
    private readonly System.Windows.Threading.DispatcherTimer _bekle = new() { Interval = TimeSpan.FromMilliseconds(110) };
    /// <summary>Panel kapandıktan sonra imleç kenardan bir kez uzaklaşmadan yeniden açılmaz.</summary>
    private bool _kurulu = true;

    // Kenardan geçip giden imleç açmaz, kısa bir an durması gerekir. Tuş basılıyken pencere veya yazı sürükleniyordur.
    private void ImleceBak((int X, int Y) n)
    {
        if (!Yakin(n)) { _bekle.Stop(); _kurulu = true; }
        else if (_kurulu && !_bekle.IsEnabled) _bekle.Start();
    }

    private bool Yakin((int X, int Y) n)
    {
        if (Gizli || Masaustu.KosePenceresi.Acik || !_ayarlar.Simdiki.PanelYaklasinca || Native.Masaustu.TusBasili(1) || Native.Masaustu.TusBasili(2)) return false;
        var (o, c, y) = (Ekran.Olcek, Ekran.CalismaAlani, Yer);
        return (_sol ? n.X >= c.Sol && n.X < c.Sol + YakinEn * o : n.X < c.Sag && n.X >= c.Sag - YakinEn * o)
            && Math.Abs(n.Y - (y.Ust + y.Alt) / 2) <= Math.Max(Boy * o / 2, c.Yukseklik * (Dockta ? 0 : YakinBoy));
    }

    private readonly Action _ritim;
    private readonly Yay _vurus = new(Dar, 260, 14);

    /// <summary>Ada açılınca kulp da bir kez kabarıp iner.</summary>
    private void Vur()
    {
        if (IsMouseOver) return;
        _vurus.Durt(90);
        AnimasyonMotoru.Baslat(VurusKaresi, "panel");
    }

    private bool VurusKaresi(double sn)
    {
        _vurus.Ilerle(sn);
        if (!IsMouseOver) Yerles(Math.Clamp(_vurus.Deger, 3, En));
        return !_vurus.Durdu;
    }

    private readonly Core.Ayar.AyarDeposu _ayarlar;
    private bool _dockta;
    /// <summary>Dock da bu kenardaysa kulp köşeye çekilir.</summary>
    private bool Dockta => _ayarlar?.Simdiki.DockKenar == (_sol ? DockKenar.Sol : DockKenar.Sag);

    private void AyarDegisti()
    {
        if (_dockta == Dockta) return;
        _dockta = Dockta;
        Tasi();
    }

    protected override void OnClosed(EventArgs e)
    {
        _ayarlar.Degisti -= AyarDegisti;
        ImlecNabzi.Kipirdadi -= ImleceBak;
        _bekle.Stop();
        base.OnClosed(e);
    }

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, c) = (Ekran.Olcek, Ekran.CalismaAlani);
            var ust = c.Ust + (int)(c.Yukseklik * (Dockta ? (_sol ? 0.94 : 0.06) : _sol ? SolOrta : SagOrta) - Boy * o / 2);
            var en = (int)(En * o);
            return _sol ? new Dikdortgen(c.Sol, ust, c.Sol + en, ust + (int)(Boy * o)) : new Dikdortgen(c.Sag - en, ust, c.Sag, ust + (int)(Boy * o));
        }
    }

    private void Yerles(double en) => SekilAyarla(_sol ? 0 : En - en, 0, en, Boy, en / 2);
}

/// <summary>Kenardan açılan sekmeli panel. Başlığından tutup çekilince lastik gibi direnir, kenara itilince kapanır.</summary>
internal sealed class YanPanel : KatmanPenceresi
{
    protected override string Parca => "panel";

    private readonly double Genislik;
    private const double Esneme = 70, AltPay = 90, SolUst = 72, KoseCapi = 22, CekmeceKosesi = 24;
    /// <summary>Çekmecenin ekran dışında kalan kısmı: dış köşeler görünmez, içeri çekilince kenar açılmaz.</summary>
    private const double Tasma = Esneme + 40;
    private readonly bool _cekmece;
    private readonly double KenarPayi, Ust;
    /// <summary>Bir satıra sığan sekme.</summary>
    private const int EnCokSekme = 8;
    private readonly bool _sol;
    private readonly double _boy;
    private readonly Yay _kayma;
    private readonly ContentControl _icerik = new() { Focusable = false };
    private readonly Dictionary<string, FrameworkElement> _acik = [];
    private double? _cekme;
    private bool _kapandi, _kapaniyor;

    /// <summary>Dosya seçme penceresi gibi bir şey açıkken panel kapanmasın.</summary>
    public bool Tut { get; set; }

    public YanPanel(Ekran ekran, Baglam baglam, bool sol, IReadOnlyList<YanSekme> sekmeler, string? secili, Action<string> secildi) : base(ekran, baglam.Gorunum)
    {
        _sol = sol;
        _cekmece = !baglam.Ayarlar.Simdiki.EskiGorunum.Contains("panel");
        (KenarPayi, Ust) = _cekmece ? (0, sol ? SolUst : 0) : (12, sol ? SolUst : 40);
        Title = sol ? Dil.C("Tidebar sol panel") : Dil.C("Tidebar sağ panel");
        AutomationProperties.SetName(this, Title);
        Genislik = Math.Clamp(baglam.Ayarlar.Simdiki.PanelEni, Core.Ayar.Ayarlar.EnAzPanelEni, Core.Ayar.Ayarlar.EnCokPanelEni);
        _kayma = new(Genislik + KenarPayi, sertlik: 300, sonum: 27) { Hedef = 0 };
        _boy = _cekmece ? ekran.CalismaAlani.Yukseklik / ekran.Olcek - Ust : Math.Min(Math.Clamp(baglam.Ayarlar.Simdiki.PanelBoyu, Core.Ayar.Ayarlar.EnAzPanelBoyu, Core.Ayar.Ayarlar.EnCokPanelBoyu), ekran.CalismaAlani.Yukseklik / ekran.Olcek - Ust - AltPay);
        var ad = Arayuz.Yazi("", 15, kalin: true);
        var tutamac = new Border { Background = System.Windows.Media.Brushes.Transparent, Child = ad, Padding = new Thickness(4, 4, 0, 4), Cursor = Cursors.SizeWE };
        if (_cekmece) (ad.Boy, ad.Visibility) = (20, Visibility.Collapsed);
        Panel serit = _cekmece ? new StackPanel { Orientation = Orientation.Horizontal } : new System.Windows.Controls.Primitives.UniformGrid { Columns = sekmeler.Count > EnCokSekme ? EnCokSekme : 0, Rows = sekmeler.Count > EnCokSekme ? 0 : 1, Margin = new Thickness(0, 8, 0, 10) };
        foreach (var s in sekmeler)
        {
            var d = new RadioButton { Content = _cekmece ? s.Ad : s.Simge, Style = Arayuz.Kaynak<Style>(_cekmece ? "AdliSekme" : "SekmeDugmesi"), ToolTip = _cekmece ? null : s.Ad, GroupName = "yan" };
            if (_cekmece) d.Margin = new Thickness(0, 0, s == sekmeler[^1] ? 0 : 18, 0);
            AutomationProperties.SetName(d, s.Ad);
            d.Checked += (_, _) =>
            {
                if (!_acik.TryGetValue(s.Kimlik, out var i)) _acik[s.Kimlik] = i = s.Olustur();
                (_icerik.Content, ad.Text) = (i, s.Ad);
                if (_cekmece) { _baslik = s.Baslik; BaslikYaz(); d.Dispatcher.InvokeAsync(d.BringIntoView, System.Windows.Threading.DispatcherPriority.Loaded); }
                secildi(s.Kimlik);
                Dispatcher.InvokeAsync(() => Gorsel.Hareket.SiraylaGetir(i), System.Windows.Threading.DispatcherPriority.Loaded);
            };
            Tasima.Bekleyince(d, () => d.IsChecked = true);
            serit.Children.Add(d);
        }
        tutamac.MouseLeftButtonDown += (_, e) => { CekmeBaslat(PointToScreen(e.GetPosition(this)).X); e.Handled = true; };
        PreviewMouseMove += (_, e) => { if (_cekme is not null) Cek(e); };
        PreviewMouseLeftButtonUp += (_, _) => Birak();
        if (_cekmece) CekmeceKur(serit, tutamac, baglam);
        else
        {
            var ust = new StackPanel { Children = { tutamac, serit } };
            DockPanel.SetDock(ust, Dock.Top);
            Govde.Child = new DockPanel { Margin = new Thickness(16, 12, 10, 14), Children = { ust, _icerik } };
        }
        void BaslikYaz()
        {
            ad.Text = _baslik?.Invoke() ?? "";
            ad.Visibility = tutamac.Visibility = ad.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        _baslikYaz = BaslikYaz;
        Govde.ClipToBounds = true;
        if (sekmeler.Count > 0) ((RadioButton)serit.Children[Math.Max(0, sekmeler.ToList().FindIndex(s => s.Kimlik == secili))]).IsChecked = true;
        else (ad.Text, ad.Visibility) = (Dil.C("Ayarlardan bu panel için sekme aç"), Visibility.Visible);
        if (AnimasyonMotoru.HareketAzalt) _kayma.Atla(0);
        Yerles();
        Deactivated += (_, _) => { if (!Tut) Kapan(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && !e.Handled) { e.Handled = true; Kapan(); } };
    }

    private Func<string>? _baslik;
    private Action _baslikYaz = () => { };

    private void CekmeceKur(Panel serit, Border tutamac, Baglam baglam)
    {
        // Sekmeler sığmayınca tekerlekle yana kayar; o yönde devamı varsa kenar solar.
        var kayan = new ScrollViewer { Content = serit, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Margin = new Thickness(0, 0, 0, 12) };
        kayan.PreviewMouseWheel += (_, e) => { kayan.ScrollToHorizontalOffset(kayan.HorizontalOffset - e.Delta / 2.0); e.Handled = true; };
        kayan.ScrollChanged += (_, _) => Ada.AdaPenceresi.KenarlariSoldur(kayan);
        tutamac.Padding = new Thickness(0, 2, 0, 10);
        var ust = new StackPanel { Children = { kayan, tutamac } };
        DockPanel.SetDock(ust, Dock.Top);
        // Başlığı olmayan sekmede de iç kenarından tutulup çekilebilir.
        var kenar = new Border { Width = 12, Background = System.Windows.Media.Brushes.Transparent, Cursor = Cursors.SizeWE, HorizontalAlignment = _sol ? HorizontalAlignment.Right : HorizontalAlignment.Left };
        kenar.MouseLeftButtonDown += (_, e) => { CekmeBaslat(PointToScreen(e.GetPosition(this)).X); e.Handled = true; };
        var govde = new DockPanel { Margin = _sol ? new Thickness(20 + Tasma, 14, 16, 16) : new Thickness(20, 14, 16 + Tasma, 16), Children = { ust, _icerik } };
        Govde.Child = new Grid { Children = { govde, kenar } };
        var k = Govde.Resources;
        (k["KartZemini"], k["KartCizgisi"], k["DolguKart"]) = (System.Windows.Media.Brushes.Transparent, new Thickness(0, 0, 0, 1), new Thickness(0, 6, 0, 14));
        (k["KoseBuyuk"], k["NotPayi"]) = (new CornerRadius(0), new Thickness(0, 4, 0, 4));
        baglam.Notlar.Degisti += NotDegisti;
        Closed += (_, _) => baglam.Notlar.Degisti -= NotDegisti;
        void NotDegisti() => _baslikYaz();
    }

    protected override bool Odaklanir => true;
    private protected override (double, double, double) Derinlik => PanelDerinligi;

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, c) = (Ekran.Olcek, Ekran.CalismaAlani);
            var (ust, en) = (c.Ust + (int)(Ust * o), (int)((Genislik + KenarPayi + Esneme) * o));
            var alt = ust + (int)Math.Ceiling(_boy * o);
            return _sol ? new Dikdortgen(c.Sol, ust, c.Sol + en, alt) : new Dikdortgen(c.Sag - en, ust, c.Sag, alt);
        }
    }

    /// <param name="cekme">Kulptan çekilerek açıldıysa imlecin bastığı yer.</param>
    /// <param name="yaklasti">İmleç kenara geldiği için açıldıysa odak alınmaz ve imleç uzaklaşınca kapanır.</param>
    public void Goster(double? cekme, bool yaklasti = false)
    {
        Show();
        if (yaklasti) UzaklasincaKapat(); else Activate();
        if (cekme is { } x) { _kayma.Atla(Genislik); CekmeBaslat(x, Genislik); }
        Oynat();
    }

    /// <summary>İçine tıklanınca panel odağı alır; o andan sonra yalnızca dışarı tıklanınca kapanır.</summary>
    private void UzaklasincaKapat()
    {
        const int EnCokDisarida = 3;
        var disarida = 0;
        var tik = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        tik.Tick += (_, _) =>
        {
            if (IsActive || _kapaniyor || _kapandi) { tik.Stop(); return; }
            var (n, y) = (Pencere.Imlec(), Yer);
            var icinde = n.X >= y.Sol && n.X < y.Sag && n.Y >= y.Ust && n.Y < y.Alt;
            disarida = icinde || Tut || _cekme is not null || Mouse.Captured is not null ? 0 : disarida + 1;
            if (disarida < EnCokDisarida) return;
            tik.Stop();
            Kapan();
        };
        Closed += (_, _) => tik.Stop();
        tik.Start();
    }

    /// <summary>Kulpa basılınca panel hep açılır: kapanmaktaysa geri döner, zaten açıksa odağı alır.</summary>
    public void AcikKal(bool yaklasti)
    {
        var donuyor = _kapaniyor;
        if (donuyor) { _kapaniyor = false; (_kayma.Sertlik, _kayma.Sonum, _kayma.Hedef) = (300, 27, 0); Oynat(); }
        if (!yaklasti) Activate(); else if (donuyor) UzaklasincaKapat();
    }

    public void Kapan()
    {
        if (_kapandi || _kapaniyor) return;
        if (AnimasyonMotoru.HareketAzalt) { Bitir(); return; }
        _kapaniyor = true;
        (_kayma.Sertlik, _kayma.Sonum, _kayma.Hedef) = (420, 42, Genislik + KenarPayi);
        Oynat();
    }

    private void Bitir()
    {
        if (_kapandi) return;
        _kapandi = true;
        Close();
    }

    private double _cekmeBasi;
    private void CekmeBaslat(double x, double kayma = 0) { (_cekme, _cekmeBasi) = (x, kayma); Mouse.Capture(this, CaptureMode.SubTree); }

    private void Cek(MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) { Birak(); return; }
        var fark = (PointToScreen(e.GetPosition(this)).X - _cekme!.Value) / Ekran.Olcek * (_sol ? -1 : 1) + _cekmeBasi;
        // İçeri doğru çekince lastik gibi giderek daha az gelir.
        _kayma.Atla(fark >= 0 ? Math.Min(fark, Genislik + KenarPayi) : -Esneme * (1 - 1 / (-fark * 0.55 / Esneme + 1)));
        Yerles();
    }

    private void Birak()
    {
        if (_cekme is null) return;
        _cekme = null;
        Mouse.Capture(null);
        // Kulptan çekilen panel, el erken bırakılsa da açılır.
        if (_cekmeBasi == 0 && _kayma.Deger > Genislik * 0.35) Kapan();
        else { _kayma.Hedef = 0; Oynat(); }
    }

    private void Oynat() { if (!_kayma.Durdu) AnimasyonMotoru.Baslat(Kare, _sol ? "sol-panel" : "sag-panel"); }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        if (_cekme is not null) return true;
        _kayma.Ilerle(saniye);
        Yerles();
        if (_kapaniyor && _kayma.Deger >= Genislik + KenarPayi - 4) { Bitir(); return false; }
        return !_kayma.Durdu;
    }

    private void Yerles()
    {
        var k = _kayma.Deger;
        if (_cekmece) SekilAyarla(_sol ? -Tasma - k : Esneme + k, 0, Genislik + Tasma, _boy, CekmeceKosesi);
        else SekilAyarla(_sol ? KenarPayi - k : Esneme + k, 0, Genislik, _boy, KoseCapi);
    }
}

internal sealed class YanPanelModulu(Baglam baglam, bool sol) : Tidebar.Core.Modul.IModul
{
    private EkranPencereleri<YanKulp>? _kulplar;
    private YanPanel? _panel;
    private YanSekmeler? _sekmeler;
    private string? _son;

    public void Baslat()
    {
        _sekmeler = new YanSekmeler(baglam, () => _panel);
        _kulplar = new EkranPencereleri<YanKulp>(baglam, e => new YanKulp(e, baglam, sol, KulptanAc));
        _kulplar.Baslat();
        if (sol) baglam.SolPanel = Ac; else baglam.SagPanel = Ac;
        baglam.SekmeleriYenile(); // Notlar adadan panele geçer.
    }

    public void Durdur()
    {
        if (sol) baglam.SolPanel = null; else baglam.SagPanel = null;
        if (!baglam.Kapaniyor) baglam.SekmeleriYenile();
        _panel?.Close();
        _kulplar?.Dispose();
    }

    /// <summary>Paneli verilen sekmede açar.</summary>
    private void Ac(string? sekme)
    {
        if (sekme is not null) _son = sekme;
        if (_panel is not null) { _panel.Closed += (_, _) => Olustur(Ekran.Hepsi().First(e => e.Ana), null, false); _panel.Kapan(); }
        else Olustur(Ekran.Hepsi().First(e => e.Ana), null, false);
    }

    private void KulptanAc(Ekran ekran, double? cekme, bool yaklasti)
    {
        if (_panel is null) Olustur(ekran, cekme, yaklasti);
        else _panel.AcikKal(yaklasti);
    }

    private void Olustur(Ekran ekran, double? cekme, bool yaklasti)
    {
        var (solda, sagda) = Yerlesim.Paneller(baglam.Ayarlar.Simdiki);
        var hepsi = _sekmeler!.Hepsi;
        _panel = new YanPanel(ekran, baglam, sol, [.. (sol ? solda : sagda).Where(baglam.Bayrak).Select(k => hepsi.First(s => s.Kimlik == k))], _son, s => _son = s);
        _panel.Closed += (_, _) => _panel = null;
        _panel.Goster(cekme, yaklasti);
    }
}
