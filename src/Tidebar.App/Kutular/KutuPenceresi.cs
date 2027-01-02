using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Kutular;

/// <summary>Kutunun içeriği: serbestken yatay, köşede kare, kenarda dikey; saklıyken yalnızca ucu görünür.</summary>
internal enum KutuIci { Serbest, Kose, Kenar, Uc }

/// <summary>
/// Ekranda yüzen küçük kutuların ortak temeli. Sürüklenir, köşeye veya kenara yapışınca biçim değiştirir, fırlatılınca
/// köşeye kayar, başka bir kutunun yanına gelince ona kenetlenir. İçeriği ve ölçüleri türeyen sınıf verir.
/// </summary>
internal abstract class KutuPenceresi : KatmanPenceresi
{
    protected override string Parca => "ada";
    protected override bool OdaktaSoluk => true;
    // Arkadaki sayfanın yazıları kutudakilere karışmasın.
    protected override double EnAzDoluluk => 0.9;
    protected override double Saydamlik => Ayar.Saydamlik / 100.0;

    /// <summary>Saklı ucun ekranın dışında kalan parçası; kenara bakan köşeleri düz görünür.</summary>
    private const double Pay = 10, UcTasma = 14, UstBosluk = 8, AdaArasi = 8;
    private static readonly int[] Saydamliklar = [100, 85, 70, 55, 40];

    protected readonly Baglam Baglam;
    private readonly Grid _ic = new() { Background = new SolidColorBrush(Color.FromArgb(6, 0, 0, 0)) }; // Soluk kutu da tıklamayı alsın.
    private readonly Dictionary<KutuIci, Grid> _icler = [];
    private readonly List<(Border Zemin, KutuIci Ic)> _zeminler = [];
    private readonly ScaleTransform _ucOran = new(1, 0);
    private readonly Yay _acik = new(0, sertlik: 260, sonum: 26, esik: 0.002), _gecis = new(1, sertlik: 170, sonum: 26, esik: 0.002);
    // Görünen kenarların asıl yerlerinden uzaklığı. Biçim değişince sıfıra akar; sürüklerken kutu imleçten geri kalmaz.
    private readonly Yay _sol = new(0), _ust = new(0), _sag = new(0), _alt = new(0), _koseFarki = new(0);
    private readonly Func<double, bool> _kare;
    private readonly DispatcherTimer _geciciSonu = new();
    private readonly List<(long An, int X, int Y)> _ornekler = [];

    private Cerceve _hedef, _ev;
    private double _kose;
    private KutuIci _simdiki = (KutuIci)(-1);
    private KutuIci? _onceki;
    private Dikdortgen _pencere;
    private bool _hazir, _carpacak, _menude;
    private int _tekerlek;
    private (KutuIci Ic, double Oran)? _gecici;
    private KutuBicimi? _cekildigi;

    private (int X, int Y)? _basildi;
    private DependencyObject? _basilan;
    private Cerceve _basilanYer;
    private Cerceve? _suruklenen;
    private KutuBicimi _birakilinca;
    private string? _kenetlenen;
    private bool _evde;
    private IReadOnlyList<(KutuPenceresi Kutu, Cerceve Bas)> _grup = [];
    private YapismaIzi? _iz;

    protected KutuPenceresi(Ekran ekran, Baglam baglam, string kimlik, string baslik, string ad) : base(ekran, baglam.Gorunum)
    {
        (Baglam, Kimlik, _kare) = (baglam, kimlik, Kare);
        Title = baslik;
        AutomationProperties.SetName(Govde, ad);
        Govde.Child = _ic;
        Govde.ClipToBounds = true;
        Govde.Cursor = Cursors.Hand;
        _geciciSonu.Tick += (_, _) => { _geciciSonu.Stop(); _gecici = null; YereBak(); };
        Govde.MouseLeftButtonDown += (_, e) => { Basildi(e.OriginalSource as DependencyObject); Govde.CaptureMouse(); e.Handled = true; };
        Govde.MouseMove += (_, _) => Suruklendi();
        Govde.MouseLeftButtonUp += (_, _) => { if (_basildi is not null && !Birak()) Dokunuldu(); };
        // Yakalama başka bir pencereye geçerse kutu imlece yapışık kalmasın.
        Govde.LostMouseCapture += (_, _) => Birak();
        Govde.MouseRightButtonUp += (_, e) => { e.Handled = true; MenuyuAc(); };
        Govde.MouseWheel += (_, e) => { e.Handled = true; Cevrildi(e.Delta); };
    }

    public string Kimlik { get; }
    protected KutuAyari Ayar => Baglam.Ayarlar.Simdiki.KutuAl(Kimlik);
    private KutuMasasi Masa => Baglam.KutuMasa;
    private KutuYeri Yeri => Ayar.YerAl(Masa.Uygulama) ?? IlkYer;
    public string Grup => Yeri.Grup;
    public bool SerbestMi => Yeri.Bicim == KutuBicimi.Serbest;
    protected KutuBicimi Bicim => Yeri.Bicim;
    /// <summary>Ekranda yer tutuyor mu.</summary>
    public bool Masada => _hazir && _acik.Hedef > 0 && !Gizli;
    /// <summary>Köşeye veya kenara yapışıksa oradaki yeri.</summary>
    public Cerceve? YapisikYer => SerbestMi || _suruklenen is not null ? null : _ev;
    protected bool Gorunur => _acik.Hedef > 0;

