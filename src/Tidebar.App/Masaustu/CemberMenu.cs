using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Kısayolu basılı tutunca farenin çevresinde açılır, bırakınca imlecin yönündeki dilim çalışır. Kısa basışta açık kalır ve tıklanır.</summary>
internal sealed class CemberModulu(Baglam baglam) : IModul
{
    private GenelKisayol? _kisayol;
    private CemberMenu? _pencere;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        _kisayol = new GenelKisayol(baglam, "cember", () => Ac(basili: true));
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("cember", Dil.C("Çember menü"), "\uEA3A", () => Ac(basili: false)), new("cember-duzenle", Dil.C("Çember menüyü düzenle"), "\uE70F", () => CemberPenceresi.Ac(baglam))]);
    }

    public void Durdur()
    {
        baglam.KomutKaynaklari.Remove(_komutlar!);
        _kisayol?.Dispose();
        _pencere?.Close();
    }

    private void Ac(bool basili)
    {
        if (_pencere is not null) { _pencere.Close(); return; }
        _pencere = new CemberMenu(baglam, basili ? (int)Kisayol.Al(baglam.Ayarlar.Simdiki.Kisayollar, "cember").Tus : 0);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Goster();
    }
}

/// <param name="Yap">null ise dilim boştur veya aracı kapalıdır.</param>
internal sealed record CemberOgesi(string Ad, string Simge, string? Yol, Action? Yap)
{
    public static CemberOgesi Bul(Baglam b, string kimlik)
    {
        if (kimlik.StartsWith(Cember.Uygulama, StringComparison.Ordinal))
        {
            var yol = kimlik[Cember.Uygulama.Length..];
            var ad = b.Uygulamalar.Uygulamalar.FirstOrDefault(u => u.Yol == yol)?.Ad ?? System.IO.Path.GetFileNameWithoutExtension(yol);
            return new(ad, "\uE74C", yol, () => { if (!UygulamaDeposu.Ac("explorer.exe", $"\"{yol}\"")) b.AdadaGoster(Dil.B($"{ad} açılamadı")); });
        }
        if (b.Komutlar.FirstOrDefault(k => k.Kimlik == kimlik) is { } k) return new(k.Ad, k.Simge, null, k.Yap);
        return new(kimlik.Length == 0 ? Dil.C("Boş, düzenlemek için seç") : Dil.C("Bu araç kapalı, başkasını seç"), "\uE710", null, null);
    }
}

