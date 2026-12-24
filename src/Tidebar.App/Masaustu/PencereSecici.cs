using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Kendi kısayoluyla açılan canlı pencere seçici. Alt+Tab'a dokunmaz.</summary>
internal sealed class PencereSeciciModulu(Baglam baglam) : IModul
{
    private GenelKisayol? _kisayol;
    private PencereSecici? _pencere;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        _kisayol = new GenelKisayol(baglam, "pencereler", AcKapat);
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("pencere-sec", Dil.C("Canlı pencere seçici"), "\uE7C4", AcKapat)]);
    }

    public void Durdur()
    {
        baglam.KomutKaynaklari.Remove(_komutlar!);
        _kisayol?.Dispose();
        _pencere?.Close();
    }

    private void AcKapat()
    {
        if (_pencere is not null) { _pencere.Close(); return; }
        var l = IzgaraModulu.Pencereler(baglam);
        if (l.Count == 0) { baglam.AdadaGoster(Dil.C("Açık pencere yok")); return; }
        _pencere = new PencereSecici(IzgaraModulu.EkranBul(l[0].Tutamac), l);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Show();
        _pencere.Activate();
    }
}

internal sealed class PencereSecici : Window
{
    private const int EnFazla = 24;
    private const double Ara = 14, Ust = 30, Pay = 22, KutuBoyu = 34;
    private readonly Ekran _ekran;
    private readonly List<AcikPencere> _hepsi;
    private readonly Canvas _tuval = new();
    private readonly TextBox _ara;
    private readonly List<Onizleme> _onizlemeler = [];
    private readonly List<Border> _kutular = [];
    private List<AcikPencere> _gorunen = [];
    private int _secili, _sutun = 1;
    private bool _kapaniyor;

    public PencereSecici(Ekran ekran, List<AcikPencere> pencereler)
    {
        (_ekran, _hepsi) = (ekran, pencereler);
        // DWM canlı görüntüyü saydam pencereye çizmez; bu yüzden pencere doludur.
        (WindowStyle, ResizeMode, ShowInTaskbar, Topmost, WindowStartupLocation) = (WindowStyle.None, ResizeMode.NoResize, false, true, WindowStartupLocation.Manual);
        Title = Dil.C("Tidebar pencere seçici");
        SetResourceReference(BackgroundProperty, "Zemin");
        SetResourceReference(ForegroundProperty, "Metin");
        SetBinding(FontFamilyProperty, new System.Windows.Data.Binding(nameof(Palet.Yazi)) { Source = Palet.Tek });
        var a = ekran.CalismaAlani;
        (Width, Height) = (a.Genislik / ekran.Olcek * 0.86, a.Yukseklik / ekran.Olcek * 0.84);
        _ara = Kutu(Dil.C("Pencere ara"));
        (_ara.Width, _ara.Margin) = (320, default);
        _ara.TextChanged += (_, _) => { _secili = 0; Yaz(); };
        var ipucu = Yazi(Dil.C("Oklarla gez, Enter ile aç, Delete ile kapat"), 12, soluk: true);
        ipucu.Margin = new Thickness(14, 0, 0, 0);
        var ust = Yatay(Ipuclu(_ara, Dil.C("Pencere ara")), ipucu);
        Canvas.SetLeft(ust, Pay);
        Canvas.SetTop(ust, Pay - 6);
        Content = new Grid { Children = { _tuval, new Canvas { Children = { ust } } } };
        PreviewKeyDown += Tus;
        Deactivated += (_, _) => Kapan();
        Loaded += (_, _) => { _secili = Math.Min(1, _hepsi.Count - 1); Yaz(); _ara.Focus(); };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var p = new WindowInteropHelper(this).Handle;
        Pencere.YuvarlakKose(p);
        var (a, o) = (_ekran.CalismaAlani, _ekran.Olcek);
        var (en, boy) = ((int)(Width * o), (int)(Height * o));
        Pencere.EnUsteYerlestir(p, a.Sol + (a.Genislik - en) / 2, a.Ust + (a.Yukseklik - boy) / 2, en, boy);
    }