    /// <summary>Hiç taşınmamış kutunun yeri.</summary>
    protected abstract KutuYeri IlkYer { get; }
    /// <summary>İçeriğin orta boydaki ölçüsü. Saklı uç için sorulmaz.</summary>
    protected abstract (double En, double Boy) Olcu(KutuIci ic);
    /// <summary>Serbestken altına eklenen geçici kısım. Alttaki kenetli komşular bu kadar iner, kayıtlı yerleri değişmez.</summary>
    protected virtual double EkBoy => 0;
    private double TamEkBoy => EkBoy * Kutu.Oran(Ayar.Boy);
    /// <summary>Gösterecek bir şeyi var mı.</summary>
    protected abstract bool Istenen { get; }
    /// <summary>Sürüklenmeden tıklandı.</summary>
    protected abstract void Tiklandi(DependencyObject? neresi);
    protected abstract void Kapat();
    /// <summary>Kutu belirdi veya çekildi; boşuna çalışan zamanlayıcı durur.</summary>
    protected virtual void GorunurlukDegisti() { }
    protected virtual void MenuyeEkle(ContextMenu m) { }
    protected virtual bool CtrlTekerlek(int delta) => false;
    protected virtual void UstuneGelindi(bool ustunde) { }
    protected virtual double KoseYaricapi(KutuIci ic) => ic switch { KutuIci.Kose => 24, KutuIci.Uc => 12, _ => 20 * AdaPenceresi.OlcuAl(Baglam.Ayarlar.Simdiki).Kose / 100.0 };

    /// <summary>Türeyen sınıf içeriklerini verip kutuyu başlatır.</summary>
    protected void Kur(Grid serbest, Grid kose, Grid kenar)
    {
        (_icler[KutuIci.Serbest], _icler[KutuIci.Kose], _icler[KutuIci.Kenar], _icler[KutuIci.Uc]) = (serbest, kose, kenar, UcKur());
        foreach (var g in _icler.Values)
        {
            (g.HorizontalAlignment, g.VerticalAlignment, g.Visibility) = (HorizontalAlignment.Center, VerticalAlignment.Center, Visibility.Collapsed);
            _ic.Children.Add(g);
        }
        Govde.MouseEnter += (_, _) => UstuneGelindi(true);
        Govde.MouseLeave += (_, _) => UstuneGelindi(false);
        _hazir = true;
        Masa.Ekle(this);
        Baglam.AdaAcikDegisti += Gorun;
        Baglam.Ayarlar.Degisti += AyarDegisti;
        YereBak();
        Gorun();
    }

    protected override void OnClosed(EventArgs e)
    {
        _hazir = false;
        _iz?.Close();
        _geciciSonu.Stop();
        _acik.Hedef = 0;
        GorunurlukDegisti();
        Baglam.AdaAcikDegisti -= Gorun;
        Baglam.Ayarlar.Degisti -= AyarDegisti;
        Masa.Cikar(this);
        base.OnClosed(e);
    }

    protected override Dikdortgen Yer => _pencere;

    /// <summary>İçeriğin altındaki renkli zemin; köşesi kutununkini izler.</summary>
    protected Border Zemin(Border b, KutuIci ic) { _zeminler.Add((b, ic)); return b; }

    private Grid UcKur()
    {
        var dolu = new Border { CornerRadius = new CornerRadius(1.5), RenderTransform = _ucOran, RenderTransformOrigin = new Point(0, 1) };
        dolu.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        return new Grid { Children = { new Grid { Width = 3, Margin = new Thickness(0, 14, 0, 14), IsHitTestVisible = false, Children = { new Border { CornerRadius = new CornerRadius(1.5), Background = Palet.OrtuFircasi(40) }, dolu } } } };
    }

    /// <summary>Saklı uçtaki dik çizginin doluluğu.</summary>
    protected void UcYaz(double? oran, string ipucu)
    {
        _ucOran.ScaleY = oran ?? 0;
        _icler[KutuIci.Uc].ToolTip = ipucu;
    }

    // Yerler. Başlangıç çalışma alanının köşesi, birim ekran ölçeğinden bağımsızdır.

    private (double En, double Boy) Alan => (Ekran.CalismaAlani.Genislik / Ekran.Olcek, Ekran.CalismaAlani.Yukseklik / Ekran.Olcek);
    private Cerceve TumEkran
    {
        get
        {
            var (a, c, o) = (Ekran.Alan, Ekran.CalismaAlani, Ekran.Olcek);
            return new((a.Sol - c.Sol) / o, (a.Ust - c.Ust) / o, a.Genislik / o, a.Yukseklik / o);
        }
    }

    private Dikdortgen Piksel(Cerceve g)
    {
        var (c, o) = (Ekran.CalismaAlani, Ekran.Olcek);
        return new(c.Sol + (int)Math.Round(g.X * o), c.Ust + (int)Math.Round(g.Y * o), c.Sol + (int)Math.Round(g.Sag * o), c.Ust + (int)Math.Round(g.Alt * o));
    }

