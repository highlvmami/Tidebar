using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Masaustu;

/// <summary>İmleç sol üst köşede kısa bir an durunca açılan araç menüsü. Kapalıyken penceresi yoktur.</summary>
internal sealed class AracMenusuModulu(Baglam baglam) : IModul
{
    /// <summary>Tam ekran pencerelerde "Dosya" menüsü de köşeye yakındır; alan bu yüzden dardır.</summary>
    private const double Kose = 8;
    private readonly DispatcherTimer _bekle = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private AracMenusu? _pencere;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;
    /// <summary>Menü kapandıktan sonra imleç köşeden bir kez çıkmadan yeniden açılmaz.</summary>
    private bool _kurulu = true;

    public void Baslat()
    {
        _bekle.Tick += Bekledi;
        ImlecNabzi.Kipirdadi += Bak;
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("araclar", Dil.C("Araç menüsü"), "\uE90F", () => Ac(Ekran.Hepsi().First(e => e.Ana), odakla: true))]);
    }

    public void Durdur()
    {
        _bekle.Stop();
        _bekle.Tick -= Bekledi;
        ImlecNabzi.Kipirdadi -= Bak;
        baglam.KomutKaynaklari.Remove(_komutlar!);
        _pencere?.Close();
    }

    private void Bak((int X, int Y) n)
    {
        if (Bul(n) is null) { _bekle.Stop(); _kurulu = true; }
        else if (_kurulu && !_bekle.IsEnabled) _bekle.Start();
    }

    private void Bekledi(object? s, EventArgs e)
    {
        _bekle.Stop();
        if (!_kurulu || Bul(Pencere.Imlec()) is not { } ekran) return;
        _kurulu = false;
        Ac(ekran, odakla: false);
    }

    private void Ac(Ekran ekran, bool odakla)
    {
        if (_pencere is null)
        {
            _pencere = new AracMenusu(ekran, baglam);
            _pencere.Closed += (_, _) => _pencere = null;
            _pencere.Show();
        }
        _pencere.Ac(odakla);
    }

    private Ekran? Bul((int X, int Y) n)
    {
        if (Native.Masaustu.TusBasili(1) || Native.Masaustu.TusBasili(2)) return null;
        // Kullanıcı bu köşeye kendi komutunu koyduysa o çalışır.
        if (baglam.Ayarlar.Simdiki is var a && a.Moduller.GetValueOrDefault("kose") && a.Koseler.ElementAtOrDefault(0) is { Length: > 0 }) return null;
        return Ekran.Hepsi().FirstOrDefault(e => n.X >= e.Alan.Sol && n.X < e.Alan.Sol + Kose * e.Olcek && n.Y >= e.Alan.Ust && n.Y < e.Alan.Ust + Kose * e.Olcek && e.Tutamac != baglam.Izleyici.TamEkran);
    }
}

/// <summary>Köşeden kayarak gelen, bölümlere ayrılmış araç düğmeleri.</summary>
internal sealed class AracMenusu : KatmanPenceresi
{
    /// <param name="Modul">Aracın çalışması için açık olması gereken modül.</param>
    private sealed record Arac(string Komut, string Ad, string Simge, string? Modul = null);

    // Gövde ekranın dışına taşar, yalnızca iç köşesi görünür.
    private const double Tasma = 30, Kenar = 14, DugmeEni = 70, DugmeBoyu = 62, BaslikBoyu = 22, Bosluk = 8, Pay = 24;
    private const int Sutun = 6, Satir = 3, EnCokDisarida = 3;
    private const double En = Kenar * 2 + DugmeEni * Sutun, Boy = Kenar * 2 + (BaslikBoyu + DugmeBoyu) * Satir + Bosluk * (Satir - 1);
    private readonly Baglam _baglam;
    private readonly Yay _acik = new(0, sertlik: 340, sonum: 32, esik: 0.003);
    private readonly Func<double, bool> _kare;
    private readonly DispatcherTimer _uzak = new() { Interval = TimeSpan.FromMilliseconds(150) };
    private int _disarida;
    private bool _kapandi, _tut;

