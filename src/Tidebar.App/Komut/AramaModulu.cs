using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.DockAlani;
using Tidebar.App.Gizlilik;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Arama;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Komut;

/// <summary>Windows+Alt+A ile açılan arama ve komut kutusu.</summary>
internal sealed class AramaModulu(Baglam baglam) : IModul
{
    private const int KisayolKimligi = 0x7B02;
    private readonly DosyaArama _dosyalar = new(() => [.. baglam.Yan.Veri.FavoriKlasorler, .. baglam.Yan.Veri.ProjeKokleri]);
    private KisayolTusu? _kisayol;
    private AramaPenceresi? _pencere;
    private Func<IEnumerable<Komut>>? _kaynak;
    private readonly AramaGecmisi _gecmis = new(Yollar.Varsayilan.AramaGecmisi);

    public void Baslat()
    {
        _kisayol = KisayolTusu.WinAlt(KisayolKimligi, 'A');
        if (_kisayol is null) baglam.AdadaGoster(Dil.C("Windows+Alt+A başka bir uygulamada, arama kısayolsuz çalışıyor"));
        ComponentDispatcher.ThreadFilterMessage += Geldi;
        baglam.KomutKaynaklari.Add(_kaynak = () =>
        [
            new("arama", Dil.C("Arama ve komutlar"), "\uE721", AcKapat, Aramada: true),
            new("komutlarim", Dil.C("Kendi komutların"), "\uE756", () => AracPenceresi.Goster(() => new KomutPenceresi(baglam)), Aramada: true),
            new("arama-unut", Dil.C("Arama sırasını sıfırla"), "\uE81C", () => { _gecmis.Unut(); baglam.AdadaGoster(Dil.C("Aramanın öğrendiği sıra silindi")); }, Aramada: true),
        ]);
    }

    public void Durdur()
    {
        ComponentDispatcher.ThreadFilterMessage -= Geldi;
        _kisayol?.Dispose();
        _pencere?.Kapan();
        baglam.KomutKaynaklari.Remove(_kaynak!);
        _dosyalar.Bosalt();
    }

    private void Geldi(ref MSG i, ref bool islendi)
    {
        if (i.message != KisayolTusu.Ileti || i.wParam != KisayolKimligi) return;
        islendi = true;
        AcKapat();
    }

    private void AcKapat()
    {
        if (_pencere is not null) { _pencere.Kapan(); return; }
        baglam.Uygulamalar.Yenile();
        var (x, y) = Pencere.Imlec();
        var ekranlar = Ekran.Hepsi();
        var e = ekranlar.FirstOrDefault(e => x >= e.Alan.Sol && x < e.Alan.Sag && y >= e.Alan.Ust && y < e.Alan.Alt) ?? ekranlar.First(e => e.Ana);
        _pencere = new AramaPenceresi(e, baglam, _dosyalar, _gecmis);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Show();
        _pencere.Activate();
        baglam.Gorunum.SesCal(SesTuru.Ac);
    }
}

internal sealed class AramaPenceresi : KatmanPenceresi
{
    protected override string Parca => "menu";

    private const double En = 640, OnizlemeEni = 300, KutuBoy = 64, SatirBoy = 46, EnBoy = KutuBoy + 9 * SatirBoy + 14;
    /// <param name="Anahtar">Sık seçileni öne almak için; null ise sayılmaz.</param>
    /// <param name="Yol">Önizlenecek dosya.</param>
    /// <param name="Im">İkon yerine yazılacak emoji.</param>
    private sealed record Sonuc(string Ad, string? Alt, string? Simge, ImageSource? Ikon, Action Yap, string? Anahtar = null, string? Yol = null, string? Im = null);