    private (double En, double Boy) Boyut(KutuIci ic, double oran)
    {
        var (en, boy) = Olcu(ic);
        return (Math.Round(en * oran), Math.Round(boy * oran));
    }

    private static KutuIci Icerik(KutuBicimi b) => Kutu.Sakli(b) ? KutuIci.Uc : Kutu.Koseli(b) ? KutuIci.Kose : Kutu.Kenarli(b) ? KutuIci.Kenar : KutuIci.Serbest;

    /// <summary>Dock, sol alttaki araçlar ve sağ alttaki masaüstü düğmesi açılınca kutu altlarında kalmaz.</summary>
    internal static KutuBoslugu Bosluk(Tidebar.Core.Ayar.Ayarlar a)
    {
        bool Acik(string m) => a.Moduller.GetValueOrDefault(m, true);
        double Dock(DockKenar k) => Acik("dock") && a.DockKenar == k ? DockPenceresi.Pay(a) : Kutu.Ust;
        return new(Dock(DockKenar.Sol), Dock(DockKenar.Sag), Dock(DockKenar.Alt), Math.Max(Kutu.Ust, Acik("masaustu-dugmesi") ? 72 : 0));
    }

    private Cerceve Yapisik(KutuBicimi b, double orta, KutuIci ic, double oran)
    {
        var ((en, boy), (w, h)) = (Alan, ic == KutuIci.Uc ? (0, 0) : Boyut(ic, oran));
        return Kutu.Ayir(Kutu.Yer(b, w, h, orta, en, boy, Bosluk(Baglam.Ayarlar.Simdiki)), Masa.Dolu(this), en, boy, Kutu.Altta(b));
    }

    /// <summary>Kutunun serbest yeri; yeri yoksa adanın hemen altı.</summary>
    private Cerceve Serbest(KutuYeri y)
    {
        var (en, boy) = Boyut(KutuIci.Serbest, Kutu.Oran(Ayar.Boy));
        var t = TumEkran;
        _kayma = 0;
        if (y.Yatay is not { } x) return AdaAlti(en, boy);
        var g = new Cerceve(t.X + t.En * x - en / 2, t.Y + t.Boy * y.Dikey, en, boy);
        foreach (var k in Masa.Grubu(this)) if (k.TamEkBoy > 0 && g.Y >= k._ev.Alt - k.TamEkBoy - 1) _kayma += k.TamEkBoy;
        return Sigdir(g with { Y = g.Y + _kayma });
    }
    private double _kayma;

    private Cerceve AdaAlti(double en, double boy)
    {
        var a = Baglam.Ayarlar.Simdiki;
        var (orta, ust) = AdaPenceresi.Konum(Ekran, a);
        return Sigdir(new((orta - Ekran.CalismaAlani.Sol) / Ekran.Olcek - en / 2, (ust - Ekran.CalismaAlani.Ust) / Ekran.Olcek + UstBosluk + AdaPenceresi.OlcuAl(a).HapBoyu + AdaArasi, en, boy));
    }

    private Cerceve Sigdir(Cerceve g)
    {
        var t = TumEkran;
        return g with { X = Math.Clamp(g.X, t.X + 8, Math.Max(t.X + 8, t.Sag - 8 - g.En)), Y = Math.Clamp(g.Y, t.Y, Math.Max(t.Y, t.Alt - 8 - g.Boy)) };
    }

    private KutuYeri SerbestYeri(Cerceve g, string grup, double kayma = 0) { var t = TumEkran; return new() { Yatay = (g.OrtaX - t.X) / t.En, Dikey = (g.Y - kayma - t.Y) / t.Boy, Grup = grup }; }
    private double Ortasi(Cerceve g) => Math.Clamp(g.OrtaY / Alan.Boy, 0, 1);

    private Cerceve EvYeri(KutuYeri y) => y.Bicim == KutuBicimi.Serbest ? Serbest(y) : Yapisik(y.Bicim, y.Dikey, Icerik(y.Bicim), Kutu.Oran(Ayar.Boy));

    /// <summary>Yerini, biçimini ve boyunu ayarlara göre yeniden bulur; değiştiyse oraya akar.</summary>
    public void YereBak()
    {
        if (!_hazir) return;
        var (yer, oran) = (Yeri, Kutu.Oran(Ayar.Boy));
        var once = _ev;
        _ev = EvYeri(yer);
        KutuIci ic;
        Cerceve g;
        if (_suruklenen is { } s) (ic, g) = (KutuIci.Serbest, s);
        else if (_cekildigi is { } c) (ic, g) = (KutuIci.Uc, Yapisik(c, Ortasi(_ev), KutuIci.Uc, 1));
        else if (_gecici is { } gc)
        {
            (ic, oran) = (gc.Ic, oran * gc.Oran);
            var b = Kutu.Ac(yer.Bicim);
            var (w, h) = Boyut(ic, oran);
            g = b == KutuBicimi.Serbest ? Sigdir(new(_ev.OrtaX - w / 2, _ev.Y, w, h)) : Yapisik(b, Ortasi(_ev), ic, oran);
        }
        else (ic, g) = (Icerik(yer.Bicim), _ev);
        if (ic == KutuIci.Uc)
        {
            oran = 1;
            g = g with { X = g.OrtaX < Alan.En / 2 ? g.X - UcTasma : g.X, En = g.En + UcTasma };
        }
        Gec(g, ic, oran, KoseYaricapi(ic) * oran);
        if (once != _ev) Masa.Bildir(this);
    }

