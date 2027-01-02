using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Kutular;

/// <summary>Sabitlenen müzik: çalan bir şey varken ekranda duran küçük oynatıcı.</summary>
internal sealed class MuzikKutusuModulu(Baglam baglam) : IModul
{
    private Medya? _medya;
    private EkranPencereleri<MuzikKutusu>? _pencereler;

    public void Baslat()
    {
        baglam.MuzikSabit = true;
        var m = _medya = new Medya { KapakEni = 176 };
        _pencereler = new(baglam, e => new MuzikKutusu(e, baglam, m));
        _pencereler.Baslat();
        m.Baslat();
    }

    public void Durdur()
    {
        baglam.MuzikSabit = false;
        _pencereler?.Dispose();
        _medya?.Dispose();
        (_pencereler, _medya) = (null, null);
    }
}

/// <summary>Kapak, şarkının adı ve düğmeler. Köşede kare kapağa veya dönen plağa, kenarda dikey şeride dönüşür.</summary>
internal sealed class MuzikKutusu : KutuPenceresi
{
    private const double KapakBoyu = 44, SozBoyu = 24, SesAdimi = 0.04, AdSuresi = 3.5;
    private static readonly TimeSpan Seyrek = TimeSpan.FromSeconds(1), Sik = TimeSpan.FromMilliseconds(300);

    private readonly Medya _medya;
    private readonly ImageBrush _kapak = new() { Stretch = Stretch.UniformToFill };
    private readonly Border _renk = new() { Opacity = 0.26, IsHitTestVisible = false };
    private readonly TextBlock _ad = Yazi(FontWeights.SemiBold, 1), _sanatci = Yazi(FontWeights.Normal, 0.8), _koseSanatci = Yazi(FontWeights.Normal, 0.85), _plakAdi = Yazi(FontWeights.SemiBold, 1);
    private readonly TextBlock _sozYazisi = Yazi(FontWeights.Normal, 0.95), _koseSozu = Yazi(FontWeights.SemiBold, 1);
    private readonly KayanYazi _koseAdi = new(Yazi(FontWeights.SemiBold, 1));
    private readonly DispatcherTimer _saat = new(DispatcherPriority.Background), _sesYazisi = new() { Interval = TimeSpan.FromSeconds(1.2) };
    private readonly List<Button> _oynatlar = [];
    private readonly List<SarkiCizgisi> _cizgiler = [];
    private readonly SozYazisi _soz = new(13, HorizontalAlignment.Left);
    private readonly Grid _koseOrtu = new() { Opacity = 0 }, _kapakYuzu = new(), _plakYuzu = new() { Visibility = Visibility.Collapsed };
    private readonly Border _sozGolgesi = new() { Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(205, 0, 0, 0), new Point(0, 0.35), new Point(0, 0.9)), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    private readonly Grid _serit;
    private Pikap? _pikap;
    private ImageSource? _sonKapak;
    private string? _sarki;
    private bool _sozVar;

    public MuzikKutusu(Ekran ekran, Baglam baglam, Medya medya) : base(ekran, baglam, "muzik", Dil.C("Tidebar sabitlenen müzik"), Dil.C("Sabitlenen müzik"))
    {
        _medya = medya;
        _saat.Tick += (_, _) => IlerlemeyiYaz();
        _sesYazisi.Tick += (_, _) => { _sesYazisi.Stop(); AltYaz(_medya.Sanatci); };
        medya.Degisti += Yaz;
        medya.KonumDegisti += IlerlemeyiYaz;
        baglam.Ayarlar.Degisti += PlagaBak;
        var serbest = SerbestKur();
        Kur(serbest, KoseKur(), _serit = SeritKur());
        PlagaBak();
        Yaz();
    }

    protected override KutuYeri IlkYer => new();
    protected override bool Istenen => _medya.Var;
    protected override double EkBoy => _sozVar ? SozBoyu : 0;
    protected override (double En, double Boy) Olcu(KutuIci ic) => ic switch { KutuIci.Kose => (160, 160), KutuIci.Kenar => (60, 208), _ => (336, 60 + EkBoy) };
    protected override void Kapat() => Baglam.MuzikSabitle();
    protected override void Tiklandi(DependencyObject? neresi) => Baglam.SekmeIste("muzik");
    protected override void GorunurlukDegisti() => SaateBak();
    // Kapak temiz dursun diye düğmeler yalnızca imleç üstündeyken görünür.
    protected override void UstuneGelindi(bool ustunde)
    {
        _koseOrtu.BeginAnimation(OpacityProperty, Solma(ustunde ? 1 : 0));
        foreach (var y in (UIElement[])[_koseSozu, _plakAdi]) y.BeginAnimation(OpacityProperty, Solma(ustunde ? 0 : 1));
    }

