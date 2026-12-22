using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.DockAlani;

/// <summary>Alttaki dock. İmleç yaklaşınca ikonlar dalga gibi büyür, üstüne pencere gelince aşağı çekilir.</summary>
internal sealed class DockPenceresi : KatmanPenceresi
{
    private const double Normal = 46, Aralik = 6, YanPay = 12, GovdeBoyu = 64, AltBosluk = 10,
        UstPay = 98, KenarSeridi = 3, KoseCapi = 20;
    private const string BaslatKimligi = "*baslat", HizliKimligi = "*hizli";

    private readonly Baglam _baglam;
    private readonly DockListesi _liste;
    private readonly Canvas _tuval = new();
    private readonly List<DockDugmesi> _dugmeler = [];
    private readonly Rectangle _serit = new() { Height = KenarSeridi, Fill = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
    private readonly Border _etiket;
    private readonly TextBlock _etiketYazisi = new() { FontSize = 13 };
    private readonly Yay _kayma = new(0, sertlik: 300, sonum: 32);
    private readonly DispatcherTimer _gizlenme = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly Func<double, bool> _kare;
    private readonly double _genislik;
    private readonly DockEkleri _ekler;
    private readonly DispatcherTimer _onizlemeGecikme = new() { Interval = TimeSpan.FromMilliseconds(480) };
    private readonly DispatcherTimer _onizlemeBak = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly Dictionary<string, DockDugmesi> _klasorler = [];
    private OnizlemePenceresi? _onizleme;
    private (int, int, int, int, string) _egri;
    private double? _imlec;
    private DockDugmesi? _ustundeki;
    private bool _menuAcik;

    public DockPenceresi(Ekran ekran, Baglam baglam, DockListesi liste) : base(ekran, baglam.Gorunum)
    {
        _baglam = baglam;
        _liste = liste;
        _kare = Kare;
        _genislik = ekran.Alan.Genislik / ekran.Olcek;
        Title = "Tidebar dock";
        AutomationProperties.SetName(Govde, "Dock");

        _etiket = new Border
        {
            Child = _etiketYazisi,
            Padding = new Thickness(10, 5, 10, 6),
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromArgb(240, 9, 28, 41)),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
        };
        // Gövde camın üstünde duran arka plan; ikonlar gövdeden taştığı için ayrı tuvalde.
        ((Grid)Content).Children.Add(_tuval);
        _tuval.Children.Add(_serit);
        _tuval.Children.Add(_etiket);
        Panel.SetZIndex(_etiket, 1);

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
        PreviewDragEnter += (_, _) => { _gizlenme.Stop(); GizliligeGec(false); };
        DragLeave += (_, _) => _gizlenme.Start();
        _egri = Egri();
        _ekler = new DockEkleri(baglam, () => { if (_ekler is not null) ListeDegisti(); });
        ListeDegisti();
        _kayma.Atla(_kayma.Hedef);
        Yerles();
    }

    /// <summary>Görev çubuğu görünüyorsa dock onun üstünde, gizliyse ekranın dibinde durur.</summary>
    private int Taban => Ekran.CalismaAlani.Alt;

    private double PencereBoyu => UstPay + GovdeBoyu + AltBosluk;