    private void Gec(Cerceve g, KutuIci ic, double oran, double kose)
    {
        var (eski, eskiKose) = (_hedef, _kose);
        (_hedef, _kose) = (g, kose);
        IcYaz(ic, oran);
        var akar = IsLoaded && _acik.Deger > 0.4 && !AnimasyonMotoru.HareketAzalt;
        if (!akar) foreach (var y in Kenarlar) y.Atla(0);
        else if (g != eski || kose != eskiKose)
        {
            // Gidilen yöndeki kenar önden koşar, arkadaki geriden gelir; kutu akan bir damla gibi uzayıp toparlanır.
            Ayarla(_sol, eski.X - g.X, g.OrtaX < eski.OrtaX);
            Ayarla(_sag, eski.Sag - g.Sag, g.OrtaX > eski.OrtaX);
            Ayarla(_ust, eski.Y - g.Y, g.OrtaY < eski.OrtaY);
            Ayarla(_alt, eski.Alt - g.Alt, g.OrtaY > eski.OrtaY);
            Ayarla(_koseFarki, eskiKose - kose, false);
        }
        if (!akar && _carpacak) Carp();
        if (IsLoaded) Canlan(); else Yerles();

        static void Ayarla(Yay y, double fark, bool onde)
        {
            var d = y.Deger + fark;
            y.Atla(d);
            y.Hedef = 0;
            (y.Sertlik, y.Sonum) = onde ? (330, 29) : (170, 21);
        }
    }
    private Yay[] Kenarlar => _kenarlar ??= [_sol, _ust, _sag, _alt, _koseFarki];
    private Yay[]? _kenarlar;

    private void IcYaz(KutuIci ic, double oran)
    {
        var g = _icler[ic];
        var (en, boy) = ic == KutuIci.Uc ? (Kutu.SakliEn, Kutu.SakliBoy) : Olcu(ic);
        (g.Width, g.Height) = (en - 2, boy - 2);
        g.LayoutTransform = oran == 1 ? null : new ScaleTransform(oran, oran);
        // Saklı ucun görünen yarısı ekranın kenarındadır.
        g.Margin = ic == KutuIci.Uc ? (_hedef.OrtaX < Alan.En / 2 ? new Thickness(UcTasma, 0, 0, 0) : new Thickness(0, 0, UcTasma, 0)) : default;
        foreach (var (z, zi) in _zeminler) if (zi == ic) z.CornerRadius = new CornerRadius(Math.Max(0, (_kose * Palet.Tek.Tema.Kose - 1) / oran));
        if (ic == _simdiki) return;
        if (_onceki is { } o && o != ic) _icler[o].Visibility = Visibility.Collapsed;
        _onceki = _icler.ContainsKey(_simdiki) ? _simdiki : null;
        _simdiki = ic;
        g.Visibility = Visibility.Visible;
        _gecis.Atla(0);
        _gecis.Hedef = 1;
        if (!IsLoaded || AnimasyonMotoru.HareketAzalt) _gecis.Atla(1);
    }

    private void AyarDegisti()
    {
        if (_suruklenen is not null) return;
        SolmaUygula();
        YereBak();
    }

    /// <summary>Gösterecek bir şey yokken ve açık ada üstüne gelecekken geri çekilir.</summary>
    protected void Gorun()
    {
        if (!_hazir) return;
        double hedef = Istenen && !(Baglam.AdaAcik && Piksel(_ev) is var b && AdaPenceresi.AcikYer(Ekran, Baglam.Ayarlar.Simdiki) is var a && b.Sol < a.Sag && b.Sag > a.Sol && b.Ust < a.Alt && b.Alt > a.Ust) ? 1 : 0;
        if (hedef != _acik.Hedef)
        {
            _acik.Hedef = hedef;
            GorunurlukDegisti();
            if (hedef > 0) YereBak(); else { _cekildigi = null; _gecici = null; }
            Masa.Bildir(this);
        }
        if (AnimasyonMotoru.HareketAzalt || !IsLoaded && hedef == 0) { _acik.Atla(hedef); Yerles(); }
        else Canlan();
    }

    private void Canlan() => AnimasyonMotoru.Baslat(_kare, "ada");

    private bool Kare(double saniye)
    {
        if (!_hazir) return false;
        _acik.Ilerle(saniye);
        _gecis.Ilerle(saniye);
        foreach (var y in Kenarlar) y.Ilerle(saniye);
        if (_carpacak && Math.Abs(Kutu.Solda(Bicim) ? _sol.Deger : _sag.Deger) < 3 && Math.Abs(_ust.Deger) + Math.Abs(_alt.Deger) < 24) Carp();
        Yerles();
        return !(_acik.Durdu && _gecis.Durdu && Array.TrueForAll(Kenarlar, y => y.Durdu));
    }

