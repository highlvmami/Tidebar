using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.Core;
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

    public void Baslat()
    {
        _kisayol = KisayolTusu.WinAlt(KisayolKimligi, 'A');
        if (_kisayol is null) baglam.AdadaGoster("Windows+Alt+A başka bir uygulamada, arama kısayolsuz çalışıyor");
        ComponentDispatcher.ThreadFilterMessage += Geldi;
        baglam.KomutKaynaklari.Add(_kaynak = () => [new("arama", "Arama ve komutlar", "\uE721", AcKapat, Aramada: true)]);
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
        _pencere = new AramaPenceresi(e, baglam, _dosyalar);
        _pencere.Closed += (_, _) => _pencere = null;
        _pencere.Show();
        _pencere.Activate();
        baglam.Gorunum.SesCal(SesTuru.Ac);
    }
}

internal sealed class AramaPenceresi : KatmanPenceresi
{
    private const double En = 640, KutuBoy = 64, SatirBoy = 46, EnBoy = KutuBoy + 9 * SatirBoy + 14;
    private sealed record Sonuc(string Ad, string? Alt, string? Simge, ImageSource? Ikon, Action Yap);

    private readonly Baglam _baglam;
    private readonly DosyaArama _dosyalar;
    private readonly TextBox _kutu;
    private readonly ListBox _liste = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(8, 0, 8, 8), Focusable = false, MaxHeight = EnBoy - KutuBoy - 8 };
    private bool _kapandi;

    public AramaPenceresi(Ekran ekran, Baglam baglam, DosyaArama dosyalar) : base(ekran, baglam.Gorunum)
    {
        (_baglam, _dosyalar) = (baglam, dosyalar);
        Title = "Tidebar arama";
        AutomationProperties.SetName(this, "Arama ve komutlar");
        AutomationProperties.SetName(_liste, "Sonuçlar");
        _liste.SetResourceReference(ForegroundProperty, "Metin");
        ScrollViewer.SetHorizontalScrollBarVisibility(_liste, ScrollBarVisibility.Disabled);
        _kutu = Kutu("Uygulama, dosya, komut veya işlem yaz");
        (_kutu.FontSize, _kutu.Margin, _kutu.VerticalAlignment) = (18, new Thickness(12, 12, 6, 6), VerticalAlignment.Center);
        var ipucu = Ipuclu(_kutu, "Uygulama, dosya, komut veya işlem yaz");
        var mik = Simge("\uE720", "Sesle yaz (Windows+H)", () => { _kutu.Focus(); Kabuk.WindowsTusu('H'); }, 38);
        mik.Margin = new Thickness(0, 6, 12, 0);
        DockPanel.SetDock(mik, Dock.Right);
        var ust = new DockPanel { Height = KutuBoy, Children = { mik, ipucu } };
        Govde.Child = new StackPanel { Width = En, VerticalAlignment = VerticalAlignment.Top, Children = { ust, _liste } };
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
            var sol = (a.Sol + a.Sag) / 2 - (int)(En * o / 2);
            var ust = a.Ust + a.Yukseklik / 5;
            return new Dikdortgen(sol, ust, sol + (int)(En * o), ust + (int)(EnBoy * o));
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
        if (m.Length == 0) s.AddRange(_baglam.Komutlar.Where(k => !k.Aramada).Select(Cevir));
        else
        {
            if (Hesap.Coz(m) is { } h && h != m) s.Add(new(h, "Kopyalamak için Enter", "\uE8EF", null, () => { try { Clipboard.SetText(h); } catch (System.Runtime.InteropServices.COMException) { } }));
            if (Surpriz.Bul(m) is { } sz) s.Add(new(sz, null, "\uEC32", null, () => { _baglam.AdadaGoster(sz); _baglam.OlayBildir("surpriz"); }));
            if (DogalKomut.Coz(m, _baglam.Yan.Veri.Profiller.Select(p => p.Ad)) is { } d) s.Add(new(d.Ad, "Komut", "\uE945", null, () => _baglam.KomutCalistir(d.Kimlik)));
            s.AddRange(UygulamaArama.Ara(_baglam.Uygulamalar.Uygulamalar, m, u => u.Ad).Take(5).Select(u => new Sonuc(u.Ad, "Uygulama", null, IkonDeposu.Al(u.Yol), () => UygulamaDeposu.Ac("explorer.exe", $"\"{u.Yol}\""))));
            s.AddRange(UygulamaArama.Ara(_baglam.Komutlar.ToList(), m, k => k.Ad).Take(6).Select(Cevir));
            s.AddRange(_dosyalar.Ara(m, 8).Select(d => new Sonuc(d.Ad, System.IO.Path.GetDirectoryName(d.Yol), null, IkonDeposu.Kucuk(d.Yol), () => DockEkleri.Ac(d.Yol))));
            s.Add(new($"\"{m}\" için bilgisayarda ara", "Dosya Gezgini", "\uE721", null, () => UygulamaDeposu.Ac("search-ms:query=" + Uri.EscapeDataString(m))));
        }
        _liste.Items.Clear();
        foreach (var x in s) _liste.Items.Add(Oge(x));
        _liste.SelectedIndex = 0;
        SekilAyarla(0, 0, En, Math.Min(EnBoy, KutuBoy + s.Count * SatirBoy + 10), 22);
        static Sonuc Cevir(Komut k) => new(k.Ad, null, k.Simge, null, k.Yap);
    }

    private ListBoxItem Oge(Sonuc s)
    {
        FrameworkElement ikon = s.Ikon is not null ? new Image { Source = s.Ikon, Width = 26, Height = 26 } : new TextBlock { Text = s.Simge ?? "\uE8A5", Style = Kaynak<Style>("Simge"), FontSize = 17, Width = 26, TextAlignment = TextAlignment.Center };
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
        Kapan();
        // Önce bu pencere kapansın; komut başka bir pencereyi öne alabilir.
        Application.Current.Dispatcher.InvokeAsync(s.Yap, System.Windows.Threading.DispatcherPriority.Background);
    }
}
