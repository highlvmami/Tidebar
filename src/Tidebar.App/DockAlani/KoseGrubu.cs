using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.DockAlani;

/// <summary>Ekranın sol alt köşesindeki küçük grup: müzik, indirilenler, çöp kutusu. Dock'la aynı kurallarla gizlenir.</summary>
internal sealed class KoseGrubu : KatmanPenceresi
{
    protected override string Parca => "dock";
    protected override bool OdaktaSoluk => true;

    /// <summary>Kapsülde ikonlar gövdenin tam ortasında durur, nokta altlarındaki paya sığar.</summary>
    internal const double YanPay = 8.5, AdacikTabani = -0.5;
    private const double Aralik = 6, UstPay = 98, EnGenis = 760, KenarSeridi = 3;
    private readonly record struct Bicim(DockKenar Kenar, DockZemini Zemin, double Boy, int EnBuyuk, int Yaricap, string Paket);

    private readonly Baglam _baglam;
    private readonly DockListesi _liste;
    private readonly DockEkleri _ekler;
    private readonly Canvas _tuval = new();
    private readonly List<DockDugmesi> _dugmeler = [];
    private readonly Rectangle _serit = new() { Fill = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
    private readonly TextBlock _etiketYazisi = new() { Boy = 13 };
    private readonly Border _etiket;
    private readonly Yay _kayma = new(0, sertlik: 300, sonum: 32);
    private readonly DispatcherTimer _gizlenme = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly Func<double, bool> _kare;
    private Bicim _bicim;
    private DockDugmesi? _ustundeki;
    private double? _imlec;
    private bool _menuAcik;

    private double GovdeBoyu => _bicim.Boy + DockPenceresi.IkonPayi;
    private double PencereBoyu => UstPay + GovdeBoyu + DockPenceresi.AltBosluk;
    private bool Govdesiz => _bicim.Zemin is DockZemini.Baloncuk or DockZemini.Yok;
    private bool Adacik => _bicim.Zemin == DockZemini.Adacik;
    /// <summary>Boştayken tek düğme durur, üstüne gelince araçlar açılır.</summary>
    private bool Toplanir => Adacik && _dugmeler.Count > 1;
    private readonly Yay _acilma = new(0, sertlik: 340, sonum: 34);
    private DockDugmesi? _acan;
    private double Sakli => GovdeBoyu + DockPenceresi.AltBosluk + 4;

    /// <summary>Alttaki dock'un üstüne taşmaması gereken en. Grup boşsa sıfırdır.</summary>
    public static double Eni(Baglam b)
    {
        var a = b.Ayarlar.Simdiki;
        if (a.DockKenar != DockKenar.Alt) return 0;
        var boy = DockPenceresi.Boyu(a);
        var enler = Yerlesim.Dock(a).Kose.Where(b.Bayrak).Select(k => boy * DockEkleri.Orani(k)).ToList();
        return enler.Count == 0 ? 0 : enler.Sum() + Aralik * (enler.Count - 1) + 2 * YanPay + 2 * DockPenceresi.AltBosluk;
    }

    public KoseGrubu(Ekran ekran, Baglam baglam, DockListesi liste) : base(ekran, baglam.Gorunum)
    {
        (_baglam, _liste, _kare) = (baglam, liste, Kare);
        Title = Dil.C("Tidebar araç grubu");
        AutomationProperties.SetName(Govde, Dil.C("Araçlar"));
        _etiket = new Border { Child = _etiketYazisi, Padding = new Thickness(10, 5, 10, 6), Kose = 8, BorderThickness = new Thickness(1), Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        DockPenceresi.EtiketRengi(_etiket);
        ((Grid)Content).Children.Add(_tuval);
        _tuval.Children.Add(_serit);
        _tuval.Children.Add(_etiket);
        Panel.SetZIndex(_etiket, 1);

        MouseMove += (_, e) => ImlecOynadi(e.GetPosition(_tuval));
        MouseLeave += (_, _) => ImlecCikti();
        _serit.MouseEnter += (_, _) => { _gizlenme.Stop(); GizliligeGec(false); };
        _gizlenme.Tick += (_, _) => { _gizlenme.Stop(); if (!IsMouseOver) Ac(false); GizlilikHesapla(); };
        IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) SiraylaGetir(); };
        AllowDrop = true;
        PreviewDragEnter += (_, _) => { _gizlenme.Stop(); GizliligeGec(false); Ac(true); };
        PreviewDragOver += (_, e) => Cop?.KapakAc(e.Data.GetDataPresent(DataFormats.FileDrop) && Math.Abs(e.GetPosition(_tuval).X - Orta(Cop)) < 60);
        DragLeave += (_, _) => { Cop?.KapakAc(false); _gizlenme.Start(); };
        PreviewDrop += (_, _) => _gizlenme.Start();

        _bicim = BicimAl();
        _ekler = new DockEkleri(baglam, () => { if (_ekler is not null) Yenile(); }, kose: true) { DosyalariAc = DosyalariAc, HizliAc = HizliAc, ArkaAc = ArkaAc, Indiriliyor = n => _acan?.Indiriyor(n) };
        _liste.Degisti += GizlilikHesapla;
        _baglam.Izleyici.Tiklandi += GizlilikHesapla;
        _baglam.Ayarlar.Degisti += AyarDegisti;
        Yenile();
        _kayma.Atla(_kayma.Hedef);
        Yerles();
    }