    /// <summary>Kenara değince duyulan kısa ses ve kutunun jöle gibi bir kez ezilmesi.</summary>
    private void Carp()
    {
        _carpacak = false;
        var sol = Kutu.Solda(Bicim);
        Baglam.Gorunum.SesCal(SesTuru.Ac, sol ? -0.8 : 0.8);
        if (AnimasyonMotoru.HareketAzalt) return;
        var it = Math.Min(460, _hedef.En * 4.5);
        (sol ? _sag : _sol).Durt(sol ? -it : it);
        _ust.Durt(-it * 0.28);
        _alt.Durt(it * 0.28);
        foreach (var y in (Yay[])[_sol, _sag, _ust, _alt]) (y.Sertlik, y.Sonum) = (300, 20);
    }

    private void Yerles()
    {
        var a = Math.Max(0, _acik.Deger);
        Govde.Visibility = a > 0.02 ? Visibility.Visible : Visibility.Hidden;
        var (o, t) = (Ekran.Olcek, TumEkran);
        var (x1, y1, x2, y2) = (_hedef.X + _sol.Deger, _hedef.Y + _ust.Deger, _hedef.Sag + _sag.Deger, _hedef.Alt + _alt.Deger);
        (x2, y2) = (Math.Max(x1 + 12, x2), Math.Max(y1 + 12, y2));
        // Yapışık kutu ait olduğu köşeden veya kenardan büyür.
        var (en, boy) = ((x2 - x1) * (0.8 + 0.2 * a), (y2 - y1) * (0.6 + 0.4 * a));
        var (yerde, orta) = (SerbestMi || _suruklenen is not null, (x1 + x2) / 2);
        var x = yerde ? orta - en / 2 : orta < Alan.En / 2 ? x1 : x2 - en;
        var y = yerde || Bicim is KutuBicimi.SolUst or KutuBicimi.SagUst ? y1 : Kutu.Altta(Bicim) ? y2 - boy : (y1 + y2 - boy) / 2;
        x = Math.Clamp(x, t.X - UcTasma, Math.Max(t.X, t.Sag + UcTasma - en));
        var g = Piksel(new(x, y, en, boy));
        PencereyiYerlestir(g, o);
        var p = _pencere;
        var gc = Math.Clamp(_gecis.Deger, 0, 1);
        foreach (var (ic, k) in _icler)
        {
            if (ic == _simdiki) k.Opacity = Math.Clamp(a * 2 - 1, 0, 1) * Math.Clamp(gc * 1.7 - 0.7, 0, 1);
            else if (ic == _onceki) { k.Opacity = Math.Clamp(1 - gc * 2.4, 0, 1); k.Visibility = k.Opacity > 0 ? Visibility.Visible : Visibility.Collapsed; }
        }
        if (a <= 0.02) { SekilAyarla(0, 0, 0, 0, 0); return; }
        var (gEn, gBoy) = (g.Genislik / o, g.Yukseklik / o);
        SekilAyarla((g.Sol - p.Sol) / o, (g.Ust - p.Ust) / o, gEn, gBoy, Math.Max(0, Math.Min(_kose + _koseFarki.Deger, Math.Min(gEn, gBoy) / 2)));
    }

    /// <summary>
    /// Pencereyi taşımak veya büyütmek ekranın bir sonraki yenilenmesini bekletir. Bu yüzden kutu akarken pencere geçilen
    /// yolun tamamını kaplar ve gövde içinde hareket eder; durunca pencere gövdeye göre küçülür.
    /// </summary>
    private void PencereyiYerlestir(Dikdortgen g, double o)
    {
        var (pay, e, h) = ((int)Math.Ceiling(Pay * o), Ekran.Alan, Piksel(_hedef));
        // Saklı uç ekranın kenarında kesilir; öbür ekrana taşmaz.
        Dikdortgen Kirp(int sol, int ust, int sag, int alt, int p) => new(Math.Max(e.Sol, sol - p), Math.Max(e.Ust, ust - p), Math.Min(e.Sag, sag + p), Math.Min(e.Alt, alt + p));
        var yeni = Kirp(g.Sol, g.Ust, g.Sag, g.Alt, pay);
        if (IsLoaded && Array.Exists(Kenarlar, y => !y.Durdu))
        {
            if (yeni.Sol >= _pencere.Sol && yeni.Ust >= _pencere.Ust && yeni.Sag <= _pencere.Sag && yeni.Alt <= _pencere.Alt) return;
            yeni = Kirp(Math.Min(g.Sol, h.Sol), Math.Min(g.Ust, h.Ust), Math.Max(g.Sag, h.Sag), Math.Max(g.Alt, h.Alt), pay + (int)(SalinimPayi * o));
        }
        if (yeni == _pencere) return;
        _pencere = yeni;
        Tasi();
    }
    private const double SalinimPayi = 30;

    // Taşıma

    private void Basildi(DependencyObject? neresi)
    {
        (_basildi, _basilan) = (Pencere.Imlec(), neresi);
        _ornekler.Clear();
    }