    protected override void OnClosed(EventArgs e)
    {
        _kapaniyor = true;
        Birak();
        base.OnClosed(e);
    }

    private void Kapan() { if (!_kapaniyor) { _kapaniyor = true; Close(); } }
    private void Birak() { foreach (var g in _onizlemeler) g.Dispose(); _onizlemeler.Clear(); }

    private void Yaz()
    {
        Birak();
        _kutular.Clear();
        _tuval.Children.Clear();
        var ara = _ara.Text.Trim();
        _gorunen = [.. _hepsi.Where(p => ara.Length == 0 || p.Baslik.Contains(ara, StringComparison.CurrentCultureIgnoreCase)).Take(EnFazla)];
        if (_gorunen.Count == 0)
        {
            var bos = Yazi(Dil.C("Bu adla açık pencere yok"), 14, soluk: true);
            Canvas.SetLeft(bos, Pay);
            Canvas.SetTop(bos, Pay + KutuBoyu + 24);
            _tuval.Children.Add(bos);
            return;
        }
        _secili = Math.Clamp(_secili, 0, _gorunen.Count - 1);
        var (en, boy) = (Width - 2 * Pay, Height - 2 * Pay - KutuBoyu - 10);
        _sutun = PencereIsleri.Sutun(_gorunen.Count, en, boy);
        var satir = (_gorunen.Count + _sutun - 1) / _sutun;
        var (ke, kb) = (Math.Min((en - (_sutun - 1) * Ara) / _sutun, 560), Math.Min((boy - (satir - 1) * Ara) / satir, 380));
        var (sol, ust) = ((Width - _sutun * ke - (_sutun - 1) * Ara) / 2, Pay + KutuBoyu + 10 + (boy - satir * kb - (satir - 1) * Ara) / 2);
        var tutamac = new WindowInteropHelper(this).Handle;
        for (var i = 0; i < _gorunen.Count; i++)
        {
            var (p, n) = (_gorunen[i], i);
            var (x, y) = (sol + i % _sutun * (ke + Ara), ust + i / _sutun * (kb + Ara));
            var ad = new DockPanel { Height = Ust, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10, 0, 10, 0) };
            var ikon = new Image { Source = IkonDeposu.Al(p.Yol), Width = 18, Height = 18, Margin = new Thickness(0, 0, 8, 0) };
            ad.Children.Add(ikon);
            ad.Children.Add(Yazi(p.Baslik, 12.5));
            var k = new Border { Width = ke, Height = kb, Kose = 12, BorderThickness = new Thickness(2.5), Cursor = Cursors.Hand, Child = ad, Background = Palet.OrtuFircasi(18) };
            AutomationProperties.SetName(k, p.Baslik);
            k.MouseEnter += (_, _) => Sec(n);
            k.MouseLeftButtonUp += (_, _) => Ac(p);
            k.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) Kapat(p); };
            Canvas.SetLeft(k, x);
            Canvas.SetTop(k, y);
            _tuval.Children.Add(k);
            _kutular.Add(k);
            if (Onizleme.Ac(tutamac, p.Tutamac) is not { } g) continue;
            _onizlemeler.Add(g);
            var o = _ekran.Olcek;
            // Küçültülmüş pencerenin görüntüsü yoktur, ikonu ve adı kalır.
            if (PencereDuzeni.Al(p.Tutamac) is { Kucuk: false })
                g.Yerlestir(new Dikdortgen((int)((x + 8) * o), (int)((y + Ust + 2) * o), (int)((x + ke - 8) * o), (int)((y + kb - 9) * o)));
            else
            {
                var buyuk = new Image { Source = ikon.Source, Width = 56, Height = 56, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.7 };
                k.Child = null;
                k.Child = new Grid { Children = { ad, buyuk } };
            }
        }
        Sec(_secili);
    }

    private void Sec(int n)
    {
        _secili = n;
        for (var i = 0; i < _kutular.Count; i++)
            if (i == n) _kutular[i].SetResourceReference(Border.BorderBrushProperty, "Vurgu"); else _kutular[i].BorderBrush = Brushes.Transparent;
    }

    private void Tus(object s, KeyEventArgs e)
    {
        var n = _gorunen.Count;
        var yon = e.Key switch { Key.Right => 1, Key.Left => -1, Key.Down => _sutun, Key.Up => -_sutun, Key.Tab => (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? -1 : 1, _ => 0 };
        if (e.Key == Key.Escape) Kapan();
        else if (n == 0) return;
        else if (yon != 0) { if (_secili + yon >= 0 && _secili + yon < n) Sec(_secili + yon); else if (e.Key == Key.Tab) Sec(yon > 0 ? 0 : n - 1); }
        else if (e.Key == Key.Enter) Ac(_gorunen[_secili]);
        else if (e.Key == Key.Delete && _ara.Text.Length == 0) Kapat(_gorunen[_secili]);
        else return;
        e.Handled = true;
    }

    private void Ac(AcikPencere p)
    {
        AcikPencereler.OneGetir(p.Tutamac);
        Kapan();
    }

    private void Kapat(AcikPencere p)
    {
        AcikPencereler.Kapat(p.Tutamac);
        _hepsi.Remove(p);
        if (_hepsi.Count == 0) Kapan(); else Yaz();
    }
}