    protected override Dikdortgen Yer
    {
        get
        {
            var boy = (int)Math.Ceiling(PencereBoyu * Ekran.Olcek);
            return new Dikdortgen(Ekran.Alan.Sol, Taban - boy, Ekran.Alan.Sag, Taban);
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
        _ekler.Dispose();
        OnizlemeKapat();
        _gizlenme.Stop();
        base.OnClosed(e);
    }

    private (int, int, int, int, string) Egri()
    {
        var a = _baglam.Ayarlar.Simdiki;
        return (Math.Clamp(a.DockEnBuyuk, 46, 100), Math.Clamp(a.DockYaricap, 60, 400), Math.Clamp(a.DockSertlik, 80, 900), Math.Clamp(a.DockSonum, 8, 80), a.IkonPaketi);
    }

    private void AyarDegisti()
    {
        var yeni = Egri();
        if (yeni == _egri) return;
        // İkon paketi değişince düğmeler baştan çizilir.
        if (yeni.Item5 != _egri.Item5) { foreach (var d in _dugmeler) _tuval.Children.Remove(d); _dugmeler.Clear(); }
        _egri = yeni;
        ListeDegisti();
    }

    private void Zipla(string yol)
    {
        if (!AnimasyonMotoru.HareketAzalt) _dugmeler.Find(d => d.Kimlik.Equals(yol, StringComparison.OrdinalIgnoreCase))?.Zipla();
    }

    private void Susle()
    {
        var golge = _baglam.Bayrak("dock-golge");
        var gunes = _baglam.Bayrak("gorsel-golge") ? Zamanli.Golge(DateTime.Now.TimeOfDay.TotalHours) : (0, 1);
        foreach (var d in _dugmeler) if (d.Oge is { } o) d.Sus(golge, _liste.Tozlu(o), _liste.Yuk(o.Yol), gunes);
    }

    private void ListeDegisti()
    {
        // İkon paketinin yolu ayardan gelir; klasör adından başka bir şey kabul edilmez.
        var paket = _egri.Item5;
        IkonDeposu.Paket = paket.Length > 0 && paket == System.IO.Path.GetFileName(paket) ? System.IO.Path.Combine(Yollar.Varsayilan.IkonPaketleri, paket) : null;
        var onde = AcikPencereler.Ondeki();
        var eski = _dugmeler.ToDictionary(d => d.Kimlik, StringComparer.OrdinalIgnoreCase);
        _dugmeler.Clear();
        _dugmeler.Add(Bul(BaslatKimligi, () => Simge(BaslatKimligi, "Başlat", null, BaslatAc)));
        Ekler(_ekler.Bas);
        var klasorler = _baglam.Ayarlar.Simdiki.DockKlasorleri;
        var sabitSayisi = _liste.Ogeler.Count(o => o.Sabit);
        if (sabitSayisi == 0) Klasorler();
        var sayac = 0;
        foreach (var o in _liste.Ogeler)
        {
            var d = Bul(o.Yol, () => UygulamaDugmesi(o));
            d.Guncelle(o, o.Pencereler.Any(p => p.Tutamac == onde));
            _dugmeler.Add(d);
            if (++sayac == sabitSayisi) Klasorler();
        }
        Ekler(_ekler.Son);
        _dugmeler.Add(Bul(HizliKimligi, () => Simge(HizliKimligi, "Hızlı ayarlar", "\uE9E9", HizliAc)));
        foreach (var kalan in eski.Values) _tuval.Children.Remove(kalan);

        foreach (var d in _dugmeler) (d.Boyut.Sertlik, d.Boyut.Sonum) = (_egri.Item3, _egri.Item4);
        Susle();
        GizlilikHesapla();
        BoyutlariHedefle();

        void Ekler(IEnumerable<string> kimlikler)
        {
            foreach (var k in kimlikler)
            {
                var d = Bul(k, () => _ekler.Olustur(k, Normal, (m, dugme) => MenuGoster(m, dugme)));
                _ekler.Guncelle(d);
                _dugmeler.Add(d);
            }
        }

        void Klasorler()
        {
            // İçindekiler değişince ikonu da değişsin diye kimliğine sayı eklenir.
            foreach (var k in klasorler) _dugmeler.Add(Bul($"*klasor:{k.Ad}:{string.Join('|', k.Uygulamalar.Select(u => u.Yol))}", () => KlasorDugmesi(k)));
        }

        DockDugmesi Bul(string kimlik, Func<DockDugmesi> olustur)
        {
            if (eski.Remove(kimlik, out var bulunan)) return bulunan;
            var yeni = olustur();
            yeni.MouseEnter += (_, _) => { _ustundeki = yeni; EtiketiYaz(); OnizlemePlanla(); };
            _tuval.Children.Add(yeni);
            return yeni;
        }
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

    private static DockDugmesi Simge(string kimlik, string ad, string? simge, Action tikla)
    {
        var d = DockDugmesi.Simgeli(kimlik, ad, simge, Normal);
        d.Click += (_, _) => tikla();
        return d;
    }

    private DockDugmesi UygulamaDugmesi(DockOgesi oge)
    {
        var d = DockDugmesi.Uygulama(oge, Normal);
        d.Click += (_, _) => _liste.Tiklandi(d.Oge!);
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

    private DockDugmesi KlasorDugmesi(DockKlasoru k)
    {
        var d = DockDugmesi.Klasor($"*klasor:{k.Ad}:{string.Join('|', k.Uygulamalar.Select(u => u.Yol))}", k.Ad, k.Uygulamalar.Select(u => IkonDeposu.Al(u.Yol)), Normal);
        d.Click += (_, _) =>
        {
            var m = new ContextMenu();
            foreach (var u in k.Uygulamalar) DockEkleri.Ekle(m, u.Ad, () => _liste.Ac(new DockOgesi(u.Ad, u.Yol, u.Arguman, true, [])), u.Yol);
            MenuGoster(m, d);
        };
        d.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            var m = new ContextMenu();
            DockEkleri.Ekle(m, "Klasörü dağıt", () => _liste.KlasorDagit(k));
            MenuGoster(m, d);
        };
        return d;
    }

    private void OnizlemePlanla()
    {
        _onizlemeGecikme.Stop();
        if (_onizleme is not null && _ustundeki?.Oge?.Pencereler.Count is not > 0) OnizlemeKapat();
        if (_baglam.Bayrak("dock-onizleme") && _ustundeki?.Oge?.Pencereler.Count > 0) _onizlemeGecikme.Start();
    }

    private void OnizlemeAc()
    {
        _onizlemeGecikme.Stop();
        if (_menuAcik || _ustundeki is not { Oge: { Pencereler.Count: > 0 } o } d || !IsMouseOver) return;
        OnizlemeKapat();
        var ic = Yer;
        var orta = ic.Sol + (int)((Canvas.GetLeft(d) + d.Width / 2) * Ekran.Olcek);
        _onizleme = new OnizlemePenceresi(Ekran, o.Pencereler, (orta, ic.Ust + (int)((UstPay - 22) * Ekran.Olcek)), () => { OnizlemeKapat(); ImlecCikti(); });
        _etiket.Visibility = Visibility.Collapsed;
        _onizleme.Show();
        _onizlemeBak.Start();
    }

    /// <summary>İmleç dock ile önizleme arasındaki boşluktan geçerken kapanmasın diye yer denetlenir.</summary>
    private void OnizlemeyeBak()
    {
        if (_onizleme is null) { _onizlemeBak.Stop(); return; }
        var (a, n) = (_onizleme.Alan, Pencere.Imlec());
        if (IsMouseOver || n.X >= a.Sol && n.X <= a.Sag && n.Y >= a.Ust && n.Y <= Taban) return;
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
        (menu.PlacementTarget, menu.Placement) = (d, System.Windows.Controls.Primitives.PlacementMode.Top);
        menu.Closed += (_, _) => { _menuAcik = false; if (!IsMouseOver) ImlecCikti(); };
        _menuAcik = true;
        _etiket.Visibility = Visibility.Collapsed;
        menu.IsOpen = true;
    }

    private void MenuAc(DockDugmesi d)
    {
        var oge = d.Oge!;
        var menu = new ContextMenu();
        foreach (var p in oge.Pencereler) Ekle(p.Baslik.Length > 60 ? p.Baslik[..57] + "..." : p.Baslik, () => AcikPencereler.OneGetir(p.Tutamac));
        if (oge.Pencereler.Count > 0) menu.Items.Add(new Separator());
        Ekle(oge.Pencereler.Count > 0 ? "Yeni pencere" : "Aç", () => _liste.Ac(oge));
        Ekle(oge.Sabit ? "Dock'tan kaldır" : "Dock'a sabitle", () =>
        {
            if (oge.Sabit && !AnimasyonMotoru.HareketAzalt) DockEkleri.Duman(_tuval, new Point(Canvas.GetLeft(d) + d.Width / 2, Canvas.GetTop(d) + d.Height / 2));
            _liste.SabitDegistir(oge);
        });
        var klasor = new MenuItem { Header = "Klasöre taşı" };
        foreach (var k in _baglam.Ayarlar.Simdiki.DockKlasorleri) DockEkleri.Ekle(klasor, k.Ad, () => _liste.KlasoreTasi(oge, k.Ad));
        DockEkleri.Ekle(klasor, "Yeni klasör", () => _liste.KlasoreTasi(oge, null));
        menu.Items.Add(klasor);
        if (_baglam.Bayrak("dock-son") && SonDosyalar.Al(6, oge.Yol) is { Count: > 0 } son)
        {
            menu.Items.Add(new Separator());
            foreach (var f in son) DockEkleri.Ekle(menu, System.IO.Path.GetFileName(f), () => DockEkleri.Ac(f), f);
        }
        if (oge.Pencereler.Count > 0)
            Ekle(oge.Pencereler.Count == 1 ? "Kapat" : "Bütün pencereleri kapat", () => { foreach (var p in oge.Pencereler) AcikPencereler.Kapat(p.Tutamac); });
        menu.Items.Add(new Separator());
        Ekle("Tidebar ayarları", _baglam.AyarlariAc);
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
        if (_kayma.Hedef > 0) { if (p.Y >= PencereBoyu - KenarSeridi) GizliligeGec(false); return; }
        if (_imlec == p.X) return;
        _imlec = p.X;
        BoyutlariHedefle();
    }

    private void ImlecCikti()
    {
        if (_menuAcik || _onizleme is not null) return;
        _onizlemeGecikme.Stop();
        _imlec = null;
        _ustundeki = null;
        _etiket.Visibility = Visibility.Collapsed;
        BoyutlariHedefle();
        _gizlenme.Start();
    }

    private void EtiketiYaz()
    {
        if (_ustundeki is null || _menuAcik || _onizleme is not null) return;
        _etiketYazisi.Text = _ustundeki.Ad;
        _etiket.Visibility = Visibility.Visible;
        _etiket.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Yerles();
    }

    private void BoyutlariHedefle()
    {
        // Hedefler ikonların normal yerine göre hesaplanır; büyüyen ikon imleci kovalayıp titremez.
        var normal = DockYerlesimi.SolKenarlar([.. _dugmeler.Select(_ => Normal)], Aralik, _genislik / 2);
        for (var i = 0; i < _dugmeler.Count; i++)
        {
            var y = _dugmeler[i].Boyut;
            y.Hedef = _imlec is { } x ? DockYerlesimi.Boyut(x - normal[i] - Normal / 2, Normal, _egri.Item1, _egri.Item2) : Normal;
            if (AnimasyonMotoru.HareketAzalt) y.Atla(Normal);
        }
        Oynat();
    }

    private void GizlilikHesapla()
    {
        if (IsMouseOver || _menuAcik || _onizleme is not null) return;
        GizliligeGec(_baglam.Ayarlar.Simdiki.DockGizlenme switch
        {
            DockGizlenme.HerZaman => true,
            DockGizlenme.Kapali => false,
            _ => AcikPencereler.OndekiOrtuyorMu(GovdeAlani()),
        });
    }

    private Dikdortgen GovdeAlani()
    {
        var o = Ekran.Olcek;
        var yari = (_dugmeler.Count * (Normal + Aralik) / 2 + YanPay) * o;
        var orta = (Ekran.Alan.Sol + Ekran.Alan.Sag) / 2;
        return new Dikdortgen((int)(orta - yari), Taban - (int)((GovdeBoyu + AltBosluk) * o), (int)(orta + yari), Taban);
    }

    private void GizliligeGec(bool gizli)
    {
        var hedef = gizli ? GovdeBoyu + AltBosluk + 4 : 0;
        if (_kayma.Hedef == hedef) return;
        _kayma.Hedef = hedef;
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
            suruyor |= !d.Boyut.Durdu;
        }
        Yerles();
        return suruyor;
    }

    private void Yerles()
    {
        var boyutlar = _dugmeler.Select(d => d.Boyut.Deger).ToArray();
        var sollar = DockYerlesimi.SolKenarlar(boyutlar, Aralik, _genislik / 2);
        var taban = UstPay + GovdeBoyu - 4 + _kayma.Deger;
        for (var i = 0; i < _dugmeler.Count; i++)
        {
            var d = _dugmeler[i];
            d.Width = boyutlar[i];
            d.Height = boyutlar[i] + DockDugmesi.AltPay;
            Canvas.SetLeft(d, sollar[i]);
            Canvas.SetTop(d, taban - d.Height);
            if (d == _ustundeki)
            {
                Canvas.SetLeft(_etiket, sollar[i] + boyutlar[i] / 2 - _etiket.DesiredSize.Width / 2);
                Canvas.SetTop(_etiket, taban - d.Height - _etiket.DesiredSize.Height - 6);
            }
        }

        var sol = sollar[0] - YanPay;
        var en = sollar[^1] + boyutlar[^1] + YanPay - sol;
        SekilAyarla(sol, UstPay + _kayma.Deger, en, GovdeBoyu, KoseCapi);
        _serit.Width = en;
        Canvas.SetLeft(_serit, sol);
        Canvas.SetTop(_serit, PencereBoyu - KenarSeridi);
    }
}