    protected override void OnClosed(EventArgs e)
    {
        _saat.Stop();
        _sesYazisi.Stop();
        _pikap?.Don(false);
        _medya.Degisti -= Yaz;
        _medya.KonumDegisti -= IlerlemeyiYaz;
        Baglam.Ayarlar.Degisti -= PlagaBak;
        base.OnClosed(e);
    }

    protected override void MenuyeEkle(ContextMenu m) =>
        Isaretli(m, Dil.C("Köşede dönen plak"), Ayar.Plak, () => Baglam.Ayarlar.Degistir(a => { var k = a.KutuYaz(Kimlik); k.Plak = !k.Plak; }));

    /// <summary>Ctrl ile tekerlek Windows'un sesini değiştirir, yeni düzey kısa süre sanatçının yerinde yazar.</summary>
    protected override bool CtrlTekerlek(int delta)
    {
        if (Ses.Oku() is not { } s) return true;
        if (s.Sessiz) Ses.SessizYaz(false);
        var duzey = Math.Clamp(s.Duzey + (delta > 0 ? SesAdimi : -SesAdimi), 0, 1);
        Ses.DuzeyYaz(duzey);
        AltYaz(Dil.B($"Ses %{duzey * 100:0}"));
        _sesYazisi.Stop();
        _sesYazisi.Start();
        return true;
    }