/// <summary>İki pencereyi yan yana hâliyle kaydeder, istenince ikisini birlikte açıp yerine koyar.</summary>
internal sealed class CiftModulu(Baglam baglam) : IModul
{
    private const int Bekleme = 300, EnCokDeneme = 50;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;
    private bool _durdu;

    public void Baslat()
    {
        baglam.KomutKaynaklari.Add(_komutlar = Komutlar);
        baglam.CiftAc = c => _ = Kur(c);
    }

    public void Durdur()
    {
        _durdu = true;
        baglam.CiftAc = null;
        baglam.KomutKaynaklari.Remove(_komutlar!);
    }

    private IEnumerable<Komut.Komut> Komutlar()
    {
        yield return new("cift-kaydet", Dil.C("Öndeki iki pencereyi çift yap"), "\uE89F", Kaydet);
        foreach (var c in baglam.Yan.Veri.Ciftler)
        {
            yield return new("cift:" + c.Ad, Dil.B($"Çifti aç: {c.Ad}"), "\uE89F", () => _ = Kur(c));
            yield return new("cift-sil:" + c.Ad, Dil.B($"Çifti sil: {c.Ad}"), "\uE74D", () => baglam.Yan.Degistir(v => v.Ciftler.Remove(c)), Aramada: true);
        }
    }

    private void Kaydet()
    {
        var iki = IzgaraModulu.Pencereler(baglam).Select(p => (P: p, Y: PencereDuzeni.Al(p.Tutamac))).Where(x => x.Y is { Kucuk: false }).Take(2).OrderBy(x => x.Y!.Value.Yer.Sol).ToList();
        if (iki.Count < 2) { baglam.AdadaGoster(Dil.C("Çift için iki açık pencere gerekiyor")); return; }
        var (a, b) = (iki[0].Y!.Value.Yer, iki[1].Y!.Value.Yer);
        var oran = PencereIsleri.Oran(a.Sol, a.Sag, b.Sol, b.Sag);
        if (MasaustuModulleri.Sor(Dil.C("Çiftin adı"), $"{Ad(iki[0].P)} + {Ad(iki[1].P)}") is not { } ad) return;
        var c = new PencereCifti(ad, iki[0].P.Yol, iki[1].P.Yol, oran);
        baglam.Yan.Degistir(v => { v.Ciftler.RemoveAll(x => x.Ad == ad); v.Ciftler.Add(c); });
        _ = Kur(c);
        static string Ad(AcikPencere p) => p.Baslik.Split(" - ")[^1] is var s && s.Length > 16 ? s[..16].TrimEnd() : s;
    }

