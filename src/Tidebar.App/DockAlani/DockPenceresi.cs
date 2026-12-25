using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;
using Tidebar.Render;
using Tidebar.App.Gorsel;

namespace Tidebar.App.DockAlani;

/// <summary>Alttaki dock. İmleç yaklaşınca ikonlar dalga gibi büyür, üstüne pencere gelince aşağı çekilir.</summary>
internal sealed class DockPenceresi : KatmanPenceresi
{
    protected override string Parca => "dock";
    protected override bool OdaktaSoluk => true;

    private const double KenarSeridi = 3, InceSerit = 6, InceBoy = 5, InceEn = 190, AyracEni = 12;
    internal const double AltBosluk = 8, IkonPayi = 17;
    /// <summary>"En büyük ikon" ayarı bu boydaki dock'a göre yazılır; dock küçülünce büyüme de küçülür.</summary>
    private const double OlcuBoyu = 46;
    private double TamBoy => _bicim.Boy;
    private double GovdeBoyu => TamBoy + IkonPayi;
    internal static double Boyu(Ayarlar a) => Math.Clamp(a.DockBoyu, 28, 56);
    /// <summary>Dock'un üstünde açılan panellerin ekran kenarından uzaklığı.</summary>
    public static double Pay(Ayarlar a) => Boyu(a) + IkonPayi + AltBosluk + 14;
    /// <summary>Üstüne bırakılınca klasör olan orta kısmın yarı eni.</summary>
    private const double KlasorPayi = 14;
    private const string BaslatKimligi = "*baslat", HizliKimligi = "*hizli", BolumOneki = "*bolum:";

    private readonly Baglam _baglam;
    private readonly DockListesi _liste;
    private readonly Canvas _tuval = new();
    private readonly List<DockDugmesi> _dugmeler = [];
    private readonly Rectangle _serit = new() { Fill = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
    private readonly Border _etiket;
    private readonly TextBlock _etiketYazisi = new() { Boy = 13 };
    private readonly Yay _kayma = new(0, sertlik: 300, sonum: 32);
    private readonly DispatcherTimer _gizlenme = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly Func<double, bool> _kare;
    private readonly DockEkleri _ekler;
    private readonly DispatcherTimer _onizlemeGecikme = new() { Interval = TimeSpan.FromMilliseconds(480) };
    private readonly DispatcherTimer _onizlemeBak = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly Dictionary<string, DockDugmesi> _klasorler = [];
    private OnizlemePenceresi? _onizleme;
    private readonly SuDolumu _su = new() { Visibility = Visibility.Collapsed };
    private readonly Yay _sallanti = new(0, sertlik: 60, sonum: 15);
    private double _faz;
    private readonly record struct Bicim(string Paket, Color? Renk, DockKenar Kenar, DockZemini Zemin, DockGosterge Gosterge, double Boy, bool Esit, double? Kutu);
    private (int EnBuyuk, int Yaricap, int Sertlik, int Sonum) _egri;
    private Bicim _bicim;
    /// <summary>İkonun imleç uzaktayken boyu. Dock ekrana sığmazsa küçülür.</summary>
    private double _normal;
    private DockDugmesi? _tutulan, _hedef;
    private Point _tutmaYeri;
    private bool _surukleniyor;
    private long _sonTekerlek;
    private double? _imlec;
    private readonly Border _vurgu = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed, BorderThickness = new Thickness(1), Kose = 11 };
    private readonly Yay _vurguYer = new(0, sertlik: 300, sonum: 30), _vurguEn = new(0, sertlik: 300, sonum: 30);
    private (double Yer, double En)? _vurguEski;
    private DockDugmesi? _onde;
    private DockDugmesi? _ustundeki;
    private bool _menuAcik;