    protected override double EnAzDoluluk => _baglam.Bayrak("dock-koyu") ? DockPenceresi.EnAzDockDolulugu : 0;

    private void SiraylaGetir()
    {
        if (AnimasyonMotoru.HareketAzalt || _kayma.Hedef > 0 || !_baglam.Bayrak("dock-sirali")) return;
        DockDugmesi.SiraylaGetir(_dugmeler, GovdeBoyu);
        Oynat();
    }

    private DockDugmesi? Cop => _dugmeler.Find(d => d.Kimlik == DockEkleri.Cop);
    private static double Orta(DockDugmesi d) => Canvas.GetLeft(d) + d.Width / 2;

    protected override Dikdortgen Yer
    {
        get
        {
            var c = Ekran.CalismaAlani;
            return new(c.Sol, c.Alt - (int)Math.Ceiling(PencereBoyu * Ekran.Olcek), Math.Min(c.Sag, c.Sol + (int)(EnGenis * Ekran.Olcek)), c.Alt);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _liste.Degisti -= GizlilikHesapla;
        _baglam.Izleyici.Tiklandi -= GizlilikHesapla;
        _baglam.Ayarlar.Degisti -= AyarDegisti;
        _ekler.Dispose();
        _gizlenme.Stop();
        base.OnClosed(e);
    }

    private Bicim BicimAl()
    {
        var a = _baglam.Ayarlar.Simdiki;
        return new(a.DockKenar, a.DockZemini, DockPenceresi.Boyu(a), DockPenceresi.EnBuyuk(a), Math.Clamp(a.DockYaricap, 60, 400), a.IkonPaketi);
    }

    private void AyarDegisti()
    {
        var yeni = BicimAl();
        if (yeni == _bicim) { GizlilikHesapla(); return; }
        var boyDegisti = yeni.Boy != _bicim.Boy;
        _bicim = yeni;
        foreach (var d in _dugmeler) _tuval.Children.Remove(d);
        if (_acan is not null) { _tuval.Children.Remove(_acan); _acan = null; }
        _dugmeler.Clear();
        if (boyDegisti) Tasi();
        Yenile();
    }

    private void Yenile()
    {
        var eski = _dugmeler.ToDictionary(d => d.Kimlik);
        _dugmeler.Clear();
        foreach (var k in _ekler.Kose)
        {
            if (!eski.Remove(k, out var d))
            {
                d = _ekler.Olustur(k, _bicim.Boy, MenuGoster);
                d.Baloncuk(_bicim.Zemin == DockZemini.Baloncuk);
                var yeni = d;
                d.MouseEnter += (_, _) => { _ustundeki = yeni; EtiketiYaz(); };
                _tuval.Children.Add(d);
            }
            _ekler.Guncelle(d);
            _dugmeler.Add(d);
        }
        foreach (var d in eski.Values) { _tuval.Children.Remove(d); if (_ustundeki == d) (_ustundeki, _etiket.Visibility) = (null, Visibility.Collapsed); }
        if (Toplanir && _acan is null)
        {
            _acan = DockDugmesi.Simgeli("*ac", Dil.C("Araçlar"), "\uE712", _bicim.Boy);
            _acan.Click += (_, _) => Ac(true);
            _tuval.Children.Add(_acan);
        }
        if (!Toplanir) _acilma.Atla(1);
        else if (!IsMouseOver && !_menuAcik) Ac(false);
        CamYenile();
        GizlilikHesapla();
        BoyutlariHedefle();
    }

    private void HizliAc()
    {
        if (_baglam.HizliAyarlar is { } ac) ac(Ekran);
        else Kabuk.WindowsTusu('A');
    }

    private void DosyalariAc(DockDugmesi d, IReadOnlyList<string> dosyalar, string klasor)
    {
        // Yelpaze sola doğru açılır, köşede yer kalmaz; burada ızgara kullanılır.
        var bicim = _baglam.Ayarlar.Simdiki.DockAcilim == DockAcilim.Liste ? DockAcilim.Liste : DockAcilim.Izgara;
        var ogeler = DockEkleri.DosyaOgeleri(dosyalar, klasor);
        if (bicim == DockAcilim.Liste) { MenuGoster(DockAcilimi.Menu(ogeler), d); return; }
        (_menuAcik, _etiket.Visibility) = (true, Visibility.Collapsed);
        DockAcilimi.Ac(d, d.Ad, ogeler, bicim, DockKenar.Alt, Kapandi);
    }

    private void ArkaAc(DockDugmesi d)
    {
        (_menuAcik, _etiket.Visibility) = (true, Visibility.Collapsed);
        ArkaPlanListesi.Ac(_baglam, d, DockKenar.Alt, Kapandi);
    }

    private void MenuGoster(ContextMenu menu, DockDugmesi d)
    {
        (menu.PlacementTarget, menu.Placement) = (d, System.Windows.Controls.Primitives.PlacementMode.Top);
        menu.Closed += (_, _) => Kapandi();
        (_menuAcik, _etiket.Visibility) = (true, Visibility.Collapsed);
        DockAcilimi.MenuAc(menu);
    }

    private void Kapandi() { _menuAcik = false; if (!IsMouseOver) ImlecCikti(); }

    private void Ac(bool acik)
    {
        var hedef = acik || !Toplanir || _menuAcik ? 1 : 0;
        if (_acilma.Hedef == hedef) return;
        _acilma.Hedef = hedef;
        if (AnimasyonMotoru.HareketAzalt) _acilma.Atla(hedef);
        Oynat();
    }

    private void ImlecOynadi(Point p)
    {
        _gizlenme.Stop();
        if (_kayma.Hedef > 0) { if (p.Y >= PencereBoyu - KenarSeridi) GizliligeGec(false); return; }
        Ac(true);
        if (_imlec == p.X) return;
        _imlec = p.X;
        BoyutlariHedefle();
    }

    private void ImlecCikti()
    {
        if (_menuAcik) return;
        (_imlec, _ustundeki, _etiket.Visibility) = (null, null, Visibility.Collapsed);
        BoyutlariHedefle();
        _gizlenme.Start();
    }

    private void EtiketiYaz()
    {
        if (_ustundeki is null || _menuAcik) return;
        _etiketYazisi.Text = _ustundeki.Ad;
        _etiket.Visibility = Visibility.Visible;
        _etiket.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Yerles();
    }

    private double Bas => DockPenceresi.AltBosluk + YanPay;

    private void BoyutlariHedefle()
    {
        // Hedefler normal yerlere göre hesaplanır; büyüyen ikon imleci kovalamaz.
        var x = Bas;
        foreach (var d in _dugmeler)
        {
            var en = _bicim.Boy * d.Oran;
            d.Boyut.Hedef = _imlec is { } i && !AnimasyonMotoru.HareketAzalt ? DockYerlesimi.Boyut(i - x - en / 2, _bicim.Boy, Math.Max(_bicim.Boy, _bicim.EnBuyuk), _bicim.Yaricap) : _bicim.Boy;
            if (AnimasyonMotoru.HareketAzalt) d.Boyut.Atla(_bicim.Boy);
            x += en + Aralik;
        }
        Oynat();
    }

    private void GizlilikHesapla()
    {
        if (IsMouseOver || _menuAcik || _dugmeler.Count == 0) return;
        GizliligeGec(_baglam.Ayarlar.Simdiki.DockGizlenme switch
        {
            DockGizlenme.HerZaman => true,
            DockGizlenme.Kapali or DockGizlenme.YerAyir => false,
            _ => AcikPencereler.OndekiOrtuyorMu(Alan()),
        });
    }

    private Dikdortgen Alan()
    {
        var (c, o) = (Ekran.CalismaAlani, Ekran.Olcek);
        var en = DockPenceresi.AltBosluk + 2 * YanPay + _dugmeler.Sum(d => _bicim.Boy * d.Oran) + Aralik * (_dugmeler.Count - 1);
        return new(c.Sol, c.Alt - (int)((GovdeBoyu + DockPenceresi.AltBosluk) * o), c.Sol + (int)(en * o), c.Alt);
    }

    private void GizliligeGec(bool gizli)
    {
        var hedef = gizli ? Sakli : 0;
        if (_kayma.Hedef == hedef) return;
        _kayma.Hedef = hedef;
        if (!gizli) SiraylaGetir();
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
        _acilma.Ilerle(saniye);
        var suruyor = !_kayma.Durdu || !_acilma.Durdu;
        foreach (var d in _dugmeler) { d.Boyut.Ilerle(saniye); suruyor |= d.GelIlerle(saniye) || !d.Boyut.Durdu; }
        Yerles();
        return suruyor;
    }

    private void Yerles()
    {
        if (_dugmeler.Count == 0)
        {
            (_serit.Width, _serit.Height) = (0, 0);
            SekilAyarla(0, 0, 0, 0, 0);
            return;
        }
        var (x, k) = (Bas, _kayma.Deger);
        var acik = Toplanir ? Math.Clamp(_acilma.Deger, 0, 1) : 1;
        var tam = _dugmeler.Sum(d => d.Boyut.Deger * d.Oran) + Aralik * (_dugmeler.Count - 1) + 2 * YanPay;
        var en = GovdeBoyu + (tam - GovdeBoyu) * acik;
        var taban = PencereBoyu - DockPenceresi.AltBosluk - (Adacik ? AdacikTabani : 3);
        foreach (var d in _dugmeler)
        {
            d.Boyla(d.Boyut.Deger);
            var ust = taban - d.Height + k + d.Gel.Deger;
            // Kapsül açılırken içine sığan düğme belirir.
            var sigan = acik >= 1 ? 1 : Math.Clamp((DockPenceresi.AltBosluk + en - x - d.Width / 2) / d.Width * 2, 0, 1) * Math.Clamp(acik * 3 - 0.6, 0, 1);
            d.Opacity = (1 - Math.Clamp(d.Gel.Deger / GovdeBoyu, 0, 1)) * sigan;
            d.IsHitTestVisible = sigan > 0.5;
            Canvas.SetLeft(d, x);
            Canvas.SetTop(d, ust);
            if (d == _ustundeki)
            {
                Canvas.SetLeft(_etiket, Math.Max(DockPenceresi.AltBosluk, x + (d.Width - _etiket.DesiredSize.Width) / 2));
                Canvas.SetTop(_etiket, ust - _etiket.DesiredSize.Height - 6);
            }
            x += d.Width + Aralik;
        }
        if (_acan is { } a)
        {
            a.Boyla(_bicim.Boy);
            (a.Opacity, a.IsHitTestVisible) = (1 - Math.Clamp(acik * 3, 0, 1), acik < 0.2);
            Canvas.SetLeft(a, DockPenceresi.AltBosluk + (GovdeBoyu - a.Width) / 2);
            Canvas.SetTop(a, taban - a.Height + k);
        }
        if (Govdesiz) SekilAyarla(DockPenceresi.AltBosluk, UstPay + k, 0, 0, 0);
        else SekilAyarla(DockPenceresi.AltBosluk, UstPay + k, en, GovdeBoyu, DockPenceresi.Kose(_bicim.Zemin, GovdeBoyu));
        // Gizliyken yalnızca ekranın dibindeki ince şerit imleci tutar.
        (_serit.Width, _serit.Height) = (en + DockPenceresi.AltBosluk, Govdesiz && _kayma.Hedef == 0 ? GovdeBoyu + DockPenceresi.AltBosluk : KenarSeridi);
        Canvas.SetTop(_serit, PencereBoyu - _serit.Height);
    }
}