    private async Task Kur(PencereCifti c)
    {
        var (sol, sag) = Bul(c);
        if (sol is null) DockEkleri.Ac(c.SolYol, "");
        if (sag is null) DockEkleri.Ac(c.SagYol, "");
        // Açılan uygulamanın penceresi gelene kadar beklenir, en çok on beş saniye.
        for (var i = 0; i < EnCokDeneme && (sol is null || sag is null); i++)
        {
            await Task.Delay(Bekleme);
            if (_durdu) return;
            (sol, sag) = Bul(c);
        }
        if (sol is null || sag is null) { baglam.AdadaGoster(Dil.B($"{c.Ad}: uygulamalardan biri açılmadı")); return; }
        var a = IzgaraModulu.EkranBul(sol.Tutamac).PencereAlani;
        var orta = a.Sol + (int)((a.Sag - a.Sol) * Math.Clamp(c.Oran, PencereIsleri.EnAz, PencereIsleri.EnCok));
        PencereDuzeni.Yerlestir(sol.Tutamac, new Dikdortgen(a.Sol, a.Ust, orta, a.Alt));
        PencereDuzeni.Yerlestir(sag.Tutamac, new Dikdortgen(orta, a.Ust, a.Sag, a.Alt));
        AcikPencereler.OneGetir(sag.Tutamac);
        AcikPencereler.OneGetir(sol.Tutamac);
    }

    private (AcikPencere? Sol, AcikPencere? Sag) Bul(PencereCifti c)
    {
        var l = IzgaraModulu.Pencereler(baglam);
        var sol = l.Find(p => p.Yol.Equals(c.SolYol, StringComparison.OrdinalIgnoreCase));
        return (sol, l.Find(p => p != sol && p.Yol.Equals(c.SagYol, StringComparison.OrdinalIgnoreCase)));
    }
}

/// <summary>Sanal masaüstlerinin adı ve rengi. Geçiş yapınca ada adını söyler, vurgu rengi o masaüstünün rengi olur.</summary>
internal sealed class MasaustuAdlariModulu(Baglam baglam) : IModul
{
    private readonly System.Windows.Threading.Dispatcher _dongu = System.Windows.Threading.Dispatcher.CurrentDispatcher;
    private KayitIzleyici? _izleyici;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;
    private Guid? _son;
    private bool _durdu;

    public void Baslat()
    {
        _son = SanalMasaustu.Oku().Simdiki;
        _izleyici = KayitIzleyici.Baslat(SanalMasaustu.Anahtar, () => _dongu.InvokeAsync(() => Bak(true)));
        baglam.KomutKaynaklari.Add(_komutlar = Komutlar);
        baglam.Yan.Degisti += Renklen;
        Renklen();
    }

    public void Durdur()
    {
        _durdu = true;
        _izleyici?.Dispose();
        baglam.Yan.Degisti -= Renklen;
        baglam.KomutKaynaklari.Remove(_komutlar!);
        baglam.MasaustuRengiYaz(null);
    }

    private IEnumerable<Komut.Komut> Komutlar()
    {
        yield return new("masaustleri", Dil.C("Masaüstlerine ad ve renk ver"), "\uE7C4", () => AracPenceresi.Goster(() => new MasaustleriPenceresi(baglam)));
        var (l, s) = SanalMasaustu.Oku();
        for (var i = 0; i < l.Count; i++)
        {
            var (n, g) = (i, l[i]);
            if (g != s) yield return new("masaustu-git:" + (i + 1), Dil.B($"Masaüstüne geç: {Ad(baglam, g, i)}"), "\uE7C4", () => Gec(n));
        }
    }

    internal static void Gec(int hedef) { var (l, s) = SanalMasaustu.Oku(); if (s is { } g && l.ToList().IndexOf(g) is >= 0 and var i) SanalMasaustu.Gec(hedef - i); }

    internal static string Ad(Baglam b, Guid g, int sira) => b.Yan.Veri.MasaustuAdlari.GetValueOrDefault(g.ToString()) is { Ad.Length: > 0 } k ? k.Ad : SanalMasaustu.WindowsAdi(g) ?? Dil.B($"Masaüstü {sira + 1}");

    private void Bak(bool haber)
    {
        if (_durdu) return;
        var (l, s) = SanalMasaustu.Oku();
        if (s == _son) return;
        _son = s;
        Renklen();
        if (haber && s is { } g && l.ToList().IndexOf(g) is >= 0 and var i) baglam.AdadaGoster(new Ada.AdaIletisi(Ad(baglam, g, i), "\uE7C4"));
    }