internal sealed class CemberMenu : KatmanPenceresi
{
    private const double Yaricap = 134, Bosluk = 48, SimgeUzakligi = 92, Pay = 26, Kipirti = 8;
    private const int SolTus = 1, SagTus = 2, Esc = 0x1B, KisaBasis = 250;
    private readonly Baglam _baglam;
    private readonly int _tus;
    private readonly (int X, int Y) _merkez, _basladi;
    private readonly long _an = Environment.TickCount64;
    private readonly IReadOnlyList<CemberOgesi> _ogeler;
    private readonly Path[] _dilimler = new Path[Cember.Adet];
    private readonly FrameworkElement[] _simgeler = new FrameworkElement[Cember.Adet];
    private readonly TextBlock _ad = Uzun("", 12);
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(15) };
    private readonly Yay _acilma = new(0.7, sertlik: 520, sonum: 34, esik: 0.003) { Hedef = 1 };
    private readonly ScaleTransform _buyume = new(1, 1);
    private bool _basili, _tiklaniyor = true, _kapandi;
    private int _secili = -1;

    /// <param name="tus">Basılı tutulan kısayolun tuşu. Komutla açıldıysa 0.</param>
    public CemberMenu(Baglam baglam, int tus) : this(baglam, tus, Pencere.Imlec()) { }

    private CemberMenu(Baglam baglam, int tus, (int X, int Y) n) : base(EkranBul(n), baglam.Gorunum)
    {
        (_baglam, _tus, _basili, _basladi) = (baglam, tus, tus != 0, n);
        // Ekranın kenarında çember içeri kayar, taşmaz.
        var (c, r) = (Ekran.CalismaAlani, (int)((Yaricap + 6) * Ekran.Olcek));
        _merkez = (Math.Clamp(n.X, c.Sol + r, Math.Max(c.Sol + r, c.Sag - r)), Math.Clamp(n.Y, c.Ust + r, Math.Max(c.Ust + r, c.Alt - r)));
        Title = Dil.C("Tidebar çember menü");
        AutomationProperties.SetName(this, Title);
        _ogeler = [.. Cember.Al(baglam.Ayarlar.Simdiki.Cember).Select(k => CemberOgesi.Bul(baglam, k))];
        var tuval = new Canvas { Background = Brushes.Transparent, Width = 2 * Yaricap, Height = 2 * Yaricap, RenderTransform = _buyume, RenderTransformOrigin = new Point(0.5, 0.5) };
        for (var i = 0; i < Cember.Adet; i++)
        {
            var d = _dilimler[i] = new Path { Data = Dilim(i), Fill = Brushes.Transparent, IsHitTestVisible = false };
            tuval.Children.Add(d);
        }
        for (var i = 0; i < Cember.Adet; i++)
        {
            var o = _ogeler[i];
            var im = new TextBlock { Text = o.Simge, FontSize = 22, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = o.Yap is null ? 0.4 : 1 };
            im.SetResourceReference(StyleProperty, "Simge");
            var kutu = new Grid { Width = 40, Height = 40, IsHitTestVisible = false, Children = { im } };
            AutomationProperties.SetName(kutu, o.Ad);
            var aci = i * 2 * Math.PI / Cember.Adet;
            Canvas.SetLeft(kutu, Yaricap + SimgeUzakligi * Math.Sin(aci) - 20);
            Canvas.SetTop(kutu, Yaricap - SimgeUzakligi * Math.Cos(aci) - 20);
            tuval.Children.Add(kutu);
            _simgeler[i] = kutu;
        }
        _ad.TextAlignment = TextAlignment.Center;
        (_ad.MaxHeight, _ad.TextTrimming, _ad.VerticalAlignment, _ad.Margin) = (66, TextTrimming.CharacterEllipsis, VerticalAlignment.Center, new Thickness(0));
        AutomationProperties.SetLiveSetting(_ad, AutomationLiveSetting.Polite);
        var orta = new Grid { Width = 2 * Bosluk - 12, Height = 2 * Bosluk - 12, IsHitTestVisible = false, Children = { _ad } };
        Canvas.SetLeft(orta, Yaricap - Bosluk + 6);
        Canvas.SetTop(orta, Yaricap - Bosluk + 6);
        tuval.Children.Add(orta);
        Govde.Child = tuval;
        _tik.Tick += (_, _) => Bak();
        Yaz();
        // Köşe yuvarlaklığı azaltılmış temada da çember kalır.
        SekilAyarla(Pay, Pay, 2 * Yaricap, 2 * Yaricap, Yaricap / Math.Max(0.01, Palet.Tek.Tema.Kose));
    }

    protected override string Parca => "menu";
    private protected override (double, double, double) Derinlik => PanelDerinligi;

    protected override Dikdortgen Yer
    {
        get
        {
            var r = (int)Math.Ceiling((Yaricap + Pay) * Ekran.Olcek);
            return new Dikdortgen(_merkez.X - r, _merkez.Y - r, _merkez.X + r, _merkez.Y + r);
        }
    }

    private static Ekran EkranBul((int X, int Y) n) =>
        Ekran.Hepsi().FirstOrDefault(e => n.X >= e.Alan.Sol && n.X < e.Alan.Sag && n.Y >= e.Alan.Ust && n.Y < e.Alan.Alt) ?? Ekran.Hepsi().First(e => e.Ana);

    public void Goster()
    {
        Show();
        _tik.Start();
        _ = IkonlariGetir();
        if (AnimasyonMotoru.HareketAzalt) return;
        _buyume.ScaleX = _buyume.ScaleY = _acilma.Deger;
        AnimasyonMotoru.Baslat(Kare, "cember");
    }

    protected override void OnClosed(EventArgs e) { _kapandi = true; _tik.Stop(); base.OnClosed(e); }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _acilma.Ilerle(saniye);
        _buyume.ScaleX = _buyume.ScaleY = _acilma.Deger;
        return !_acilma.Durdu;
    }

    private async Task IkonlariGetir()
    {
        var yollar = _ogeler.Select(o => o.Yol).ToList();
        if (yollar.TrueForAll(y => y is null)) return;
        var gelen = await IkonDeposu.KabukIsi(() => yollar.Select(y => y is null ? null : IkonDeposu.Kucuk(y, 64)).ToList());
        for (var i = 0; i < gelen.Count; i++)
        {
            if (gelen[i] is not { } k) continue;
            var g = (Grid)_simgeler[i];
            g.Children.Clear();
            var r = new Image { Source = k, Width = 30, Height = 30 };
            RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.HighQuality);
            g.Children.Add(r);
        }
    }

    // Pencere odağı almaz ki yazılan yer kaybolmasın; tuşlar bu yüzden yalnızca menü açıkken yoklanır.
    private void Bak()
    {
        var n = Pencere.Imlec();
        if (Native.Masaustu.TusBasili(Esc)) { Close(); return; }
        var o = Ekran.Olcek;
        var (x, y) = ((n.X - _merkez.X) / o, (n.Y - _merkez.Y) / o);
        var kipirdadi = Math.Abs(n.X - _basladi.X) + Math.Abs(n.Y - _basladi.Y) > Kipirti * o;
        var disarida = x * x + y * y > Yaricap * Yaricap;
        // Basılıyken uzağa savurmak da seçimdir. Açık kalan menüde ise imlecin altındaki dilim geçerlidir.
        var yeni = _basili ? (kipirdadi ? Cember.Dilim(x, y, Bosluk) : -1) : disarida ? -1 : Cember.Dilim(x, y, Bosluk);
        if (yeni != _secili) { _secili = yeni; Yaz(); }
        if (_basili)
        {
            if (Native.Masaustu.TusBasili(_tus)) return;
            if (_secili >= 0) { Calistir(_secili); return; }
            if (kipirdadi || Environment.TickCount64 - _an > KisaBasis) { Close(); return; }
            _basili = false;
            Yaz();
        }
        // Menüyü açan tıklama seçim sayılmaz: önce düğmenin bırakıldığı görülür.
        var basili = Native.Masaustu.TusBasili(SolTus) || Native.Masaustu.TusBasili(SagTus);
        if (_tiklaniyor) { _tiklaniyor = basili; return; }
        if (basili && disarida) Close();
    }

    protected override void OnPreviewMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (!_basili) CaptureMouse();
    }

    protected override void OnPreviewMouseLeftButtonUp(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (_basili) return;
        // Yoklamadan bu yana imleç oynamış olabilir.
        Bak();
        if (_kapandi) return;
        if (_secili >= 0) { Calistir(_secili); return; }
        Close();
        CemberPenceresi.Ac(_baglam);
    }

    private void Calistir(int i)
    {
        var (b, yap) = (_baglam, _ogeler[i].Yap);
        // Ekran görüntüsünde menü çıkmasın diye önce silinmesi beklenir.
        var son = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        son.Tick += (_, _) => { son.Stop(); if (yap is null) CemberPenceresi.Ac(b); else yap(); };
        Close();
        son.Start();
    }

    private void Yaz()
    {
        for (var i = 0; i < Cember.Adet; i++)
        {
            if (i == _secili) _dilimler[i].SetResourceReference(Shape.FillProperty, "Vurgu"); else _dilimler[i].Fill = Brushes.Transparent;
            if (((Grid)_simgeler[i]).Children[0] is TextBlock t) t.SetResourceReference(TextBlock.ForegroundProperty, i == _secili ? "VurguUstu" : "Metin");
        }
        _ad.Text = _secili >= 0 ? _ogeler[_secili].Ad : _basili ? Dil.C("Yöne götür, bırak") : Dil.C("Düzenle");
    }

    private static Geometry Dilim(int i)
    {
        const double Aralik = 0.03, Ic = Bosluk + 4, Dis = Yaricap - 5;
        var (bas, son) = ((i - 0.5) * 2 * Math.PI / Cember.Adet + Aralik, (i + 0.5) * 2 * Math.PI / Cember.Adet - Aralik);
        static Point N(double r, double a) => new(Yaricap + r * Math.Sin(a), Yaricap - r * Math.Cos(a));
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(N(Ic, bas), true, true);
            c.LineTo(N(Dis, bas), true, true);
            c.ArcTo(N(Dis, son), new Size(Dis, Dis), 0, false, SweepDirection.Clockwise, true, true);
            c.LineTo(N(Ic, son), true, true);
            c.ArcTo(N(Ic, bas), new Size(Ic, Ic), 0, false, SweepDirection.Counterclockwise, true, true);
        }
        g.Freeze();
        return g;
    }
}