    private void Suruklendi()
    {
        if (_basildi is not { } b) return;
        var n = Pencere.Imlec();
        var (dx, dy) = ((n.X - b.X) / Ekran.Olcek, (n.Y - b.Y) / Ekran.Olcek);
        if (_suruklenen is null)
        {
            if (Math.Abs(dx) + Math.Abs(dy) < 8) return;
            SurukleBasla(b);
        }
        _ornekler.Add((Environment.TickCount64, n.X, n.Y));
        if (_ornekler.Count > 32) _ornekler.RemoveAt(0);
        var istenen = _basilanYer with { X = _basilanYer.X + dx, Y = _basilanYer.Y + dy };
        if (_grup.Count > 0)
        {
            var (gx, gy) = Kutu.GrupSiniri([_basilanYer, .. _grup.Select(k => k.Bas)], dx, dy, TumEkran);
            Gotur(_basilanYer with { X = _basilanYer.X + gx, Y = _basilanYer.Y + gy }, false);
            foreach (var (k, bas) in _grup) k.Gotur(bas with { X = bas.X + gx, Y = bas.Y + gy }, false);
            return;
        }
        var yer = Sigdir(istenen);
        var (once, evdeydi) = (_kenetlenen, _evde);
        // Kendi yerine, adanın altına yaklaşınca oraya oturur.
        var ev = AdaAlti(yer.En, yer.Boy);
        _evde = IlkYer is { Bicim: KutuBicimi.Serbest, Yatay: null } && Math.Abs(yer.X - ev.X) < 30 && Math.Abs(yer.Y - ev.Y) < 24;
        if (_evde) yer = ev;
        var (en, boy) = Alan;
        _birakilinca = Kutu.Sec(istenen, (n.X - Ekran.CalismaAlani.Sol) / Ekran.Olcek, en, boy);
        var kenet = _birakilinca == KutuBicimi.Serbest && !_evde ? Kutu.Kenetle(yer, Masa.Serbestler(this).Select(k => (k.Kimlik, k._ev))) : null;
        (yer, _kenetlenen) = (kenet?.Yer ?? yer, kenet?.Kimlik);
        IzGoster(istenen);
        Gotur(yer, once != _kenetlenen || evdeydi != _evde);
    }

    private void SurukleBasla((int X, int Y) b)
    {
        _gecici = null;
        _geciciSonu.Stop();
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        _grup = ctrl || !SerbestMi || _cekildigi is not null ? [] : [.. Masa.Grubu(this).Select(k => (k, k._ev))];
        var (w, h) = Boyut(KutuIci.Serbest, Kutu.Oran(Ayar.Boy));
        // Yapışıkken sürüklemeye başlanınca yatay kutu imlecin altına gelir.
        _basilanYer = SerbestMi && _cekildigi is null ? _ev : new((b.X - Ekran.CalismaAlani.Sol) / Ekran.Olcek - w / 2, (b.Y - Ekran.CalismaAlani.Ust) / Ekran.Olcek - h / 2, w, h);
        _cekildigi = null;
    }

    /// <summary>Sürüklenen yere götürür. İlk adımda ve yapışırken akar, sonra imleci birebir izler.</summary>
    private void Gotur(Cerceve g, bool akarak)
    {
        var ilk = _suruklenen is null;
        _suruklenen = g;
        if (ilk) { YereBak(); Masa.Bildir(this); return; }
        if (akarak && !AnimasyonMotoru.HareketAzalt)
        {
            Gec(g, KutuIci.Serbest, Kutu.Oran(Ayar.Boy), _kose);
            return;
        }
        _hedef = g;
        Yerles();
    }

    /// <summary>Bırakılınca yapışacağı yeri soluk bir çerçeveyle gösterir.</summary>
    private void IzGoster(Cerceve istenen)
    {
        if (_birakilinca == KutuBicimi.Serbest) { _iz?.Hide(); return; }
        _iz ??= new YapismaIzi();
        var (ic, oran) = (Icerik(_birakilinca), Kutu.Oran(Ayar.Boy));
        _iz.Goster(Piksel(Yapisik(_birakilinca, Ortasi(istenen), ic, oran)), KoseYaricapi(ic) * oran);
    }

    /// <returns>Kutu taşındıysa true; yalnızca tıklandıysa false.</returns>
    private bool Birak()
    {
        if (_basildi is null) return false;
        _basildi = null;
        if (Govde.IsMouseCaptured) Govde.ReleaseMouseCapture();
        if (_suruklenen is not { } s) return false;
        var (yeni, grup, kenet, evde) = (_birakilinca, _grup, _kenetlenen, _evde);
        (_birakilinca, _grup, _kenetlenen, _evde) = (KutuBicimi.Serbest, [], null, false);
        _iz?.Hide();
        if (grup.Count == 0 && Hiz() is { } h && Kutu.Firlat(s, h.X, h.Y, Alan.En, Alan.Boy) is { } kose) (yeni, kenet) = (kose, null);
        var komsu = kenet is null ? null : Masa.Serbestler(this).FirstOrDefault(k => k.Kimlik == kenet);
        var ad = grup.Count > 0 ? Grup : komsu is null ? "" : komsu.Grup.Length > 0 ? komsu.Grup : Guid.NewGuid().ToString("N")[..8];
        var yerler = new List<(KutuPenceresi Kutu, KutuYeri Yer)>
        {
            (this, yeni != KutuBicimi.Serbest ? new() { Bicim = yeni, Dikey = Ortasi(s) } : evde ? new() : SerbestYeri(s, ad, grup.Count > 0 ? _kayma : komsu is null ? 0 : komsu._kayma + (s.Y >= komsu._ev.Alt - 1 ? komsu.TamEkBoy : 0))),
        };
        foreach (var (k, _) in grup) if (k._suruklenen is { } ky) yerler.Add((k, k.SerbestYeri(ky, ad, k._kayma)));
        if (komsu is not null && komsu.Grup != ad) yerler.Add((komsu, komsu.SerbestYeri(komsu._ev, ad, komsu._kayma)));
        _carpacak = yeni != KutuBicimi.Serbest;
        Kaydet(yerler);
        // Yer değişmediyse ayar da değişmez, yine de eski hâline dönülür.
        foreach (var (k, _) in yerler) { k.YereBak(); k.Gorun(); }
        if (kenet is not null) Baglam.Gorunum.SesCal(SesTuru.Ac);
        return true;
    }