    private void Renklen() => baglam.MasaustuRengiYaz(_son is { } g && baglam.Yan.Veri.MasaustuAdlari.GetValueOrDefault(g.ToString()) is { Renk.Length: > 0 } k ? k.Renk : null);
}

internal sealed class MasaustleriPenceresi : AracPenceresi
{
    private static readonly string[] Renkler = ["", "#5EEAD4", "#8FA2FF", "#FF8A5B", "#7BD88F", "#FFD166", "#F78FB3"];
    private readonly Baglam _b;

    public MasaustleriPenceresi(Baglam b) : base(Dil.C("Tidebar masaüstleri"), 560, 520)
    {
        _b = b;
        Activated += (_, _) => { if (!Liste.IsKeyboardFocusWithin) Yaz(); };
        Yaz();
    }

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Masaüstlerin"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Masaüstü değiştirince ada adını söyler ve Tidebar o rengi alır. Adlar yalnızca Tidebar'da görünür, Windows'un görev görünümü değişmez."), soluk: true));
        var (l, simdiki) = SanalMasaustu.Oku();
        if (l.Count == 0) Liste.Children.Add(new Bos("\uE7C4", Dil.C("Henüz ikinci bir masaüstün yok. Aşağıdaki düğmeyle açınca burada görünür.")));
        for (var i = 0; i < l.Count; i++)
        {
            var (g, n) = (l[i], i);
            var anahtar = g.ToString();
            void Degistir(Action<MasaustuKaydi> d) => _b.Yan.Degistir(v => { if (!v.MasaustuAdlari.TryGetValue(anahtar, out var k)) v.MasaustuAdlari[anahtar] = k = new(); d(k); });
            var kayit = _b.Yan.Veri.MasaustuAdlari.GetValueOrDefault(anahtar) ?? new();
            var ad = Kutu(Dil.B($"{i + 1}. masaüstünün adı"));
            (ad.Text, ad.MaxLength) = (kayit.Ad, 30);
            ad.LostKeyboardFocus += (_, _) => { if (ad.Text.Trim() != (_b.Yan.Veri.MasaustuAdlari.GetValueOrDefault(anahtar)?.Ad ?? "")) Degistir(k => k.Ad = ad.Text.Trim()); };
            var renkler = new WrapPanel();
            foreach (var r in Renkler)
            {
                var d = new Button { Width = 30, Height = 30, Margin = new Thickness(0, 0, 6, 0), Style = Kaynak<Style>("SimgeDugmesi"), Content = new Border { Width = 18, Height = 18, Kose = 9, BorderThickness = new Thickness(kayit.Renk == r ? 3 : 1), BorderBrush = Palet.OrtuFircasi((byte)(kayit.Renk == r ? 255 : 90)), Background = r.Length == 0 ? Brushes.Transparent : new SolidColorBrush((Color)ColorConverter.ConvertFromString(r)) } };
                AutomationProperties.SetName(d, r.Length == 0 ? Dil.C("Temanın rengi") : Dil.B($"Renk {r}"));
                d.Click += (_, _) => { Degistir(k => k.Renk = r); Yaz(); };
                renkler.Children.Add(d);
            }
            Liste.Children.Add(Baslik(MasaustuAdlariModulu.Ad(_b, g, i) + (g == simdiki ? Dil.C(" (şu an açık)") : "")));
            var ic = Dikey(Ipuclu(ad, Dil.C("Ad ver")), renkler);
            if (g != simdiki) { var git = Dugme(Dil.C("Bu masaüstüne geç"), () => MasaustuAdlariModulu.Gec(n)); git.Margin = new Thickness(0, 8, 0, 0); git.HorizontalAlignment = HorizontalAlignment.Left; ic.Children.Add(git); }
            Liste.Children.Add(Kart(ic));
        }
        Liste.Children.Add(Dugme(Dil.C("Yeni masaüstü aç"), SanalMasaustu.Yeni));
    }
}