    private readonly Baglam _baglam;
    private readonly DosyaArama _dosyalar;
    private readonly AramaGecmisi _gecmis;
    private readonly AramaOnizleme _onizleme;
    private readonly TextBox _kutu;
    private readonly ListBox _liste = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(8, 0, 8, 8), Focusable = false, MaxHeight = EnBoy - KutuBoy - 8 };
    private bool _kapandi;

    public AramaPenceresi(Ekran ekran, Baglam baglam, DosyaArama dosyalar, AramaGecmisi gecmis) : base(ekran, baglam.Gorunum)
    {
        (_baglam, _dosyalar, _gecmis) = (baglam, dosyalar, gecmis);
        _onizleme = new AramaOnizleme(baglam.Uygulamalar, Kapan) { Width = OnizlemeEni - 22, Visibility = Visibility.Collapsed };
        Title = Dil.C("Tidebar arama");
        AutomationProperties.SetName(this, Dil.C("Arama ve komutlar"));
        AutomationProperties.SetName(_liste, Dil.C("Sonuçlar"));
        _liste.SetResourceReference(ForegroundProperty, "Metin");
        ScrollViewer.SetHorizontalScrollBarVisibility(_liste, ScrollBarVisibility.Disabled);
        _kutu = Kutu(Dil.C("Uygulama, dosya, komut veya işlem yaz"));
        (_kutu.FontSize, _kutu.Margin, _kutu.VerticalAlignment) = (18, new Thickness(12, 12, 6, 6), VerticalAlignment.Center);
        var ipucu = Ipuclu(_kutu, Dil.C("Uygulama, dosya, komut veya işlem yaz"));
        var mik = Simge("\uE720", Dil.C("Sesle yaz (Windows+H)"), () => { _kutu.Focus(); Kabuk.WindowsTusu('H'); }, 38);
        mik.Margin = new Thickness(0, 6, 12, 0);
        DockPanel.SetDock(mik, Dock.Right);
        var ust = new DockPanel { Height = KutuBoy, Children = { mik, ipucu } };
        Govde.Child = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Children = { new StackPanel { Width = En, VerticalAlignment = VerticalAlignment.Top, Children = { ust, _liste } }, _onizleme } };
        _liste.SelectionChanged += (_, _) => Secildi();
        Govde.ClipToBounds = true;
        _kutu.TextChanged += (_, _) => Doldur();
        PreviewKeyDown += Tus;
        Deactivated += (_, _) => Kapan();
        Loaded += (_, _) => _kutu.Focus();
        _dosyalar.Yenile(() => { if (!_kapandi && _kutu.Text.Length > 1) Doldur(); });
        Doldur();
    }

    protected override bool Odaklanir => true;

    protected override Dikdortgen Yer
    {
        get
        {
            var (o, a) = (Ekran.Olcek, Ekran.CalismaAlani);
            // Önizleme sağa açılır; dar ekranda taşmasın.
            var sol = Math.Max(a.Sol, Math.Min((a.Sol + a.Sag) / 2 - (int)(En * o / 2), a.Sag - (int)((En + OnizlemeEni) * o)));
            var ust = a.Ust + a.Yukseklik / 5;
            return new Dikdortgen(sol, ust, sol + (int)((En + OnizlemeEni) * o), ust + (int)(EnBoy * o));
        }
    }

    public void Kapan()
    {
        if (_kapandi) return;
        _kapandi = true;
        Close();
    }

    private void Doldur()
    {
        var m = _kutu.Text.Trim();
        var s = new List<Sonuc>();
        if (m.Length == 0) s.AddRange(Sirala(_baglam.Komutlar.Where(k => !k.Aramada).Select(Cevir)));
        else if (EmojiListesi.Ara(m, 60) is { } imler) s.AddRange(imler.Select(e => new Sonuc(e.Ad, Dil.C("Kopyala"), null, null, () => Kopyala(e.Yazi, Dil.B($"{e.Yazi} kopyalandı")), "im:" + e.Yazi, Im: e.Yazi)));
        else
        {
            if (Hesap.Coz(m) is { } h && h != m) s.Add(new(h, Dil.C("Kopyalamak için Enter"), "\uE8EF", null, () => Kopyala(h)));
            if (DovizHesabi.Coz(m) is { } dv) s.Add(DovizSatiri(dv));
            if (Surpriz.Bul(m) is { } sz) s.Add(new(sz, null, "\uEC32", null, () => { _baglam.AdadaGoster(sz); _baglam.OlayBildir("surpriz"); }));
            if (WebKisayolu.Coz(m) is { } w) s.Add(new(w.Ad, Dil.C("Tarayıcıda ara"), "\uE774", null, () => DockEkleri.Ac(w.Adres)));
            foreach (var k in _baglam.Ayarlar.Simdiki.KendiKomutlari) if (k.Coz(m) is { } kk) s.Add(new(kk.Ad, Dil.C("Kendi komutun"), "\uE756", null, () => DockEkleri.Ac(kk.Hedef)));
            if (Zincir.Coz(m, Tekil) is { } z) s.Add(new(string.Join(Dil.C(", sonra "), z.Select(x => x.Ad)), Dil.B($"{z.Count} komut"), "\uE945", null, () => { foreach (var x in z) x.Yap(); }));
            if (DogalKomut.Coz(m, _baglam.Yan.Veri.Profiller.Select(p => p.Ad)) is { } d) s.Add(new(d.Ad, Dil.C("Komut"), "\uE945", null, () => _baglam.KomutCalistir(d.Kimlik)));
            // Hesap ve komut gibi kesin sonuçlar üstte kalır, gerisi alışkanlığa göre sıralanır.
            s.AddRange(Sirala(
            [
                .. UygulamaArama.Ara(_baglam.Ayarlar.Simdiki.KendiKomutlari, m, k => k.Ad).Take(4).Select(Cevir2),
                .. UygulamaArama.Ara(_baglam.Uygulamalar.Uygulamalar, m, u => u.Ad).Take(5).Select(Uygulama),
                .. UygulamaArama.Ara(Pencereler, m, p => p.Baslik).Take(4).Select(p => new Sonuc(p.Baslik, Dil.C("Açık pencere"), null, IkonDeposu.Al(p.Yol), () => AcikPencereler.OneGetir(p.Tutamac))),
                .. UygulamaArama.Ara(_baglam.Komutlar.ToList(), m, k => k.Ad).Take(6).Select(Cevir),
                .. WindowsAyarlari.Ara(m).Take(4).Select(w => new Sonuc(w.Ad, Dil.C("Windows ayarı"), "\uE713", null, () => DockEkleri.Ac("ms-settings:" + w.Adres), "ayar:" + w.Adres)),
                .. _dosyalar.Ara(m, 8).Select(d => new Sonuc(d.Ad, System.IO.Path.GetDirectoryName(d.Yol), null, IkonDeposu.Kucuk(d.Yol), () => DockEkleri.Ac(d.Yol), "dosya:" + d.Yol, d.Yol)),
            ]));
            s.Add(new(Dil.B($"\"{m}\" için bilgisayarda ara"), Dil.C("Dosya Gezgini"), "\uE721", null, () => UygulamaDeposu.Ac("search-ms:query=" + Uri.EscapeDataString(m))));
        }
        _liste.Items.Clear();
        foreach (var x in s) _liste.Items.Add(Oge(x));
        _satir = s.Count;
        _liste.SelectedIndex = 0;
        Secildi();
    }

    private int _satir;
    private IReadOnlyList<AcikPencere>? _pencereler;
    private IReadOnlyList<AcikPencere> Pencereler => _pencereler ??= new AcikPencereler(() => Oyunlar.Liste(_baglam.Ayarlar.Simdiki.EkOyunlar), dinle: false).Listele();

    private IEnumerable<Sonuc> Sirala(IEnumerable<Sonuc> l) => _baglam.Bayrak("arama-ogren") ? _gecmis.Sirala(l, x => x.Anahtar, DateTime.Now) : l;

    private static Sonuc Cevir(Komut k) => new(k.Ad, null, k.Simge, null, k.Yap, "komut:" + k.Kimlik);
    private static Sonuc Cevir2(KendiKomutu k) => new(k.Ad, k.Hedef, "\uE756", null, () => DockEkleri.Ac(k.Hedef.Replace("{}", ""), k.Arguman), "kendi:" + k.Ad, KendiKomutu.Web(k.Hedef) ? null : k.Hedef);
    private static Sonuc Uygulama(Uygulama u) => new(u.Ad, Dil.C("Uygulama"), null, IkonDeposu.Al(u.Yol), () => UygulamaDeposu.Ac("explorer.exe", $"\"{u.Yol}\""), "uyg:" + u.Yol);

    /// <summary>Zincirdeki tek parça: doğal komut, kendi komutun, Tidebar komutu veya uygulama.</summary>
    private Sonuc? Tekil(string m)
    {
        if (DogalKomut.Coz(m, _baglam.Yan.Veri.Profiller.Select(p => p.Ad)) is { } d) return new(d.Ad, null, null, null, () => _baglam.KomutCalistir(d.Kimlik));
        if (UygulamaArama.EnIyi(_baglam.Ayarlar.Simdiki.KendiKomutlari, m, k => k.Ad) is { } kk) return Cevir2(kk);
        if (UygulamaArama.EnIyi(_baglam.Komutlar.ToList(), m, k => k.Ad) is { } k) return Cevir(k);
        if (WebKisayolu.Coz(m) is { } w) return new(w.Ad, null, null, null, () => DockEkleri.Ac(w.Adres));
        return UygulamaArama.EnIyi(_baglam.Uygulamalar.Uygulamalar, m, u => u.Ad) is { } u ? Uygulama(u) : null;
    }

    private Sonuc DovizSatiri((double Miktar, string Kaynak, string Hedef) d)
    {
        if (DovizHizmeti.Kurlar is { } k && DovizHesabi.Cevir(d, k) is { } y) return new(y, Dil.C("Kopyalamak için Enter"), "\uE8EE", null, () => Kopyala(y));
        _ = Al();
        return new(Dil.C("Kurlar alınıyor..."), null, "\uE8EE", null, () => { });

        async Task Al()
        {
            var metin = _kutu.Text;
            if (await DovizHizmeti.Al() is not null && !_kapandi && _kutu.Text == metin) Doldur();
        }
    }

    private void Kopyala(string metin, string? haber = null)
    {
        try { Clipboard.SetText(metin); if (haber is not null) _baglam.AdadaGoster(haber); }
        catch (System.Runtime.InteropServices.COMException) { }
    }

    private void Secildi()
    {
        var yol = _baglam.Bayrak("arama-onizleme") && _liste.SelectedItem is ListBoxItem { Tag: Sonuc { Yol: { } y } } ? y : null;
        _onizleme.Goster(yol);
        _onizleme.Visibility = yol is null ? Visibility.Collapsed : Visibility.Visible;
        var boy = Math.Min(EnBoy, KutuBoy + _satir * SatirBoy + 10);
        SekilAyarla(0, 0, yol is null ? En : En + OnizlemeEni, yol is null ? boy : Math.Max(boy, 380), 22);
    }

    private ListBoxItem Oge(Sonuc s)
    {
        FrameworkElement ikon = s.Im is not null ? new TextBlock { Text = s.Im, FontFamily = new FontFamily(s.Im.Length == 1 ? "Segoe UI, Segoe UI Symbol" : "Segoe UI Emoji, Segoe UI Symbol"), FontSize = 20, Width = 30, TextAlignment = TextAlignment.Center } : s.Ikon is not null ? new Image { Source = s.Ikon, Width = 26, Height = 26 } : new TextBlock { Text = s.Simge ?? "\uE8A5", Style = Kaynak<Style>("Simge"), FontSize = 17, Width = 26, TextAlignment = TextAlignment.Center };
        ikon.Margin = new Thickness(6, 0, 12, 0);
        ikon.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(ikon, Dock.Left);
        var alt = Yazi(s.Alt ?? "", 11.5, soluk: true);
        (alt.MaxWidth, alt.Margin) = (240, new Thickness(12, 0, 4, 0));
        DockPanel.SetDock(alt, Dock.Right);
        var i = new ListBoxItem { Content = new DockPanel { Children = { ikon, alt, Yazi(s.Ad, 14) } }, Tag = s, Height = SatirBoy, Style = Kaynak<Style>("AramaSatiri") };
        AutomationProperties.SetName(i, s.Ad);
        i.PreviewMouseLeftButtonUp += (_, _) => Calistir(s);
        return i;
    }

    private void Tus(object o, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: Kapan(); break;
            case Key.Down or Key.Up when _liste.Items.Count > 0:
                _liste.SelectedIndex = (_liste.SelectedIndex + (e.Key == Key.Down ? 1 : -1) + _liste.Items.Count) % _liste.Items.Count;
                _liste.ScrollIntoView(_liste.SelectedItem);
                break;
            case Key.Enter when _liste.SelectedItem is ListBoxItem { Tag: Sonuc s }: Calistir(s); break;
            default: return;
        }
        e.Handled = true;
    }

    private void Calistir(Sonuc s)
    {
        if (_kapandi) return;
        if (s.Anahtar is { } a && _baglam.Bayrak("arama-ogren")) _gecmis.Secildi(a, DateTime.Now);
        Kapan();
        // Önce bu pencere kapansın; komut başka bir pencereyi öne alabilir.
        Application.Current.Dispatcher.InvokeAsync(s.Yap, System.Windows.Threading.DispatcherPriority.Background);
    }
}