    private void Kaydet(IReadOnlyList<(KutuPenceresi Kutu, KutuYeri Yer)> yerler)
    {
        foreach (var (k, _) in yerler) k._suruklenen = null;
        Baglam.Ayarlar.Degistir(a => { foreach (var (k, y) in yerler) a.KutuYaz(k.Kimlik).YerYaz(y, Masa.Uygulama); });
    }

    /// <summary>Bırakmadan hemen önceki hız, saniyede. El durduktan sonra bırakıldıysa null.</summary>
    private (double X, double Y)? Hiz()
    {
        var simdi = Environment.TickCount64;
        var l = _ornekler.Where(o => simdi - o.An < 110).ToList();
        if (l.Count < 2 || simdi - l[^1].An > 60) return null;
        var sn = Math.Max(0.016, (l[^1].An - l[0].An) / 1000.0) * Ekran.Olcek;
        return ((l[^1].X - l[0].X) / sn, (l[^1].Y - l[0].Y) / sn);
    }

    private void Dokunuldu()
    {
        if (_cekildigi is not null) { GeriDon(); return; }
        if (Kutu.Sakli(Bicim) && _gecici is null)
        {
            var y = Yeri.Kopya();
            y.Bicim = Kutu.Ac(y.Bicim);
            Kaydet([(this, y)]);
        }
        else Tiklandi(_basilan);
    }