    public AracMenusu(Ekran ekran, Baglam baglam) : base(ekran, baglam.Gorunum)
    {
        (_baglam, _kare) = (baglam, Kare);
        Title = Dil.C("Tidebar araç menüsü");
        AutomationProperties.SetName(this, Title);
        var izgara = new Grid { Width = DugmeEni * Sutun, Margin = new Thickness(Tasma + Kenar, Tasma + Kenar, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        for (var i = 0; i < Sutun; i++) izgara.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < Satir; i++) izgara.RowDefinitions.Add(new RowDefinition { Height = new GridLength(BaslikBoyu + DugmeBoyu + (i < Satir - 1 ? Bosluk : 0)) });
        Bolum(0, 0, Dil.C("Ekran"),
            new("goruntu", Dil.C("Görüntü al"), "\uE722", "ekran-goruntu"), new("kayit", Dil.C("Kaydet"), "\uE714", "ekran-kayit"),
            new("ocr", Dil.C("Yazıyı al"), "\uE8D2", "ekran-ocr"), new("renk", Dil.C("Renk seç"), "\uEF3C", "ekran-renk"), new("cetvel", Dil.C("Cetvel"), "\uED5E"));
        Bolum(1, 0, Dil.C("Bakım"),
            new("kasma", Dil.C("Ne yoruyor?"), "\uE9D9"), new("disk", Dil.C("Temizlik"), "\uE74D"), new("programlar", Dil.C("Güncelleme"), "\uE777"));
        Bolum(1, 3, Dil.C("Gizlilik"),
            new("panik", Dil.C("Panik"), "\uE7BA", "panik"), new("sekme:kamera", Dil.C("Ayna"), "\uE960", "kamera"), new("baglantilar", Dil.C("Bağlantılar"), "\uE774"));
        Bolum(2, 0, Dil.C("Geliştirici"),
            new("sunucular", Dil.C("Sunucular"), "\uE968"), new("kod-parcaciklari", Dil.C("Kodlar"), "\uE8C8", "sol-kod"), new("github-panel", "GitHub", "\uE943", "sol-proje"));
        Govde.Child = izgara;
        Govde.ClipToBounds = true;
        _uzak.Tick += (_, _) => UzaklikBak();
        Deactivated += (_, _) => { if (!_tut) Kapan(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Kapan(); } };
        Yerles();

        void Bolum(int satir, int sutun, string ad, params Arac[] araclar)
        {
            var baslik = Yan.Arayuz.Yazi(ad, 11.5, soluk: true, kalin: true);
            baslik.Margin = new Thickness(8, 0, 0, 0);
            var sira = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var a in araclar) sira.Children.Add(Dugme(a));
            var b = new StackPanel { Children = { new Border { Height = BaslikBoyu, Child = baslik }, sira } };
            Grid.SetRow(b, satir);
            Grid.SetColumn(b, sutun);
            Grid.SetColumnSpan(b, Sutun - sutun);
            izgara.Children.Add(b);
        }
    }