    private void PlagaBak()
    {
        if (Ayar.Plak && _pikap is null)
        {
            _pikap = new Pikap { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, 0, 0), Kapak = _medya.Kapak };
            _plakYuzu.Children.Insert(0, _pikap);
        }
        (_plakYuzu.Visibility, _kapakYuzu.Visibility) = Ayar.Plak ? (Visibility.Visible, Visibility.Collapsed) : (Visibility.Collapsed, Visibility.Visible);
        SaateBak();
        SozYerlestir();
    }

    private async void Yaz()
    {
        if (_medya.Var)
        {
            _plakAdi.Text = _koseAdi.Metin = _ad.Text = string.IsNullOrWhiteSpace(_medya.Baslik) ? Dil.C("Adsız") : _medya.Baslik;
            var ipucu = _medya.Sanatci.Length > 0 ? $"{_ad.Text}\n{_medya.Sanatci}" : _ad.Text;
            _serit.ToolTip = ipucu;
            UcYaz(_medya.Oran, ipucu);
            if (!_sesYazisi.IsEnabled) AltYaz(_medya.Sanatci);
            foreach (var d in _oynatlar)
            {
                ((TextBlock)d.Content).Text = _medya.Caliyor ? "\uE769" : "\uE768";
                SimgeOrtala.Yap((TextBlock)d.Content, dolu: true);
                Adla(d, _medya.Caliyor ? Dil.C("Duraklat") : Dil.C("Oynat"));
            }
            if (_sonKapak != _medya.Kapak)
            {
                _kapak.ImageSource = _sonKapak = _medya.Kapak;
                if (_pikap is not null) _pikap.Kapak = _sonKapak;
                _renk.Background = _sonKapak is BitmapSource r && Moduller.DalgaModulu.Canli(r) is { } f ? new LinearGradientBrush(f.Color, Color.FromArgb(0, f.Color.R, f.Color.G, f.Color.B), 0) : null;
            }
        }
        Gorun();
        SaateBak();
        if (!_medya.Var) return;
        var (once, sarki) = (_sarki, _medya.Baslik + "\n" + _medya.Sanatci);
        _sarki = sarki;
        // Saklıyken şarkı değişince adı kısa süre görünür, sonra kutu yine ucuna çekilir.
        if (once is not null && once != sarki && Kutu.Sakli(Bicim) && _medya.Baslik.Length > 0) KisaSureAc(KutuIci.Serbest, 1, AdSuresi);
        await _soz.Yaz(_medya);
        if (_soz.Var == _sozVar) return;
        _sozVar = _soz.Var;
        SozYerlestir();
        SaateBak();
        YereBak();
    }

    private void SozYerlestir()
    {
        _sozYazisi.Visibility = _koseSozu.Visibility = _sozVar ? Visibility.Visible : Visibility.Collapsed;
        _sozGolgesi.Visibility = _sozVar && !Ayar.Plak ? Visibility.Visible : Visibility.Collapsed;
        _plakAdi.Visibility = _sozVar ? Visibility.Collapsed : Visibility.Visible;
        if (Ayar.Plak) _koseSozu.SetResourceReference(TextBlock.ForegroundProperty, "Metin"); else _koseSozu.Foreground = Brushes.White;
    }

    private void AltYaz(string metin)
    {
        _sanatci.Text = _koseSanatci.Text = metin;
        _koseSanatci.Visibility = _sanatci.Visibility = metin.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Gizliyken veya şarkı duruyorken uyanmaya gerek yok; söz akarken daha sık bakılır.</summary>
    private void SaateBak()
    {
        var calisir = Gorunur && _medya.Caliyor;
        _saat.Interval = _sozVar ? Sik : Seyrek;
        _saat.IsEnabled = calisir;
        if (_pikap is { } p)
        {
            p.Caliyor = calisir;
            p.Don(calisir && Ayar.Plak && Kutu.Koseli(Bicim));
        }
        if (Gorunur) IlerlemeyiYaz();
    }

    private void IlerlemeyiYaz()
    {
        var oran = _medya.Oran;
        foreach (var c in _cizgiler) c.Yaz(oran, _medya.Izin.Konum);
        UcYaz(oran, _serit.ToolTip as string ?? "");
        if (_pikap is not null) _pikap.Oran = oran ?? 0;
        if (!_sozVar) return;
        _soz.Yer(_medya);
        if (_sozYazisi.Text == _soz.Simdiki) return;
        _sozYazisi.Text = _koseSozu.Text = _soz.Simdiki;
        var a = Solma(1, 260);
        a.From = 0.2;
        _sozYazisi.BeginAnimation(OpacityProperty, a);
        if (!IsMouseOver) _koseSozu.BeginAnimation(OpacityProperty, a);
    }

    private void Gez(double oran)
    {
        if (_medya.Yer is { } y && _medya.Izin.Konum) _medya.Git(TimeSpan.FromSeconds(y.Sure.TotalSeconds * oran));
    }

    private static TextBlock Nota(double boy)
    {
        var n = new TextBlock { Text = "\uE8D6", FontSize = boy, Opacity = 0.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        n.SetResourceReference(TextBlock.FontFamilyProperty, "Simgeler");
        return n;
    }

    private Grid Kapak(double boy, Thickness pay) => new()
    {
        Width = boy, Height = boy, Margin = pay,
        Children = { new Border { Kose = 12, Background = Palet.OrtuFircasi(30) }, Nota(20), new Border { Kose = 12, Background = _kapak } },
    };

    private Button Oynat(double simge, double en = 32) { var d = Dugme("\uE768", Dil.C("Oynat"), _medya.CalDuraklat, simge, en); _oynatlar.Add(d); return d; }
    private Button OncekiDugme(double en = 32) => Dugme("\uE892", Dil.C("Önceki"), _medya.Onceki, 14, en);
    private Button SonrakiDugme(double en = 32) => Dugme("\uE893", Dil.C("Sonraki"), _medya.Sonraki, 14, en);
    private Button Birakan() { var d = Dugme("\uE77A", Dil.C("Sabitlemeyi kaldır"), Kapat, 13); d.Opacity = 0.7; return d; }
    private SarkiCizgisi Cizgi(Thickness pay, bool beyaz = false) { var c = new SarkiCizgisi(beyaz, Gez) { Margin = pay }; _cizgiler.Add(c); return c; }

    private Grid SerbestKur()
    {
        var (kapak, dugmeler) = (Kapak(KapakBoyu, new Thickness(7, 0, 10, 0)), new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 8, 0),
            Children = { OncekiDugme(), Oynat(18), SonrakiDugme(), Birakan() },
        });
        DockPanel.SetDock(kapak, Dock.Left);
        DockPanel.SetDock(dugmeler, Dock.Right);
        var ust = new Grid { Height = 58, VerticalAlignment = VerticalAlignment.Top, Children = { new DockPanel { Children = { kapak, dugmeler, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _ad, _sanatci } } } } } };
        (_sozYazisi.Margin, _sozYazisi.VerticalAlignment) = (new Thickness(18, 0, 18, 10), VerticalAlignment.Bottom);
        return new Grid { Children = { Zemin(_renk, KutuIci.Serbest), ust, _sozYazisi, Cizgi(new Thickness(18, 0, 18, 0)) } };
    }

    /// <summary>Kare kapak veya dönen plak. Ad ve düğmeler imleç gelince üstünde belirir.</summary>
    private Grid KoseKur()
    {
        var golge = new Border { Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(130, 0, 0, 0), new Point(0, 0.8), new Point(0, 1)), IsHitTestVisible = false };
        foreach (var u in (UIElement[])[Zemin(new Border { Background = Palet.OrtuFircasi(30) }, KutuIci.Kose), Nota(40), Zemin(new Border { Background = _kapak }, KutuIci.Kose), Zemin(golge, KutuIci.Kose), Zemin(_sozGolgesi, KutuIci.Kose)]) _kapakYuzu.Children.Add(u);
        (_plakAdi.Margin, _plakAdi.VerticalAlignment, _plakAdi.HorizontalAlignment) = (new Thickness(14, 0, 14, 15), VerticalAlignment.Bottom, HorizontalAlignment.Center);
        _plakYuzu.Children.Add(_plakAdi);
        (_koseSozu.Margin, _koseSozu.VerticalAlignment, _koseSozu.HorizontalAlignment) = (new Thickness(12, 0, 12, 15), VerticalAlignment.Bottom, HorizontalAlignment.Center);
        (_koseSozu.TextWrapping, _koseSozu.TextAlignment, _koseSozu.MaxHeight, _koseSozu.IsHitTestVisible) = (TextWrapping.Wrap, TextAlignment.Center, 36, false);

        var cik = Birakan();
        (cik.HorizontalAlignment, cik.VerticalAlignment, cik.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(6));
        var dugmeler = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { OncekiDugme(40), Oynat(24, 40), SonrakiDugme(40) } };
        foreach (var d in (Button[])[cik, .. dugmeler.Children.OfType<Button>()]) d.Foreground = Brushes.White;
        var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(14, 0, 14, 15), Children = { _koseAdi, _koseSanatci } };
        System.Windows.Documents.TextElement.SetForeground(yazi, Brushes.White);
        foreach (var u in (UIElement[])[Zemin(new Border { Background = new SolidColorBrush(Color.FromArgb(178, 0, 0, 0)) }, KutuIci.Kose), dugmeler, cik, yazi]) _koseOrtu.Children.Add(u);
        return new Grid { Children = { _kapakYuzu, _plakYuzu, _koseSozu, _koseOrtu, Cizgi(new Thickness(18, 0, 18, 2), beyaz: true) } };
    }

    /// <summary>Kenardaki dikey şerit: üstte kapak, altında düğmeler.</summary>
    private Grid SeritKur() => new()
    {
        Children = { new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Children = { Kapak(KapakBoyu, new Thickness(0, 7, 0, 12)), OncekiDugme(), Oynat(18), SonrakiDugme(), Birakan() } } },
    };

    private static TextBlock Yazi(FontWeight kalinlik, double opaklik) => new() { Boy = 13, FontWeight = kalinlik, Opacity = opaklik, TextTrimming = TextTrimming.CharacterEllipsis };
}