    public DockPenceresi(Ekran ekran, Baglam baglam, DockListesi liste) : base(ekran, baglam.Gorunum)
    {
        _baglam = baglam;
        _liste = liste;
        _kare = Kare;
        Title = Dil.C("Tidebar dock");
        AutomationProperties.SetName(Govde, "Dock");

        _etiket = new Border
        {
            Child = _etiketYazisi,
            Padding = new Thickness(10, 5, 10, 6),
            Kose = 8,
            BorderThickness = new Thickness(1),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
        };
        EtiketRengi(_etiket);
        // Gövde camın üstünde duran arka plan; ikonlar gövdeden taştığı için ayrı tuvalde.
        ((Grid)Content).Children.Add(_tuval);
        _tuval.Children.Add(_su);
        _tuval.Children.Add(_serit);
        _tuval.Children.Add(_vurgu);
        _tuval.Children.Add(_etiket);
        Panel.SetZIndex(_etiket, 1);

        PreviewMouseMove += (_, e) => Surukle(e);
        PreviewMouseLeftButtonUp += (_, e) => { if (_surukleniyor) { e.Handled = true; Birak(); } _tutulan = null; };
        LostMouseCapture += (_, _) => { if (_surukleniyor && Mouse.Captured is null) SuruklemeBitti(); };
        MouseRightButtonUp += (_, e) => { e.Handled = true; DockMenusuAc(e.GetPosition(_tuval)); };
        MouseMove += (_, e) => ImlecOynadi(e.GetPosition(_tuval));
        MouseLeave += (_, _) => ImlecCikti();
        _serit.MouseEnter += (_, _) => { _gizlenme.Stop(); GizliligeGec(false); };
        _gizlenme.Tick += (_, _) => { _gizlenme.Stop(); GizlilikHesapla(); };
        _liste.Degisti += ListeDegisti;
        _baglam.Izleyici.Tiklandi += GizlilikHesapla;
        _liste.Aciliyor += Zipla;
        _liste.YukDegisti += Susle;
        _baglam.BayrakDegisti += Susle;
        _baglam.Ayarlar.Degisti += AyarDegisti;
        _onizlemeGecikme.Tick += (_, _) => OnizlemeAc();
        _onizlemeBak.Tick += (_, _) => OnizlemeyeBak();
        AllowDrop = true;
        _adKapan.Tick += (_, _) => AdiKapat();
        IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) SiraylaGetir(); };
        _ritim = () =>
        {
            if (!_baglam.Bayrak("ritim") || AnimasyonMotoru.HareketAzalt || _kayma.Hedef > 0) return;
            _kayma.Durt(-105);
            AnimasyonMotoru.Baslat(_kare, "dock");
        };
        _baglam.AdaAcildi += _ritim;
        _birakmaKapan.Tick += (_, _) => BirakmaKapat();
        PreviewDragEnter += (_, _) => { _gizlenme.Stop(); GizliligeGec(false); };
        PreviewDragOver += (_, e) =>
        {
            var dosya = e.Data.GetDataPresent(DataFormats.FileDrop);
            CopeYaklasti(e.GetPosition(_tuval), dosya);
            var metin = !dosya && Tasima.Metin(e.Data);
            if (!dosya && !metin) return;
            BirakmaAc(metin);
            _birakmaKapan.Stop();
            _birakmaKapan.Start();
        };
        PreviewDrop += (_, _) => Dispatcher.InvokeAsync(BirakmaKapat);
        DragLeave += (_, _) => { _gizlenme.Start(); CopeYaklasti(default, false); };
        Palet.Tek.Degisti += AyarDegisti;
        _egri = Egri();
        _bicim = BicimAl();
        _ekler = new DockEkleri(baglam, () => { if (_ekler is not null) ListeDegisti(); }) { DosyalariAc = DosyalariAc, HizliAc = HizliAc, ArkaAc = ArkaAc };
        ListeDegisti();
        _kayma.Atla(_kayma.Hedef);
        Yerles();
    }

    protected override double EnAzDoluluk => _baglam.Bayrak("dock-koyu") ? EnAzDockDolulugu : 0;
    internal const double EnAzDockDolulugu = 0.9;

    private AyrilanYer? _ayrilan;
    private static readonly uint CubukOlustu = Pencere.IletiAdi("TaskbarCreated");

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        _ayrilan = new AyrilanYer(p, Ekran);
        HwndSource.FromHwnd(p)?.AddHook((nint h, int ileti, nint w, nint l, ref bool bitti) =>
        {
            if (ileti == AyrilanYer.Ileti) _ayrilan?.Haber(w);
            else if (ileti == CubukOlustu) _ayrilan?.YenidenKaydet();
            return 0;
        });
        YeriAyir();
    }

    /// <summary>"Pencereler önünde bitsin" seçiliyse dock'un şeridini Windows'a bildirir, değilse geri verir.</summary>
    private void YeriAyir() => _ayrilan?.Ayir(_bicim.Kenar switch { DockKenar.Sol => EkranKenari.Sol, DockKenar.Sag => EkranKenari.Sag, _ => EkranKenari.Alt },
        _baglam.Ayarlar.Simdiki.DockGizlenme == DockGizlenme.YerAyir ? (int)Math.Ceiling((GovdeBoyu + AltBosluk + 4) * Ekran.Olcek) : 0);

    /// <summary>Görev çubuğu görünüyorsa dock onun üstünde, gizliyse ekranın dibinde durur.</summary>
    private int Taban => Ekran.CalismaAlani.Alt;

    /// <summary>Gizlenince kenarda ince bir çizgi kalsın mı.</summary>
    private bool Ince => _baglam.Bayrak("dock-ince") && !Govdesiz;
    private double Serit => Ince ? InceSerit : KenarSeridi;

    private bool Dikey => _bicim.Kenar != DockKenar.Alt;
    /// <summary>Büyüyen ikonlara ve etikete ayrılan yer; yanda etiket ikonun yanına yazılır.</summary>
    private double UstPay => Dikey ? 270 : 98;
    private double PencereBoyu => UstPay + GovdeBoyu + AltBosluk;
    /// <summary>Dock'un dizildiği eksenin uzunluğu.</summary>
    private double Eksen => (Dikey ? Ekran.CalismaAlani.Yukseklik : Ekran.Alan.Genislik) / Ekran.Olcek;
    private double Ana(Point p) => Dikey ? p.Y : p.X;
    private double Aralik => _bicim.Zemin == DockZemini.Baloncuk ? 14 : Dikey && !Adacik ? 1 : 6;
    private bool Adacik => _bicim.Zemin == DockZemini.Adacik;
    /// <summary>Gövdenin ilk ve son ikondan taşması.</summary>
    private double YanPay => Adacik ? KoseGrubu.YanPay : 10;
    private bool Govdesiz => _bicim.Zemin is DockZemini.Baloncuk or DockZemini.Yok;
    private double AnaBoy(DockDugmesi d, double boyut) => d.Ayrac ? AyracEni : Dikey ? boyut + DockDugmesi.AltPay : boyut * d.Oran;
    private double[] NormalYerler() => DockYerlesimi.SolKenarlar([.. _dugmeler.Select(d => AnaBoy(d, _normal))], Aralik, Eksen / 2);

    protected override Dikdortgen Yer
    {
        get
        {
            var boy = (int)Math.Ceiling(PencereBoyu * Ekran.Olcek);
            var c = Ekran.CalismaAlani;
            return _bicim.Kenar switch
            {
                DockKenar.Sol => new Dikdortgen(c.Sol, c.Ust, c.Sol + boy, c.Alt),
                DockKenar.Sag => new Dikdortgen(c.Sag - boy, c.Ust, c.Sag, c.Alt),
                _ => new Dikdortgen(Ekran.Alan.Sol, Taban - boy, Ekran.Alan.Sag, Taban),
            };
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _liste.Degisti -= ListeDegisti;
        _baglam.Izleyici.Tiklandi -= GizlilikHesapla;
        _liste.Aciliyor -= Zipla;
        _liste.YukDegisti -= Susle;
        _baglam.BayrakDegisti -= Susle;
        _baglam.Ayarlar.Degisti -= AyarDegisti;
        Palet.Tek.Degisti -= AyarDegisti;
        _ekler.Dispose();
        OnizlemeKapat();
        _gizlenme.Stop();
        _birakmaKapan.Stop();
        _adKapan.Stop();
        _ayrilan?.Dispose();
        _baglam.AdaAcildi -= _ritim;
        base.OnClosed(e);
    }

    internal static int EnBuyuk(Ayarlar a) => (int)(Math.Clamp(a.DockEnBuyuk, 46, 100) * Boyu(a) / OlcuBoyu);

    private (int, int, int, int) Egri()
    {
        var a = _baglam.Ayarlar.Simdiki;
        return (EnBuyuk(a), Math.Clamp(a.DockYaricap, 60, 400), Math.Clamp(a.DockSertlik, 80, 900), Math.Clamp(a.DockSonum, 8, 80));
    }

    private Bicim BicimAl()
    {
        var a = _baglam.Ayarlar.Simdiki;
        return new(a.IkonPaketi, _baglam.Bayrak("dock-tekrenk") ? Palet.Tek.Vurgu : null, a.DockKenar, a.DockZemini, a.DockGosterge, Boyu(a), _baglam.Bayrak("dock-esit"),
            _baglam.Bayrak("dock-kutu") && a.DockZemini is not (DockZemini.Baloncuk or DockZemini.Adacik) ? 12 * Palet.Tek.Tema.Kose : null);
    }

    private void AyarDegisti()
    {
        var (egri, bicim) = (Egri(), BicimAl());
        if (bicim.Kenar == _bicim.Kenar && bicim.Boy == _bicim.Boy) YeriAyir();
        GizlilikHesapla();
        if (egri == _egri && bicim == _bicim) { VurguBoya(); return; }
        _egri = egri;
        if (bicim != _bicim)
        {
            var yerDegisti = bicim.Kenar != _bicim.Kenar || bicim.Boy != _bicim.Boy;
            _bicim = bicim;
            // İkonlar ve işaretler baştan çizilir.
            foreach (var d in _dugmeler) _tuval.Children.Remove(d);
            _dugmeler.Clear();
            _onde = null;
            OnizlemeKapat();
            if (yerDegisti) { Tasi(); YeriAyir(); }
        }
        ListeDegisti();
        if (_kayma.Hedef > 0) _kayma.Atla(_kayma.Hedef);
    }

    private void Zipla(string yol)
    {
        if (!AnimasyonMotoru.HareketAzalt) _dugmeler.Find(d => d.Kimlik.Equals(yol, StringComparison.OrdinalIgnoreCase))?.Zipla();
    }

    /// <summary>Kapsülde öndeki uygulama temanın vurgu renginin üstünde durur.</summary>
    private void VurguBoya()
    {
        var v = Palet.Tek.Vurgu;
        if (Adacik) (_vurgu.Background, _vurgu.BorderBrush) = (new SolidColorBrush(Color.FromArgb(51, v.R, v.G, v.B)), null);
        else
        {
            _vurgu.SetResourceReference(Border.BackgroundProperty, "Ortu2E");
            _vurgu.SetResourceReference(Border.BorderBrushProperty, "Ortu26");
        }
    }

    private void Susle()
    {
        if (BicimAl() != _bicim) { AyarDegisti(); return; }
        CamYenile();
        _su.Visibility = _baglam.Bayrak("dock-su") && !Govdesiz ? Visibility.Visible : Visibility.Collapsed;
        var golge = _baglam.Bayrak("dock-golge") && !Dikey;
        var gunes = _baglam.Bayrak("gorsel-golge") ? Zamanli.Golge(DateTime.Now.TimeOfDay.TotalHours) : (0, 1);
        foreach (var d in _dugmeler) if (d.Oge is { } o)
        {
            d.Sus(golge, _liste.Tozlu(o), _liste.Yuk(o.Yol), gunes);
            var s = _liste.Sesi(o);
            d.SesYaz(s is not null, s?.Sessiz == true, () => { if (d.Oge is { } simdiki) _liste.Sustur(simdiki); });
        }
    }

    private void ListeDegisti()
    {
        // Sürüklerken sıra değişmesin; bırakınca liste zaten yenilenir.
        if (_surukleniyor) return;
        // İkon paketinin yolu ayardan gelir; klasör adından başka bir şey kabul edilmez.
        var paket = _bicim.Paket;
        IkonDeposu.TekRenk = _bicim.Renk;
        IkonDeposu.Esit = _bicim.Esit;
        IkonDeposu.Kutuda = _bicim.Kutu is not null;
        IkonDeposu.Paket = paket.Length > 0 && paket == System.IO.Path.GetFileName(paket) ? System.IO.Path.Combine(Yollar.Varsayilan.IkonPaketleri, paket) : null;
        var onde = AcikPencereler.Ondeki();
        var eski = _dugmeler.ToDictionary(d => d.Kimlik, StringComparer.OrdinalIgnoreCase);
        _dugmeler.Clear();
        _dugmeler.Add(Bul(BaslatKimligi, () => Simge(BaslatKimligi, Dil.C("Başlat"), null, BaslatAc)));
        Bosluk("baslat");
        Ekler(_ekler.Bas);
        var klasorler = _baglam.Ayarlar.Simdiki.DockKlasorleri;
        var ogeler = _baglam.Bayrak("dock-ekran") && _baglam.Ayarlar.Simdiki.TumEkranlar ? DockListesi.EkraninOgeleri(_liste.Ogeler, Ekran.Tutamac) : _liste.Ogeler;
        var sabitSayisi = ogeler.Count(o => o.Sabit);
        if (sabitSayisi == 0) Klasorler();
        var sayac = 0;
        DockDugmesi? yeniOnde = null;
        foreach (var o in ogeler)
        {
            // Sabitlenenler bitti, buradan sonrası yalnızca açık olduğu için duruyor.
            if (sayac == sabitSayisi && (sabitSayisi > 0 || klasorler.Count > 0)) Bolum("acik");
            var ayrac = DockDuzeni.Ayrac(o.Yol);
            var d = Bul(o.Yol, () => ayrac ? AyracDugmesi(o) : UygulamaDugmesi(o));
            var ondeMi = !ayrac && o.Pencereler.Any(p => p.Tutamac == onde);
            if (!ayrac) d.Guncelle(o, ondeMi, _bicim.Gosterge);
            if (ondeMi) yeniOnde = d;
            _dugmeler.Add(d);
            if (++sayac == sabitSayisi) Klasorler();
        }
        var son = _ekler.Son.ToList();
        // Yandaki dock dar olduğu için geniş parçalar yalnızca alttaki dock'ta durur.
        if (Dikey) son.RemoveAll(DockEkleri.Genis);
        var hizli = Dikey || !_baglam.Bayrak("dock-w-durum");
        if (hizli || son.Count > 0) { Bosluk("durum"); Bolum("son"); }
        Ekler(son);
        if (hizli) _dugmeler.Add(Bul(HizliKimligi, () => Simge(HizliKimligi, Dil.C("Hızlı ayarlar"), "\uE9E9", HizliAc)));
        OndekiniSec(yeniOnde);
        foreach (var kalan in eski.Values) _tuval.Children.Remove(kalan);

        foreach (var d in _dugmeler) (d.Boyut.Sertlik, d.Boyut.Sonum) = (_egri.Sertlik, _egri.Sonum);
        Sigdir();
        VurguBoya();
        Susle();
        GizlilikHesapla();
        BoyutlariHedefle();

        void Bosluk(string ad)
        {
            if (Adacik && !_dugmeler[^1].Bosluk) _dugmeler.Add(Bul(BolumOneki + ad, () => DockDugmesi.BoslukYap(BolumOneki + ad)));
        }

        void Bolum(string ad)
        {
            if (_baglam.Bayrak("dock-bolum") && !_dugmeler[^1].Ayrac) _dugmeler.Add(Bul(BolumOneki + ad, () => DockDugmesi.AyracYap(BolumOneki + ad)));
        }

        void Ekler(IEnumerable<string> kimlikler)
        {
            foreach (var k in kimlikler)
            {
                var d = Bul(k, () => _ekler.Olustur(k, TamBoy, (m, dugme) => MenuGoster(m, dugme)));
                _ekler.Guncelle(d);
                _dugmeler.Add(d);
            }
        }

        void Klasorler()
        {
            // İçindekiler değişince ikonu da değişsin diye kimliğine sayı eklenir.
            foreach (var k in klasorler) _dugmeler.Add(Bul(KlasorKimligi(k), () => KlasorDugmesi(k)));
        }

        DockDugmesi Bul(string kimlik, Func<DockDugmesi> olustur)
        {
            if (eski.Remove(kimlik, out var bulunan)) return bulunan;
            var yeni = olustur();
            yeni.Baloncuk(_bicim.Zemin == DockZemini.Baloncuk);
            if (Adacik) yeni.Kapsulde();
            yeni.AyracYonu(Dikey);
            yeni.MouseEnter += (_, _) => { if (yeni.Ayrac || _surukleniyor) return; _ustundeki = yeni; EtiketiYaz(); OnizlemePlanla(); };
            yeni.PreviewMouseLeftButtonDown += (_, e) =>
            {
                if (Dizilir(yeni)) (_tutulan, _tutmaYeri) = (yeni, e.GetPosition(_tuval));
                if (_su.IsVisible && !AnimasyonMotoru.HareketAzalt) DockEkleri.Halka(_tuval, new Point(Canvas.GetLeft(yeni) + yeni.Width / 2, Canvas.GetTop(yeni) + yeni.Height - 6));
            };
            _tuval.Children.Add(yeni);
            return yeni;
        }
    }

    /// <summary>Öndeki uygulamanın düğmesini açar, vurguyu eski yerinden ona kaydırır.</summary>
    private void OndekiniSec(DockDugmesi? yeni)
    {
        if (yeni is not null) AdiGoster(yeni);
        var gorunur = yeni is not null && _baglam.Bayrak("dock-vurgu") && _bicim.Zemin != DockZemini.Baloncuk;
        if (yeni != _onde)
        {
            // Yer farkı yayla sıfıra iner; vurgu bu sırada büyüyen ikonları da izler.
            var kaysin = gorunur && _vurgu.Visibility == Visibility.Visible && !AnimasyonMotoru.HareketAzalt;
            _vurguEski = kaysin ? (Dikey ? Canvas.GetTop(_vurgu) : Canvas.GetLeft(_vurgu), Dikey ? _vurgu.Height : _vurgu.Width) : null;
            _onde = yeni;
        }
        _vurgu.Visibility = gorunur ? Visibility.Visible : Visibility.Collapsed;
    }

    private void VurguYerles(double sol, double ust, DockDugmesi d)
    {
        if (_vurgu.Visibility != Visibility.Visible) return;
        // Kapsülde vurgu ikonun çevresinde tam daire olur.
        var tasma = Adacik ? 4 : 3;
        var (x, y, en, boy) = Adacik ? (sol - tasma, ust - tasma, d.Width + tasma * 2, d.Height - DockDugmesi.AltPay + tasma * 2) : (sol - tasma, ust - 1, d.Width + tasma * 2, d.Height - DockDugmesi.AltPay + 3);
        _vurgu.CornerRadius = new CornerRadius((Adacik ? Math.Min(en, boy) / 2 : 11) * Palet.Tek.Tema.Kose);
        if (_vurguEski is var (eskiYer, eskiEn))
        {
            _vurguEski = null;
            _vurguYer.Atla(eskiYer - (Dikey ? y : x));
            _vurguEn.Atla(eskiEn - (Dikey ? boy : en));
            _vurguYer.Hedef = _vurguEn.Hedef = 0;
        }
        if (Dikey) { y += _vurguYer.Deger; boy += _vurguEn.Deger; }
        else { x += _vurguYer.Deger; en += _vurguEn.Deger; }
        (_vurgu.Width, _vurgu.Height) = (Math.Max(8, en), Math.Max(8, boy));
        Canvas.SetLeft(_vurgu, x);
        Canvas.SetTop(_vurgu, y);
    }

    private static string KlasorKimligi(DockKlasoru k) => $"*klasor:{k.Ad}:{string.Join('|', k.Uygulamalar.Select(u => u.Yol))}";

    /// <summary>Dock ekrana sığmıyorsa ikonları sığacak kadar küçültür.</summary>
    private void Sigdir()
    {
        // Dock ortada durduğu için köşedeki grubun yeri iki yandan da düşülür.
        var (yer, sabit) = (Eksen - 2 * YanPay - 16 - 2 * KoseGrubu.Eni(_baglam), _dugmeler.Count(d => d.Ayrac) * AyracEni + Aralik * (_dugmeler.Count - 1));
        var ikonlar = _dugmeler.Sum(d => AnaBoy(d, TamBoy)) + Aralik * (_dugmeler.Count - 1) - sabit;
        _normal = ikonlar <= 0 ? TamBoy : Math.Clamp(Math.Floor(TamBoy * (yer - sabit) / ikonlar), 22, TamBoy);
    }

    private void HizliAc()
    {
        if (_baglam.HizliAyarlar is { } ac) ac(Ekran);
        else Kabuk.WindowsTusu('A');
    }

    private void BaslatAc()
    {
        if (_baglam.BaslatMenusu is { } ac) ac(Ekran);
        else Kabuk.WindowsTusu();
    }

    private DockDugmesi Simge(string kimlik, string ad, string? simge, Action tikla)
    {
        var d = DockDugmesi.Simgeli(kimlik, ad, simge, TamBoy);
        d.Click += (_, _) => tikla();
        if (_bicim.Kutu is { } kose) d.Kutula(kose);
        return d;
    }

    private DockDugmesi AyracDugmesi(DockOgesi oge)
    {
        var d = DockDugmesi.AyracYap(oge.Yol);
        d.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            var m = new ContextMenu();
            DockEkleri.Ekle(m, Dil.C("Ayracı kaldır"), () => _liste.SabitDegistir(oge));
            MenuGoster(m, d);
        };
        return d;
    }

    private DockDugmesi UygulamaDugmesi(DockOgesi oge)
    {
        var d = DockDugmesi.Uygulama(oge, TamBoy, _bicim.Kutu);
        d.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Middle) { e.Handled = true; _liste.Ac(d.Oge!); } };
        d.MouseWheel += (_, e) => { e.Handled = true; Tekerlek(d, e.Delta > 0 ? 1 : -1); };
        d.Click += (_, _) =>
        {
            // Shift ile tıklayınca uygulamanın bütün pencereleri birlikte gelir.
            if (Keyboard.Modifiers == ModifierKeys.Shift && d.Oge!.Pencereler.Count > 1) HepsiniGetir(d.Oge);
            else _liste.Tiklandi(d.Oge!);
        };
        d.MouseRightButtonUp += (_, e) => { e.Handled = true; MenuAc(d); };
        d.AllowDrop = true;
        d.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy & e.AllowedEffects : DragDropEffects.None; e.Handled = true; };
        d.Drop += (_, e) =>
        {
            e.Handled = true;
            _gizlenme.Start();
            if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f) _liste.DosyayiAc(d.Oge!, f);
        };
        return d;
    }

    private static void HepsiniGetir(DockOgesi oge)
    {
        // Listenin başı en öndeki penceredir; sondan başlanınca sıraları korunur.
        foreach (var p in oge.Pencereler.Reverse()) AcikPencereler.OneGetir(p.Tutamac);
    }

    private void HepsiniDiz(DockOgesi oge)
    {
        var l = oge.Pencereler.Take(9).ToList();
        foreach (var (p, o) in l.Zip(Izgara.Dose(l.Count))) PencereDuzeni.Yerlestir(p.Tutamac, Izgara.Cevir(o, Ekran.PencereAlani));
        HepsiniGetir(oge with { Pencereler = l });
    }

    private DockDugmesi KlasorDugmesi(DockKlasoru k)
    {
        var d = DockDugmesi.Klasor(k, KlasorKimligi(k), k.Uygulamalar.Select(u => IkonDeposu.Al(u.Yol)), TamBoy);
        d.Click += (_, _) => Ac(d, k.Ad, [.. k.Uygulamalar.Select(u => new AcilimOgesi(u.Ad, IkonDeposu.Al(u.Yol), () => _liste.Ac(new DockOgesi(u.Ad, u.Yol, u.Arguman, true, []))))]);
        d.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            var m = new ContextMenu();
            DockEkleri.Ekle(m, Dil.C("Klasörü dağıt"), () => _liste.KlasorDagit(k));
            MenuGoster(m, d);
        };
        return d;
    }

    private void DosyalariAc(DockDugmesi d, IReadOnlyList<string> dosyalar, string klasor)
    {
        var enFazla = _baglam.Ayarlar.Simdiki.DockAcilim == DockAcilim.Yelpaze ? DockAcilimi.YelpazeSiniri : 15;
        Ac(d, d.Ad, DockEkleri.DosyaOgeleri([.. dosyalar.Take(enFazla)], klasor));
    }

    private void ArkaAc(DockDugmesi d)
    {
        OnizlemeKapat();
        (_menuAcik, _etiket.Visibility) = (true, Visibility.Collapsed);
        ArkaPlanListesi.Ac(_baglam, d, _bicim.Kenar, () => { _menuAcik = false; if (!IsMouseOver) ImlecCikti(); });
    }

    /// <summary>Klasörü seçilen biçimde açar: liste, ızgara veya yelpaze.</summary>
    private void Ac(DockDugmesi d, string baslik, IReadOnlyList<AcilimOgesi> ogeler)
    {
        var bicim = _baglam.Ayarlar.Simdiki.DockAcilim;
        if (bicim == DockAcilim.Liste)
        {
            MenuGoster(DockAcilimi.Menu(ogeler), d);
            return;
        }
        OnizlemeKapat();
        _menuAcik = true;
        _etiket.Visibility = Visibility.Collapsed;
        DockAcilimi.Ac(d, baslik, ogeler, bicim, _bicim.Kenar, () => { _menuAcik = false; if (!IsMouseOver) ImlecCikti(); });
    }

    private void Tekerlek(DockDugmesi d, int yon)
    {
        if (d.Oge is not { } oge) return;
        if (d.SesUstunde)
        {
            if (_liste.SesiAyarla(oge, yon * 0.05) is not { } duzey) return;
            _etiketYazisi.Text = Dil.B($"{d.Ad}, ses %{duzey * 100:0}");
            _etiket.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Yerles();
            return;
        }
        // Dokunmatik yüzey bir hareketle onlarca tekerlek olayı yollar.
        if (oge.Pencereler.Count == 0 || Environment.TickCount64 - _sonTekerlek < 160) return;
        _sonTekerlek = Environment.TickCount64;
        OnizlemeKapat();
        DockListesi.PencereGez(oge, -yon);
    }

    /// <summary>Dosya çöp kutusuna yaklaşınca kapağı açılır.</summary>
    private void CopeYaklasti(Point p, bool dosya)
    {
        if (_dugmeler.Find(d => d.Kimlik == DockEkleri.Cop) is { } c) c.KapakAc(dosya && Math.Abs(Ana(p) - (Dikey ? Canvas.GetTop(c) + c.Height / 2 : Canvas.GetLeft(c) + c.Width / 2)) < 95);
    }

    private readonly DispatcherTimer _birakmaKapan = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private StackPanel? _birakma;
    private readonly Action _ritim;

    /// <summary>Dosya dock'un üstüne sürüklenince çıkan yerler: raf, telefon ve çöp kutusu.</summary>
    private void BirakmaAc(bool metin)
    {
        if (_birakma is not null || Dikey || !_baglam.Bayrak("dock-birakma")) return;
        _birakma = new StackPanel { Orientation = Orientation.Horizontal };
        if (metin)
        {
            MetinYeri("\uE73E", Dil.C("Göreve ekle"), m => _baglam.Notlar.IsEkle(m.ReplaceLineEndings(" ")));
            MetinYeri("\uE70B", Dil.C("Nota ekle"), _baglam.Notlar.NotaEkle);
            MetinYeri("\uE9D5", Dil.C("Kanban'a ekle"), m => { var oldu = false; _baglam.Yan.Degistir(v => oldu = Kanban.Ekle(v.Kanban, m, 0) is not null); return oldu; });
            MetinYeri("\uE787", Dil.C("Bugüne koy"), m => Yan.AjandaPenceresi.BosaKoy(_baglam, m, DateOnly.FromDateTime(DateTime.Now)), false);
        }
        else
        {
            if (_baglam.RafaKoy is { } raf) Yer("\uE8B7", Dil.C("Rafa koy"), l => { raf(l); _baglam.AdadaGoster(new AdaIletisi(l.Length == 1 ? Dil.C("Dosya rafa kondu") : Dil.B($"{l.Length} dosya rafa kondu"), "\uE8B7")); });
            if (_baglam.TelefonaYolla is { } telefon) Yer("\uE8EA", Dil.C("Telefona yolla"), telefon);
            Yer("\uE74D", Dil.C("Çöp kutusuna at"), l => _ekler.CopeAt(this, l));
        }
        _birakma.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(_birakma, (Eksen - _birakma.DesiredSize.Width) / 2);
        Canvas.SetTop(_birakma, UstPay - 78);
        Panel.SetZIndex(_birakma, 3);
        _tuval.Children.Add(_birakma);
        if (!AnimasyonMotoru.HareketAzalt)
        {
            var kay = new TranslateTransform();
            _birakma.RenderTransform = kay;
            var yumusak = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            kay.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(22, 0, TimeSpan.FromMilliseconds(190)) { EasingFunction = yumusak });
            _birakma.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
        }

        void MetinYeri(string simge, string ad, Func<string, bool> yap, bool bildir = true)
        {
            var b = Kutu(simge, ad);
            Tasima.Hedef(b, m =>
            {
                var oldu = yap(m);
                if (bildir) _baglam.AdadaGoster(new AdaIletisi(oldu ? Dil.C("Eklendi") : Dil.C("Eklenemedi, liste dolu olabilir"), simge));
                Dispatcher.InvokeAsync(BirakmaKapat);
                // Takvime konan görev listede de kalır.
                return oldu && bildir;
            });
        }

        void Yer(string simge, string ad, Action<string[]> yap)
        {
            var b = Kutu(simge, ad);
            b.DragOver += (_, e) => { e.Handled = true; e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy & e.AllowedEffects : DragDropEffects.None; };
            b.Drop += (_, e) =>
            {
                // Kaynak uygulama dosyayı taşımasın; işi burası yapar.
                (e.Handled, e.Effects) = (true, DragDropEffects.None);
                if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } l) Dispatcher.InvokeAsync(() => { BirakmaKapat(); yap(l); });
            };
        }

        Border Kutu(string simge, string ad)
        {
            var s = new TextBlock { Text = simge, FontSize = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            s.SetResourceReference(StyleProperty, "Simge");
            var b = new Border
            {
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { s, new TextBlock { Text = ad, Boy = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center } } },
                Padding = new Thickness(18, 0, 18, 0), Height = 58, Margin = new Thickness(5, 0, 5, 0), Kose = 16, BorderThickness = new Thickness(1.5), AllowDrop = true,
            };
            b.SetResourceReference(Border.BackgroundProperty, "Zemin");
            b.SetResourceReference(Border.BorderBrushProperty, "Ortu38");
            AutomationProperties.SetName(b, ad);
            b.DragEnter += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "Vurgu");
            b.DragLeave += (_, _) => b.SetResourceReference(Border.BorderBrushProperty, "Ortu38");
            _birakma!.Children.Add(b);
            return b;
        }
    }

    private void BirakmaKapat()
    {
        _birakmaKapan.Stop();
        if (_birakma is null) return;
        _tuval.Children.Remove(_birakma);
        _birakma = null;
        if (!IsMouseOver) ImlecCikti();
    }

    /// <summary>Sürüklenebilen düğmeler. Bölüm çizgilerini dock kendisi koyar.</summary>
    private static bool Dizilir(DockDugmesi d) => d.Ayrac ? !d.Kimlik.StartsWith(BolumOneki, StringComparison.Ordinal) : d.Oge?.Sabit == true;

    private void Surukle(MouseEventArgs e)
    {
        if (_tutulan is not { } t || e.LeftButton != MouseButtonState.Pressed) return;
        var p = e.GetPosition(_tuval);
        if (!_surukleniyor)
        {
            if ((p - _tutmaYeri).Length < 8 || !t.CaptureMouse()) return;
            OnizlemeKapat();
            _surukleniyor = true;
            (_imlec, _ustundeki, _etiket.Visibility) = (null, null, Visibility.Collapsed);
            Panel.SetZIndex(t, 2);
        }
        e.Handled = true;
        _tutmaYeri = p;
        var adaylar = _dugmeler.Where(d => Dizilir(d) || d.Klasoru is not null).ToList();
        var yerler = NormalYerler();
        var ortalar = adaylar.ConvertAll(d => yerler[_dugmeler.IndexOf(d)] + AnaBoy(d, _normal) / 2);
        var i = adaylar.IndexOf(t);
        if (i < 0) { SuruklemeBitti(); return; }
        var (yer, h) = DockDuzeni.Surukle(ortalar, i, Ana(p), KlasorPayi);
        _hedef = h >= 0 && !t.Ayrac && !adaylar[h].Ayrac ? adaylar[h] : null;
        yer = Math.Min(yer, adaylar.FindLastIndex(Dizilir));
        if (h < 0 && yer != i)
        {
            var hedefSira = _dugmeler.IndexOf(adaylar[yer]);
            var once = _dugmeler.Zip(yerler).ToDictionary(x => x.First, x => x.Second);
            _dugmeler.Remove(t);
            _dugmeler.Insert(hedefSira, t);
            foreach (var (d, yeni) in _dugmeler.Zip(NormalYerler()))
                if (d != t && !AnimasyonMotoru.HareketAzalt) { d.Kay.Atla(d.Kay.Deger + once[d] - yeni); d.Kay.Hedef = 0; }
        }
        BoyutlariHedefle();
    }

    private void Birak()
    {
        var (t, h) = (_tutulan!, _hedef);
        var sira = _dugmeler.Where(Dizilir).Select(d => d.Kimlik).ToList();
        SuruklemeBitti();
        _baglam.Ayarlar.Degistir(a =>
        {
            DockDuzeni.Sirala(a, sira);
            if (h?.Klasoru is { } k) DockDuzeni.KlasoreKoy(a, t.Kimlik, k.Ad);
            else if (h is not null) DockDuzeni.KlasorYap(a, t.Kimlik, h.Kimlik);
        });
    }

    private void SuruklemeBitti()
    {
        _surukleniyor = false;
        if (_tutulan is { } t) { Panel.SetZIndex(t, 0); t.ReleaseMouseCapture(); }
        (_tutulan, _hedef) = (null, null);
        BoyutlariHedefle();
        if (!IsMouseOver) ImlecCikti();
    }

    private void DockMenusuAc(Point p)
    {
        // En yakın düğmenin üstünde açılır; pencerenin kendisi çok geniştir.
        var d = _dugmeler.MinBy(x => Math.Abs((Dikey ? Canvas.GetTop(x) + x.Height / 2 : Canvas.GetLeft(x) + x.Width / 2) - Ana(p)));
        if (d is not null) MenuGoster(DockMenusu.Olustur(_baglam), d);
    }

    private void OnizlemePlanla()
    {
        _onizlemeGecikme.Stop();
        if (_onizleme is not null && _ustundeki?.Oge?.Pencereler.Count is not > 0) OnizlemeKapat();
        if (!_menuAcik && _baglam.Bayrak("dock-onizleme") && _ustundeki?.Oge?.Pencereler.Count > 0) _onizlemeGecikme.Start();
    }

    private void OnizlemeAc()
    {
        _onizlemeGecikme.Stop();
        if (_menuAcik || _ustundeki is not { Oge: { Pencereler.Count: > 0 } o } d || !IsMouseOver) return;
        OnizlemeKapat();
        var ic = Yer;
        var ol = Ekran.Olcek;
        var yer = _bicim.Kenar switch
        {
            DockKenar.Sol => (ic.Sol + (int)((AltBosluk + GovdeBoyu + 26) * ol), ic.Ust + (int)((Canvas.GetTop(d) + d.Height / 2) * ol)),
            DockKenar.Sag => (ic.Sag - (int)((AltBosluk + GovdeBoyu + 26) * ol), ic.Ust + (int)((Canvas.GetTop(d) + d.Height / 2) * ol)),
            _ => (ic.Sol + (int)((Canvas.GetLeft(d) + d.Width / 2) * ol), ic.Ust + (int)((UstPay - 22) * ol)),
        };
        _onizleme = new OnizlemePenceresi(Ekran, o.Pencereler, yer, _bicim.Kenar, () => { OnizlemeKapat(); ImlecCikti(); });
        _etiket.Visibility = Visibility.Collapsed;
        _onizleme.Show();
        _onizlemeBak.Start();
    }

    /// <summary>İmleç dock ile önizleme arasındaki boşluktan geçerken kapanmasın diye yer denetlenir.</summary>
    private void OnizlemeyeBak()
    {
        if (_onizleme is null) { _onizlemeBak.Stop(); return; }
        var (a, n) = (_onizleme.Alan, Pencere.Imlec());
        var c = Ekran.CalismaAlani;
        if (IsMouseOver || n.X >= (_bicim.Kenar == DockKenar.Sol ? c.Sol : a.Sol) && n.X <= (_bicim.Kenar == DockKenar.Sag ? c.Sag : a.Sag) && n.Y >= a.Ust && n.Y <= (Dikey ? a.Alt : Taban)) return;
        OnizlemeKapat();
        ImlecCikti();
    }

    private void OnizlemeKapat()
    {
        _onizlemeBak.Stop();
        _onizlemeGecikme.Stop();
        _onizleme?.Close();
        _onizleme = null;
    }

    private void MenuGoster(ContextMenu menu, DockDugmesi d)
    {
        OnizlemeKapat();
        (menu.PlacementTarget, menu.Placement) = (d, _bicim.Kenar switch { DockKenar.Sol => System.Windows.Controls.Primitives.PlacementMode.Right, DockKenar.Sag => System.Windows.Controls.Primitives.PlacementMode.Left, _ => System.Windows.Controls.Primitives.PlacementMode.Top });
        menu.Closed += (_, _) => { _menuAcik = false; if (!IsMouseOver) ImlecCikti(); };
        _menuAcik = true;
        _etiket.Visibility = Visibility.Collapsed;
        DockAcilimi.MenuAc(menu);
    }

    private void MenuAc(DockDugmesi d)
    {
        var oge = d.Oge!;
        var menu = new ContextMenu();
        foreach (var p in oge.Pencereler) Ekle(p.Baslik.Length > 60 ? p.Baslik[..57] + "..." : p.Baslik, () => AcikPencereler.OneGetir(p.Tutamac));
        if (oge.Pencereler.Count > 1)
        {
            menu.Items.Add(new Separator());
            Ekle(Dil.C("Hepsini öne getir"), () => HepsiniGetir(oge));
            Ekle(Dil.C("Hepsini yan yana diz"), () => HepsiniDiz(oge));
            Ekle(Dil.C("Hepsini küçült"), () => { foreach (var p in oge.Pencereler) AcikPencereler.Kucult(p.Tutamac); });
        }
        if (oge.Pencereler.Count > 0) menu.Items.Add(new Separator());
        Ekle(oge.Pencereler.Count > 0 ? Dil.C("Yeni pencere") : Dil.C("Aç"), () => _liste.Ac(oge));
        Ekle(oge.Sabit ? Dil.C("Dock'tan kaldır") : Dil.C("Dock'a sabitle"), () =>
        {
            if (oge.Sabit && !AnimasyonMotoru.HareketAzalt) DockEkleri.Duman(_tuval, new Point(Canvas.GetLeft(d) + d.Width / 2, Canvas.GetTop(d) + d.Height / 2));
            _liste.SabitDegistir(oge);
        });
        if (oge.Sabit) Ekle(Dil.C("Sağına ayraç koy"), () => _baglam.Ayarlar.Degistir(a => DockDuzeni.AyracEkle(a, oge.Yol)));
        var klasor = new MenuItem { Header = Dil.C("Klasöre taşı") };
        foreach (var k in _baglam.Ayarlar.Simdiki.DockKlasorleri) DockEkleri.Ekle(klasor, k.Ad, () => _liste.KlasoreTasi(oge, k.Ad));
        DockEkleri.Ekle(klasor, Dil.C("Yeni klasör"), () => _liste.KlasoreTasi(oge, null));
        menu.Items.Add(klasor);
        if (oge.Pencereler.Count > 0) _baglam.PencereMenusu?.Invoke(menu, oge.Pencereler);
        if (_baglam.Bayrak("odak-rapor") && _baglam.Bayrak("odak-bekci")) Istatistik.OdakTakibi.Menu(_baglam, menu, oge.Yol);
        if (_baglam.Bayrak("dock-son") && SonDosyalar.Al(6, oge.Yol) is { Count: > 0 } son)
        {
            menu.Items.Add(new Separator());
            foreach (var f in son) DockEkleri.Ekle(menu, System.IO.Path.GetFileName(f), () => DockEkleri.Ac(f), f);
        }
        if (oge.Pencereler.Count > 0)
            Ekle(oge.Pencereler.Count == 1 ? Dil.C("Kapat") : Dil.C("Bütün pencereleri kapat"), () => { foreach (var p in oge.Pencereler) AcikPencereler.Kapat(p.Tutamac); });
        menu.Items.Add(new Separator());
        Ekle(Dil.C("Tidebar ayarları"), _baglam.AyarlariAc);
        MenuGoster(menu, d);

        void Ekle(string ad, Action yap)
        {
            var m = new MenuItem { Header = new TextBlock { Text = ad } };
            m.Click += (_, _) => yap();
            menu.Items.Add(m);
        }
    }

    private void ImlecOynadi(Point p)
    {
        _gizlenme.Stop();
        if (_surukleniyor) return;
        if (_kayma.Hedef > 0)
        {
            if (_bicim.Kenar switch { DockKenar.Sol => p.X <= Serit, DockKenar.Sag => p.X >= PencereBoyu - Serit, _ => p.Y >= PencereBoyu - Serit }) GizliligeGec(false);
            return;
        }
        if (_imlec == Ana(p)) return;
        _imlec = Ana(p);
        BoyutlariHedefle();
    }

    private void ImlecCikti()
    {
        if (_menuAcik || _surukleniyor || _onizleme is not null) return;
        _onizlemeGecikme.Stop();
        _imlec = null;
        _ustundeki = null;
        _etiket.Visibility = Visibility.Collapsed;
        BoyutlariHedefle();
        _gizlenme.Start();
    }

    private readonly DispatcherTimer _adKapan = new() { Interval = TimeSpan.FromMilliseconds(1600) };
    private DockDugmesi? _adli;
    private string? _sonAdli;

    /// <summary>Öne geçen uygulamanın adını kısa süre ikonunun üstünde gösterir.</summary>
    private void AdiGoster(DockDugmesi d)
    {
        if (_sonAdli == d.Kimlik) return;
        var ilk = _sonAdli is null;
        _sonAdli = d.Kimlik;
        if (ilk || !_baglam.Bayrak("dock-etiket") || _ustundeki is not null || _menuAcik || _surukleniyor || _onizleme is not null || _kayma.Hedef > 0) return;
        _adli = d;
        EtiketiYaz();
        if (!AnimasyonMotoru.HareketAzalt) _etiket.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        _adKapan.Stop();
        _adKapan.Start();
    }

    private void AdiKapat()
    {
        _adKapan.Stop();
        if (_adli is null) return;
        _adli = null;
        if (_ustundeki is null) _etiket.Visibility = Visibility.Collapsed;
    }

    private void SiraylaGetir()
    {
        if (AnimasyonMotoru.HareketAzalt || _kayma.Hedef > 0 || !_baglam.Bayrak("dock-sirali")) return;
        DockDugmesi.SiraylaGetir(_dugmeler, GovdeBoyu);
        Oynat();
    }

    private void EtiketiYaz()
    {
        if ((_ustundeki ?? _adli) is not { } d || _menuAcik || _onizleme is not null) return;
        _etiketYazisi.Text = d.Ad;
        _etiket.Visibility = Visibility.Visible;
        _etiket.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Yerles();
    }

    private void BoyutlariHedefle()
    {
        // Hedefler ikonların normal yerine göre hesaplanır; büyüyen ikon imleci kovalayıp titremez.
        var normal = NormalYerler();
        for (var i = 0; i < _dugmeler.Count; i++)
        {
            var y = _dugmeler[i].Boyut;
            y.Hedef = _dugmeler[i].Ayrac ? AyracEni : _dugmeler[i] == _hedef ? _normal * 1.3
                : _imlec is { } x ? DockYerlesimi.Boyut(x - normal[i] - AnaBoy(_dugmeler[i], _normal) / 2, _normal, Math.Max(_normal, _egri.EnBuyuk), _egri.Yaricap) : _normal;
            if (AnimasyonMotoru.HareketAzalt) y.Atla(_dugmeler[i] == _hedef ? y.Hedef : _normal);
        }
        Oynat();
    }

    private void GizlilikHesapla()
    {
        if (IsMouseOver || _menuAcik || _surukleniyor || _onizleme is not null) return;
        GizliligeGec(_baglam.Ayarlar.Simdiki.DockGizlenme switch
        {
            DockGizlenme.HerZaman => true,
            DockGizlenme.Kapali or DockGizlenme.YerAyir => false,
            _ => AcikPencereler.OndekiOrtuyorMu(GovdeAlani()),
        });
    }

    private Dikdortgen GovdeAlani()
    {
        var o = Ekran.Olcek;
        var yari = ((_dugmeler.Sum(d => AnaBoy(d, _normal)) + Aralik * _dugmeler.Count) / 2 + YanPay) * o;
        if (Dikey)
        {
            var (c, kalin) = (Ekran.CalismaAlani, (int)((GovdeBoyu + AltBosluk) * o));
            var y = (c.Ust + c.Alt) / 2;
            return _bicim.Kenar == DockKenar.Sol ? new Dikdortgen(c.Sol, (int)(y - yari), c.Sol + kalin, (int)(y + yari)) : new Dikdortgen(c.Sag - kalin, (int)(y - yari), c.Sag, (int)(y + yari));
        }
        var orta = (Ekran.Alan.Sol + Ekran.Alan.Sag) / 2;
        return new Dikdortgen((int)(orta - yari), Taban - (int)((GovdeBoyu + AltBosluk) * o), (int)(orta + yari), Taban);
    }

    private void GizliligeGec(bool gizli)
    {
        var hedef = gizli ? GovdeBoyu + AltBosluk + 4 : 0;
        if (_kayma.Hedef == hedef) return;
        _kayma.Hedef = hedef;
        if (gizli) AdiKapat(); else SiraylaGetir();
        if (AnimasyonMotoru.HareketAzalt) _kayma.Atla(hedef);
        Oynat();
    }

    private void Oynat()
    {
        if (AnimasyonMotoru.HareketAzalt) Yerles();
        else AnimasyonMotoru.Baslat(_kare, "dock");
    }

    private bool Kare(double saniye)
    {
        _kayma.Ilerle(saniye);
        var suruyor = !_kayma.Durdu;
        foreach (var d in _dugmeler)
        {
            d.Boyut.Ilerle(saniye);
            d.Kay.Ilerle(saniye);
            suruyor |= d.GelIlerle(saniye) || !d.Boyut.Durdu || !d.Kay.Durdu;
        }
        _vurguYer.Ilerle(saniye);
        _vurguEn.Ilerle(saniye);
        // Su yalnızca imleç dock'tayken dalgalanır; boşta kare çizilmez.
        var suda = _su.IsVisible && IsMouseOver && !_surukleniyor;
        _sallanti.Hedef = suda ? 1 : 0;
        _sallanti.Ilerle(saniye);
        _faz += saniye;
        suruyor |= suda || !_sallanti.Durdu;
        _su.Yaz(Dikey ? 0.12 : 0.36, suruyor && suda);
        Yerles();
        // Vurgunun kayması yerleştirme sırasında başlar, bu yüzden sonra bakılır.
        return suruyor || !_vurguYer.Durdu || !_vurguEn.Durdu;
    }

    private void Yerles()
    {
        if (_dugmeler.Count == 0) return;
        var boyutlar = _dugmeler.Select(d => AnaBoy(d, d.Boyut.Deger)).ToArray();
        var sollar = DockYerlesimi.SolKenarlar(boyutlar, Aralik, Eksen / 2);
        var k = _kayma.Deger;
        // Gizlenirken gövde ince bir çizgiye dönüşür, ikonlar solarak aşağı iner.
        var ince = Ince ? Math.Clamp(k / (GovdeBoyu + AltBosluk + 4), 0, 1) : 0;
        // İkonların kenara bakan yüzü.
        var taban = AltBosluk + (Dikey ? (GovdeBoyu - _normal) / 2 : Adacik ? KoseGrubu.AdacikTabani : 3);
        for (var i = 0; i < _dugmeler.Count; i++)
        {
            var d = _dugmeler[i];
            var b = d.Boyut.Deger;
            var g = d.Gel.Deger;
            d.Opacity = (1 - Math.Min(1, ince * 1.5)) * (1 - Math.Clamp(g / GovdeBoyu, 0, 1));
            if (d.Ayrac) (d.Width, d.Height) = Dikey ? (_normal, AyracEni) : (AyracEni, _normal + DockDugmesi.AltPay);
            else if (Dikey) (d.Width, d.Height) = (b, b + DockDugmesi.AltPay);
            else d.Boyla(b);
            var ana = d == _tutulan && _surukleniyor ? Ana(_tutmaYeri) - boyutlar[i] / 2 : sollar[i] + d.Kay.Deger;
            var yuz = _sallanti.Deger < 0.01 || d.Ayrac ? 0 : (Math.Sin(_faz * 2.4 + i * 0.8) + 1) * 2.2 * _sallanti.Deger;
            var (sol2, ust) = _bicim.Kenar switch
            {
                DockKenar.Sol => (taban - k - g + yuz, ana),
                DockKenar.Sag => (PencereBoyu - taban - d.Width + k + g - yuz, ana),
                _ => (ana, PencereBoyu - taban - d.Height + k + g - yuz),
            };
            Canvas.SetLeft(d, sol2);
            Canvas.SetTop(d, ust);
            if (d == _onde) VurguYerles(sol2, ust, d);
            if (d != (_ustundeki ?? _adli)) continue;
            var e = _etiket.DesiredSize;
            Canvas.SetLeft(_etiket, _bicim.Kenar switch { DockKenar.Sol => sol2 + d.Width + 14, DockKenar.Sag => sol2 - e.Width - 14, _ => sol2 + d.Width / 2 - e.Width / 2 });
            Canvas.SetTop(_etiket, Dikey ? ust + (d.Height - e.Height) / 2 : ust - e.Height - 6);
        }

        var sol = sollar[0] - YanPay;
        var en = sollar[^1] + boyutlar[^1] + YanPay - sol;
        var govde = _bicim.Kenar switch
        {
            DockKenar.Sol => new Rect(AltBosluk - k, sol, GovdeBoyu, en),
            DockKenar.Sag => new Rect(UstPay + k, sol, GovdeBoyu, en),
            _ => new Rect(sol, UstPay + k, en, GovdeBoyu),
        };
        var kose = Kose(_bicim.Zemin, GovdeBoyu);
        var (olcek, incePay) = (1.0, 0.0);
        if (ince > 0)
        {
            double A(double x, double y) => x + (y - x) * ince;
            var (boy, uzun) = (A(GovdeBoyu, InceBoy), A(en, Math.Min(en, InceEn)));
            var (kenarda, bas) = (A(AltBosluk, 2), sol + (en - uzun) / 2);
            govde = _bicim.Kenar switch
            {
                DockKenar.Sol => new Rect(kenarda, bas, boy, uzun),
                DockKenar.Sag => new Rect(PencereBoyu - kenarda - boy, bas, boy, uzun),
                _ => new Rect(bas, PencereBoyu - kenarda - boy, uzun, boy),
            };
            kose = Math.Min(kose, boy / 2);
            (olcek, incePay) = (uzun / en, bas);
            _vurgu.Opacity = 1 - Math.Min(1, ince * 1.5);
        }
        else _vurgu.Opacity = 1;
        List<Rect> kapsuller = [govde];
        if (Govdesiz) SekilAyarla(govde.X, govde.Y, 0, 0, 0);
        else if (!Adacik)
        {
            SekilAyarla(govde.X, govde.Y, govde.Width, govde.Height, kose);
            EkSekiller([], 0);
        }
        else
        {
            // Dock ince çizgiye dönüşürken her kapsül çizginin kendi payına küçülür.
            kapsuller = DockYerlesimi.Kapsuller(sollar, boyutlar, [.. _dugmeler.Select(d => d.Bosluk)], YanPay).ConvertAll(p =>
            {
                var (b, u) = (ince > 0 ? incePay + (p.Bas - sol) * olcek : p.Bas, (p.Son - p.Bas) * olcek);
                return Dikey ? new Rect(govde.X, b, govde.Width, u) : new Rect(b, govde.Y, u, govde.Height);
            });
            // Asıl gövde en geniş kapsüldür; ışık ölçümü onun arkasına bakar.
            var asil = kapsuller.MaxBy(r => r.Width * r.Height);
            SekilAyarla(asil.X, asil.Y, asil.Width, asil.Height, kose);
            EkSekiller([.. kapsuller.Where(r => r != asil)], kose);
        }
        if (Govdesiz) EkSekiller([], 0);
        if (_su.Visibility == Visibility.Visible)
        {
            (_su.Width, _su.Height) = (govde.Width, govde.Height);
            Canvas.SetLeft(_su, govde.X);
            Canvas.SetTop(_su, govde.Y);
            var r = kose * Palet.Tek.Tema.Kose;
            var kirp = new GeometryGroup();
            foreach (var p in kapsuller) kirp.Children.Add(new RectangleGeometry(new Rect(p.X - govde.X, p.Y - govde.Y, p.Width, p.Height), r, r));
            _su.Clip = kirp;
        }

        // Gövde çizilmeyince ikonların arası da imleci tutsun diye şerit bütün dock'u kaplar.
        var kalin = Govdesiz && _kayma.Hedef == 0 ? GovdeBoyu + AltBosluk : _kayma.Hedef > 0 ? Serit : KenarSeridi;
        (_serit.Width, _serit.Height) = Dikey ? (kalin, en) : (en, kalin);
        Canvas.SetLeft(_serit, _bicim.Kenar switch { DockKenar.Sol => 0, DockKenar.Sag => PencereBoyu - kalin, _ => sol });
        Canvas.SetTop(_serit, Dikey ? sol : PencereBoyu - kalin);
    }

    /// <summary>Etiket temanın zemininde durur; açık temada yazısı da okunur.</summary>
    internal static void EtiketRengi(Border etiket)
    {
        etiket.SetResourceReference(Border.BackgroundProperty, "Zemin");
        etiket.SetResourceReference(Border.BorderBrushProperty, "Ortu33");
    }

    private const double KoseCapi = 20;
    internal static double Kose(DockZemini z, double boy) => z is DockZemini.TekHap or DockZemini.Adacik ? boy / 2 : KoseCapi;
}