    protected override string Parca => "menu";
    protected override bool Odaklanir => true;
    private protected override (double, double, double) Derinlik => PanelDerinligi;

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, c) = (Ekran.Olcek, Ekran.CalismaAlani);
            return new Dikdortgen(c.Sol, c.Ust, c.Sol + (int)Math.Ceiling((En + Pay) * o), c.Ust + (int)Math.Ceiling((Boy + Pay) * o));
        }
    }

    private Button Dugme(Arac a)
    {
        var kapali = Kapali(a) is not null;
        var simge = new TextBlock { Text = a.Simge, FontSize = 19, HorizontalAlignment = HorizontalAlignment.Center };
        simge.SetResourceReference(StyleProperty, "Simge");
        var ad = Yan.Arayuz.Yazi(a.Ad, 11);
        (ad.HorizontalAlignment, ad.TextTrimming, ad.Margin) = (HorizontalAlignment.Center, TextTrimming.CharacterEllipsis, new Thickness(0, 6, 0, 0));
        // Araç açık değilse soluk durur, basınca açmayı sorar.
        var d = new Button { Content = new StackPanel { Children = { simge, ad }, Opacity = kapali ? 0.5 : 1 }, Style = (Style)FindResource("SimgeDugmesi"), Width = DugmeEni, Height = DugmeBoyu };
        var uzun = _baglam.Komutlar.FirstOrDefault(k => k.Kimlik == a.Komut)?.Ad ?? a.Ad;
        d.ToolTip = kapali ? Dil.B($"{uzun} (kapalı)") : uzun;
        AutomationProperties.SetName(d, uzun);
        d.Click += (_, _) => Calistir(a);
        return d;
    }

    private ModulTanimi? Kapali(Arac a) =>
        a.Modul is { } k && _baglam.Moduller is { } m && m.Tanimlar.FirstOrDefault(t => t.Kimlik == k) is { } t && !m.AcikMi(t) ? t : null;

    private void Calistir(Arac a)
    {
        if (Kapali(a) is { } t)
        {
            _tut = true;
            var ac = MessageBox.Show(this, Dil.B($"{t.Ad} kapalı. Açılsın mı?") + "\n\n" + t.Aciklama, "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
            _tut = false;
            if (!ac) return;
            _baglam.Moduller!.AcKapat(t, true);
        }
        var b = _baglam;
        // Menü ekrandan silinmeden alınan görüntüde menü de çıkardı.
        var son = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        son.Tick += (_, _) => { son.Stop(); if (!b.KomutCalistir(a.Komut)) b.AdadaGoster(Dil.C("Bu araç yan panelde durur, önce yan paneli aç")); };
        Closed += (_, _) => son.Start();
        Close();
    }

    protected override void OnClosed(EventArgs e) { _kapandi = true; _uzak.Stop(); base.OnClosed(e); }

    /// <param name="odakla">Komutla açılınca klavyeyle gezilir; imleçle açılınca yazılan yerden odak alınmaz.</param>
    public void Ac(bool odakla)
    {
        if (odakla) { Activate(); MoveFocus(new TraversalRequest(FocusNavigationDirection.First)); }
        else { _disarida = 0; _uzak.Start(); }
        Git(1);
    }

    private void Kapan() { _uzak.Stop(); Git(0); }

    private void UzaklikBak()
    {
        if (IsActive) { _uzak.Stop(); return; }
        var ((x, y), r) = (Pencere.Imlec(), Yer);
        // Üst ve sol kenarda pencerenin dışı yoktur, imleç yalnızca sağdan ve alttan çıkar.
        _disarida = _tut || x >= r.Sol && x < r.Sag && y >= r.Ust && y < r.Alt ? 0 : _disarida + 1;
        if (_disarida >= EnCokDisarida) Kapan();
    }

    private void Git(double hedef)
    {
        if (_kapandi || _acik.Hedef == hedef) return;
        _acik.Hedef = hedef;
        if (!AnimasyonMotoru.HareketAzalt) { AnimasyonMotoru.Baslat(_kare, "arac-menusu"); return; }
        _acik.Atla(hedef);
        Yerles();
        if (hedef == 0) Close();
    }

    private bool Kare(double saniye)
    {
        if (_kapandi) return false;
        _acik.Ilerle(saniye);
        Yerles();
        if (_acik.Durdu && _acik.Hedef == 0) Dispatcher.InvokeAsync(() => { if (!_kapandi && _acik is { Durdu: true, Hedef: 0 }) Close(); });
        return !_acik.Durdu;
    }

    private void Yerles()
    {
        var a = Math.Clamp(_acik.Deger, 0, 1.04);
        Govde.Opacity = Math.Clamp(a * 1.6, 0, 1);
        SekilAyarla(-Tasma - 40 * (1 - a), -Tasma - Boy * (1 - a), En + Tasma, Boy + Tasma, 24);
    }
}