/// <summary>Çemberin sekiz dilimine araç veya uygulama seçtirir.</summary>
internal sealed class CemberPenceresi : AracPenceresi
{
    private static readonly string[] Fazla = ["tema:", "modul:", "dockprofil:", "cember"];
    private readonly Baglam _b;

    public static void Ac(Baglam b) => Goster(() => new CemberPenceresi(b));

    private CemberPenceresi(Baglam b) : base(Dil.C("Tidebar çember menüyü düzenle"), 520, 620)
    {
        _b = b;
        b.Uygulamalar.Degisti += Yaz;
        Closed += (_, _) => b.Uygulamalar.Degisti -= Yaz;
        Yaz();
    }

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Çember menü"), 20, kalin: true));
        var tus = Kisayol.Al(_b.Ayarlar.Simdiki.Kisayollar, "cember").Gorunen;
        Liste.Children.Add(Uzun(Dil.B($"{tus} tuşlarını basılı tut, fareyi istediğin yöne götür ve bırak. Kısa basarsan açık kalır, tıklayarak seçersin."), soluk: true));
        List<(string Kimlik, string Ad)> secenek = [("", Dil.C("Boş")),
            .. _b.Komutlar.Where(k => !Array.Exists(Fazla, f => k.Kimlik.StartsWith(f, StringComparison.Ordinal))).Select(k => (k.Kimlik, k.Ad)),
            .. _b.Uygulamalar.Uygulamalar.Select(u => (Cember.Uygulama + u.Yol, Dil.B($"Uygulama: {u.Ad}")))];
        string[] yonler = [Dil.C("Üst"), Dil.C("Sağ üst"), Dil.C("Sağ"), Dil.C("Sağ alt"), Dil.C("Alt"), Dil.C("Sol alt"), Dil.C("Sol"), Dil.C("Sol üst")];
        var simdiki = Cember.Al(_b.Ayarlar.Simdiki.Cember);
        for (var i = 0; i < Cember.Adet; i++)
        {
            var n = i;
            // Modülü kapalı olduğu için listede olmayan seçim kaybolmasın.
            if (secenek.TrueForAll(s => s.Kimlik != simdiki[n])) secenek.Add((simdiki[n], simdiki[n].StartsWith(Cember.Uygulama, StringComparison.Ordinal) ? CemberOgesi.Bul(_b, simdiki[n]).Ad : Dil.B($"Kapalı: {_b.Moduller?.Tanimlar.FirstOrDefault(t => t.Kimlik == simdiki[n])?.Ad ?? simdiki[n]}")));
            var l = secenek.ToList();
            var c = Secim(l.Select(s => s.Ad), yonler[i], 320);
            c.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
            (c.Margin, c.SelectedIndex) = (new Thickness(0), l.FindIndex(s => s.Kimlik == simdiki[n]));
            c.SelectionChanged += (_, _) =>
            {
                if (c.SelectedIndex < 0) return;
                var yeni = l[c.SelectedIndex].Kimlik;
                _b.Ayarlar.Degistir(a => a.Cember = [.. Cember.Al(a.Cember).Select((k, x) => x == n ? yeni : k)]);
            };
            DockPanel.SetDock(c, Dock.Right);
            var ad = Yazi(yonler[i]);
            ad.VerticalAlignment = VerticalAlignment.Center;
            Liste.Children.Add(new DockPanel { Margin = new Thickness(0, 0, 0, 8), Children = { c, ad } });
        }
        Liste.Children.Add(Sarmal(Dugme(Dil.C("Hazır takıma dön"), () => { _b.Ayarlar.Degistir(a => a.Cember = []); Yaz(); }), Dugme(Dil.C("Tuşları değiştir"), () => _b.AyarBolumuAc("kisayol"))));
    }
}