/// <summary>Şarkının ilerleme çizgisi. Üstüne gelince kalınlaşır; tıklanınca veya sürüklenince şarkı oraya gider.</summary>
internal sealed class SarkiCizgisi : Grid
{
    private const double Alan = 14;
    private readonly ScaleTransform _oran = new(0, 1);
    private readonly Border _iz = new() { CornerRadius = new CornerRadius(1), Background = Palet.OrtuFircasi(40) }, _dolu = new() { CornerRadius = new CornerRadius(1) };
    private readonly Grid _cizgi = new() { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4) };
    private readonly Action<double> _git;
    private double? _secilen;

    public SarkiCizgisi(bool beyaz, Action<double> git)
    {
        _git = git;
        (_dolu.RenderTransform, _dolu.RenderTransformOrigin) = (_oran, new Point(0, 0));
        // Vurgu rengi kapaktan gelir; kapağın üstünde görünmez, orada çizgi beyazdır.
        if (beyaz) _dolu.Background = Brushes.White; else _dolu.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        _cizgi.Children.Add(_iz);
        _cizgi.Children.Add(_dolu);
        Children.Add(_cizgi);
        (Height, VerticalAlignment, Background, IsHitTestVisible) = (Alan, VerticalAlignment.Bottom, Brushes.Transparent, false);
        MouseEnter += (_, _) => _cizgi.Height = 4;
        MouseLeave += (_, _) => { if (_secilen is null) _cizgi.Height = 2; };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; CaptureMouse(); Sec(e); };
        MouseMove += (_, e) => { if (_secilen is not null) { e.Handled = true; Sec(e); } };
        MouseLeftButtonUp += (_, e) => { if (_secilen is not { } o) return; e.Handled = true; _secilen = null; ReleaseMouseCapture(); _git(o); };
        LostMouseCapture += (_, _) => { _secilen = null; if (!IsMouseOver) _cizgi.Height = 2; };
    }

    private void Sec(MouseEventArgs e) => _oran.ScaleX = (_secilen = Math.Clamp(e.GetPosition(this).X / Math.Max(1, ActualWidth), 0, 1)).Value;

    public void Yaz(double? oran, bool gezilir)
    {
        Visibility = oran is null ? Visibility.Collapsed : Visibility.Visible;
        IsHitTestVisible = gezilir;
        Cursor = gezilir ? Cursors.Hand : null;
        if (_secilen is null) _oran.ScaleX = oran ?? 0;
    }
}