    /// <summary>Küçük, orta ve büyük boy arasında geçer. Dokunmatik yüzeyin küçük adımları birikir.</summary>
    private void Cevrildi(int delta)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && CtrlTekerlek(delta) || _simdiki == KutuIci.Uc || _basildi is not null) return;
        if (Math.Sign(delta) != Math.Sign(_tekerlek)) _tekerlek = 0;
        _tekerlek += delta;
        if (Math.Abs(_tekerlek) < Mouse.MouseWheelDeltaForOneLine) return;
        var yon = Math.Sign(_tekerlek);
        _tekerlek = 0;
        BoyYaz(Kutu.BoySec(Ayar.Boy, yon));
    }

    private void BoyYaz(int boy)
    {
        if (boy == Ayar.Boy) return;
        var (eski, grup) = (_ev, Masa.Grubu(this).Select(k => (Kutu: k, Yer: k._ev)).ToList());
        Baglam.Ayarlar.Degistir(a => a.KutuYaz(Kimlik).Boy = boy);
        // Büyüyen kutu kenetli komşusunun üstüne binmesin.
        if (grup.Count > 0) Kaydet([.. grup.Select(k => (k.Kutu, k.Kutu.SerbestYeri(Kutu.Itele(eski, _ev, k.Yer), Grup, k.Kutu._kayma)))]);
    }

    // Kendiliğinden hareketler

    public bool Cekik => _cekildigi is not null;
    /// <summary>Kutunun altında son iş ne zaman görüldü.</summary>
    public DateTime SonIs { get; private set; }
    public void Mesgul() => SonIs = DateTime.UtcNow;

    /// <summary>Fiziksel noktanın kutunun asıl yerine uzaklığı verilen paydan az mı.</summary>
    public bool Yakin(int x, int y, double pay) => _ev.Icinde((x - Ekran.CalismaAlani.Sol) / Ekran.Olcek, (y - Ekran.CalismaAlani.Ust) / Ekran.Olcek, pay);

    /// <summary>Altında çalışılırken en yakın yan kenara çekilir, yalnızca ucu kalır.</summary>
    public void Cekil()
    {
        if (Cekik || _basildi is not null || _menude || Kutu.Sakli(Bicim)) return;
        Mesgul();
        _gecici = null;
        _cekildigi = _ev.OrtaX < Alan.En / 2 ? KutuBicimi.SolSakli : KutuBicimi.SagSakli;
        YereBak();
    }

    public void GeriDon()
    {
        if (!Cekik) return;
        _cekildigi = null;
        YereBak();
    }

    /// <summary>Kısa süreliğine başka bir içerikle açılır: saklı uç şarkının adını gösterir, biten sayaç büyür.</summary>
    protected void KisaSureAc(KutuIci ic, double oran, double saniye)
    {
        if (_basildi is not null || _menude || !Gorunur) return;
        _cekildigi = null;
        _gecici = (ic, oran);
        _geciciSonu.Stop();
        _geciciSonu.Interval = TimeSpan.FromSeconds(saniye);
        _geciciSonu.Start();
        YereBak();
    }

    protected void KisaSureyiBitir()
    {
        if (_gecici is null) return;
        _geciciSonu.Stop();
        _gecici = null;
        YereBak();
    }

    // Menü

    private void MenuyuAc()
    {
        var m = new ContextMenu();
        MenuyeEkle(m);
        if (m.Items.Count > 0) m.Items.Add(new Separator());
        var boy = Alt(m, Dil.C("Boyu"));
        foreach (var (n, ad) in ((int, string)[])[(0, Dil.C("Küçük")), (1, Dil.C("Orta")), (2, Dil.C("Büyük"))]) Isaretli(boy, ad, Ayar.Boy == n, () => BoyYaz(n));
        var saydam = Alt(m, Dil.C("Görünürlüğü"));
        foreach (var n in Saydamliklar) Isaretli(saydam, n == 100 ? Dil.C("Tam") : Dil.B($"%{n}, üstüne gelince tam"), Ayar.Saydamlik == n, () => Baglam.Ayarlar.Degistir(a => a.KutuYaz(Kimlik).Saydamlik = n));
        if (Masa.Grubu(this).Count > 0) DockEkleri.Ekle(m, Dil.C("Kenetlenmeyi çöz"), Coz);
        if (Masa.Uygulama is { } u && Ayar.Uygulamalar.ContainsKey(u)) DockEkleri.Ekle(m, Dil.B($"{u} için ayrılan yeri unut"), () => Baglam.Ayarlar.Degistir(a => a.KutuYaz(Kimlik).Uygulamalar.Remove(u)));
        m.Items.Add(new Separator());
        KutuMenusu.Secenekler(m, Baglam);
        DockEkleri.Ekle(m, Dil.C("Sabitlemeyi kaldır"), Kapat);
        (m.PlacementTarget, m.Placement) = (Govde, PlacementMode.MousePoint);
        m.Closed += (_, _) => _menude = false;
        m.IsOpen = _menude = true;
    }

    /// <summary>Kenetli kutudan ayrılır ve biraz uzaklaşır ki ayrıldığı belli olsun.</summary>
    private void Coz()
    {
        var yer = Sigdir(_ev with { X = _ev.X + 20, Y = _ev.Y + 20 });
        Kaydet([(this, SerbestYeri(yer, ""))]);
    }

    private static MenuItem Alt(ItemsControl m, string ad) { var o = new MenuItem { Header = ad }; m.Items.Add(o); return o; }
    protected static void Isaretli(ItemsControl m, string ad, bool secili, Action yap) => KutuMenusu.Isaretli(m, ad, secili, yap);

    // Ortak parçalar

    protected static void Adla(Button d, string ad) { d.ToolTip = ad; AutomationProperties.SetName(d, ad); }

    protected Button Dugme(string simge, string ad, Action yap, double boy, double en = 32)
    {
        var d = new Button { Style = (Style)FindResource("SimgeDugmesi"), Width = en, Height = en, Content = new TextBlock { Text = simge, Style = (Style)FindResource("Simge"), FontSize = boy } };
        SimgeOrtala.Yap((TextBlock)d.Content, dolu: false);
        Adla(d, ad);
        d.Click += (_, _) => yap();
        return d;
    }

    protected static DoubleAnimation Solma(double hedef, int ms = 160) => new(hedef, AnimasyonMotoru.HareketAzalt ? TimeSpan.Zero : TimeSpan.FromMilliseconds(ms));

    /// <summary>Tıklanan parçadan yukarı doğru etiketi aranan türde olan ilk öğe.</summary>
    protected static T? Etiket<T>(DependencyObject? o) where T : class
    {
        for (; o is Visual; o = VisualTreeHelper.GetParent(o)) if (o is FrameworkElement { Tag: T t }) return t;
        return null;
    }
}

/// <summary>Kutuların sağ tık menüsünde ve adanın menüsünde ortak olan seçenekler.</summary>
internal static class KutuMenusu
{
    public static void Secenekler(ItemsControl m, Baglam b)
    {
        Sabitlenenler(m, b);
        Isaretli(m, Dil.C("Her uygulamada ayrı yer"), b.ModulAcik(KutuMasasi.UygulamaBayragi), () => b.ModulCevir(KutuMasasi.UygulamaBayragi));
        Isaretli(m, Dil.C("Altında çalışırken kenara çekil"), b.ModulAcik(KutuMasasi.CekilBayragi), () => b.ModulCevir(KutuMasasi.CekilBayragi));
    }

    public static void Sabitlenenler(ItemsControl m, Baglam b)
    {
        var alt = new MenuItem { Header = Dil.C("Ekrana sabitle") };
        foreach (var (_, modul, ad) in KutuMasasi.Turler) Isaretli(alt, ad, b.ModulAcik(modul), () => b.KutuCevir(modul));
        m.Items.Add(alt);
    }

    public static void Isaretli(ItemsControl m, string ad, bool secili, Action yap)
    {
        var o = DockEkleri.Ekle(m, ad, yap);
        if (secili) o.Icon = new TextBlock { Text = "\uE73E", Style = Yan.Arayuz.Kaynak<Style>("Simge"), FontSize = 12 };
    }
}
