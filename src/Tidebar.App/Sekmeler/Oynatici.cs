using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Windows.Media;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

// Müzik sekmesiyle büyük modun ortak parçaları.

/// <summary>Karıştır, önceki, oynat, sonraki ve tekrarla. Videoda karıştır ve tekrarın yerini on saniye geri ve ileri alır.</summary>
internal sealed class OynaticiDugmeleri : StackPanel
{
    private readonly Button _karistir, _geri, _onceki, _oynat, _sonraki, _ileri, _tekrar;

    public OynaticiDugmeleri(Medya m, double boyut)
    {
        Orientation = Orientation.Horizontal;
        _karistir = Simge("\uE8B1", Dil.C("Karıştır"), m.Karistir, boyut);
        _geri = Saniye("-10", Dil.C("On saniye geri"), () => m.Atla(-10));
        _onceki = Simge("\uE892", Dil.C("Önceki"), m.Onceki, boyut);
        _oynat = Simge("\uE768", Dil.C("Oynat"), m.CalDuraklat, boyut * 1.25);
        _oynat.Style = Kaynak<Style>("OynatDugmesi");
        _oynat.Margin = new Thickness(boyut * 0.16, 0, boyut * 0.16, 0);
        _sonraki = Simge("\uE893", Dil.C("Sonraki"), m.Sonraki, boyut);
        _ileri = Saniye("+10", Dil.C("On saniye ileri"), () => m.Atla(10));
        _tekrar = Simge("\uE8EE", Dil.C("Tekrarla"), m.TekrarCevir, boyut);
        foreach (var d in (Button[])[_karistir, _onceki, _geri, _oynat, _ileri, _sonraki, _tekrar]) { d.VerticalAlignment = VerticalAlignment.Center; Children.Add(d); }

        Button Saniye(string yazi, string ad, Action yap)
        {
            var d = Simge("", ad, yap, boyut);
            d.Content = new TextBlock { Text = yazi.Replace('-', '\u2212'), FontSize = boyut * 0.4, FontWeight = FontWeights.SemiBold };
            return d;
        }
    }

    public void Yaz(Medya m)
    {
        var atla = m.Atlanir;
        Goster(_geri, atla);
        Goster(_ileri, atla);
        Goster(_karistir, m.Izin.Karistir && !atla);
        Goster(_tekrar, m.Izin.Tekrar && !atla);
        (_oynat.IsEnabled, _onceki.IsEnabled, _sonraki.IsEnabled) = (m.Izin.Oynat, m.Izin.Onceki, m.Izin.Sonraki);
        Yaz(_oynat, m.Caliyor ? "\uE769" : "\uE768", m.Caliyor ? Dil.C("Duraklat") : Dil.C("Oynat"));
        Ortala((TextBlock)_oynat.Content);
        Yaz(_karistir, "\uE8B1", m.Karisik ? Dil.C("Karıştırmayı kapat") : Dil.C("Karıştır"));
        Yaz(_tekrar, m.Tekrar == MediaPlaybackAutoRepeatMode.Track ? "\uE8ED" : "\uE8EE", m.Tekrar switch
        {
            MediaPlaybackAutoRepeatMode.None => Dil.C("Listeyi tekrarla"),
            MediaPlaybackAutoRepeatMode.List => Dil.C("Bu şarkıyı tekrarla"),
            _ => Dil.C("Tekrarı kapat"),
        });
        Renk(_karistir, m.Karisik);
        Renk(_tekrar, m.Tekrar != MediaPlaybackAutoRepeatMode.None);

        static void Goster(Button d, bool g) => d.Visibility = g ? Visibility.Visible : Visibility.Collapsed;
        static void Yaz(Button d, string simge, string ad)
        {
            ((TextBlock)d.Content).Text = simge;
            d.ToolTip = ad;
            AutomationProperties.SetName(d, ad);
        }
        // Oynat ve duraklat simgesi harf kutusunun ortasında durmaz; yuvarlağın içinde bu belli olur.
        static void Ortala(TextBlock t)
        {
            t.Text = (string)new DoluSimge().Convert(t.Text, typeof(string), null, System.Globalization.CultureInfo.InvariantCulture);
            var y = new FormattedText(t.Text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.Black, 1);
            var s = y.BuildGeometry(default).Bounds;
            if (!s.IsEmpty) t.RenderTransform = new TranslateTransform(y.WidthIncludingTrailingWhitespace / 2 - (s.Left + s.Width / 2), 0);
        }
        static void Renk(Button d, bool acik)
        {
            var t = (TextBlock)d.Content;
            t.Opacity = acik ? 1 : 0.6;
            if (acik) t.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu"); else t.ClearValue(TextBlock.ForegroundProperty);
        }
    }
}

/// <summary>Dalgalı ilerleme çizgisi, geçen ve toplam süre. Sürüklenince şarkıda oraya gider.</summary>
internal sealed class OynaticiCizgisi : DockPanel
{
    private readonly DalgaliCizgi _cizgi = new() { Margin = new Thickness(6, 0, 6, 0) };
    private readonly Slider _konum;
    private readonly TextBlock _gecen, _toplam;
    private TimeSpan _sure;

    public OynaticiCizgisi(Medya m, double yazi = 12)
    {
        (_gecen, _toplam) = (Yazi("", yazi), Yazi("", yazi));
        _konum = new Slider { Maximum = 1, Style = Kaynak<Style>("SeffafKaydirici") };
        AutomationProperties.SetName(_konum, Dil.C("Şarkıdaki yer"));
        _konum.PreviewMouseLeftButtonUp += (_, _) => m.Git(_konum.Value * _sure);
        (_gecen.MinWidth, _toplam.MinWidth, _gecen.Opacity, _toplam.Opacity, _toplam.TextAlignment) = (yazi * 3.2, yazi * 3.2, 0.8, 0.8, TextAlignment.Right);
        SetDock(_toplam, Dock.Right);
        Children.Add(_gecen);
        Children.Add(_toplam);
        Children.Add(new Grid { Children = { _cizgi, _konum } });
    }

    public Brush? Renk { set => _cizgi.Renk = value; }

    public void Yaz(Medya m)
    {
        _cizgi.Caliyor = m.Caliyor;
        _konum.IsEnabled = m.Izin.Konum;
        if (_konum.IsMouseCaptureWithin) return;
        // Canlı yayın gibi süresi bilinmeyen içerikte çubuk yanlış bilgi verirdi.
        Visibility = m.Yer is null ? Visibility.Hidden : Visibility.Visible;
        if (m.Yer is not { } y) return;
        _sure = y.Sure;
        _konum.Value = _cizgi.Oran = y.Konum / y.Sure;
        (_gecen.Text, _toplam.Text) = (Sayac.Bicim(y.Konum, yukari: false), Sayac.Bicim(y.Sure, yukari: false));
    }
}

/// <summary>Pikap. Tıklayınca çalan uygulama öne gelir, üstünde tekerlek yalnızca o uygulamanın sesini değiştirir.</summary>
internal sealed class PlakDugmesi : Button
{
    private const double SesAdimi = 0.04;
    private readonly Pikap _plak = new();
    private readonly Medya _m;
    private string _sarki = "", _ad = "";
    private double _bekleyen;
    private bool _yaziyor;

    /// <summary>Değişen sesin yazısı.</summary>
    public event Action<string>? SesYazisi;
    public Pikap Plak => _plak;

    public PlakDugmesi(Baglam b, Medya m)
    {
        _m = m;
        (Style, Tag, Focusable) = (Kaynak<Style>("CiplakDugme"), AdaPenceresi.TekerlekSahibi, true);
        Content = new Viewbox { Child = _plak, StretchDirection = StretchDirection.DownOnly };
        Click += (_, _) => { if (m.Kimlik.Length > 0) MedyaKaynagi.OneGetir(b, m.Kimlik, m.Baslik); };
        MouseWheel += (_, e) => { e.Handled = true; _bekleyen += SesAdimi * e.Delta / 120; SesiYaz(b); };
    }

    public void Uygulama(string ad)
    {
        if (_ad == ad) return;
        _ad = ad;
        ToolTip = Dil.B($"{ad} uygulamasını aç. Tekerlek yalnızca onun sesini değiştirir.");
        AutomationProperties.SetName(this, Dil.B($"{ad} uygulamasını aç"));
    }

    // Hızlı çevirince her adım ayrı ayrı değil, biriken toplamıyla yazılır.
    private async void SesiYaz(Baglam b)
    {
        if (_yaziyor || _m.Kimlik.Length == 0) return;
        _yaziyor = true;
        try
        {
            while (_bekleyen != 0)
            {
                var fark = _bekleyen;
                _bekleyen = 0;
                var d = await MedyaKaynagi.SesDegistir(b, _m.Kimlik, fark);
                SesYazisi?.Invoke(d is { } s ? Dil.B($"{_ad} sesi %{s * 100:0}") : Dil.C("Bu uygulamanın sesi şu an ayrı ayarlanamıyor"));
                if (d is null) _bekleyen = 0;
            }
        }
        finally { _yaziyor = false; }
    }

    public void Yaz(Medya m)
    {
        // Oynatıcı kapağı şarkı adından sonra verebilir; plak yalnızca şarkı değişince değişir.
        if (m.KapakSarkisi != _sarki)
        {
            var ilk = _sarki.Length == 0 || m.KapakSarkisi.Length == 0;
            _sarki = m.KapakSarkisi;
            if (ilk) _plak.Kapak = m.Kapak; else _plak.PlakDegistir(m.Kapak);
        }
        else _plak.Kapak = m.Kapak;
        _plak.Caliyor = m.Caliyor;
        _plak.Don(m.Caliyor && IsVisible);
        Yer(m);
    }

    public void Yer(Medya m) => _plak.Oran = m.Oran ?? 0;

    /// <summary>Yeniden görününce ilk şarkı hareketsiz gelsin.</summary>
    public void Sifirla() { _sarki = ""; _plak.Don(false); }
}

/// <summary>Söz klasöründeki .lrc dosyasından akan sözler. Dosya yoksa görünmez.</summary>
internal sealed class SozYazisi : StackPanel
{
    private readonly TextBlock _simdi, _sonra;
    private IReadOnlyList<SarkiSozu.Satir> _soz = [];
    private string _sarki = "";

    public SozYazisi(double boyut, HorizontalAlignment yasla)
    {
        (_simdi, _sonra) = (Yazi("", boyut, kalin: true), Yazi("", boyut, soluk: true));
        (_simdi.HorizontalAlignment, _sonra.HorizontalAlignment, Visibility) = (yasla, yasla, Visibility.Collapsed);
        Children.Add(_simdi);
        Children.Add(_sonra);
    }

    public bool Var => _soz.Count > 0;
    public bool TekSatir { set => _sonra.Visibility = value ? Visibility.Collapsed : Visibility.Visible; }

    public async Task Yaz(Medya m)
    {
        var sarki = m.Baslik + "\n" + m.Sanatci;
        if (sarki != _sarki)
        {
            _sarki = sarki;
            var (sanatci, ad) = (m.Sanatci, m.Baslik);
            var soz = await Task.Run(() => Oku(sanatci, ad));
            if (sarki != _sarki) return;
            _soz = soz;
            Visibility = Var ? Visibility.Visible : Visibility.Collapsed;
        }
        Yer(m);
    }

    public void Yer(Medya m)
    {
        if (!Var || m.Yer is not { } y) return;
        var n = SarkiSozu.Simdiki(_soz, y.Konum);
        _simdi.Text = n < 0 || _soz[n].Metin.Length == 0 ? "♪" : _soz[n].Metin;
        _sonra.Text = n + 1 < _soz.Count ? _soz[n + 1].Metin : "";
    }

    private static IReadOnlyList<SarkiSozu.Satir> Oku(string sanatci, string sarki)
    {
        try { return SarkiSozu.Bul(Yollar.Varsayilan.SarkiSozleri, sanatci, sarki) is { } d && new FileInfo(d).Length < 512 * 1024 ? SarkiSozu.Oku(File.ReadAllText(d)) : []; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return []; }
    }
}

/// <summary>Çalan uygulamalar. Birden çoksa tıklanan yönetilir, seçili olana yeniden tıklamak seçimi bırakır.</summary>
internal sealed class KaynakSatiri(Baglam b, double yaziBoyu = 12) : StackPanel
{
    private string _yazilan = "";

    public async void Yaz(Medya m, Action<string> adi)
    {
        var l = m.Kaynaklar;
        var yeni = $"{string.Join('\n', l)}|{m.Kimlik}|{MedyaKaynagi.Secili}";
        if (yeni == _yazilan) return;
        _yazilan = yeni;
        var uygulamalar = new List<MedyaUygulamasi>();
        foreach (var k in l) uygulamalar.Add(await MedyaKaynagi.Tani(b, k));
        if (yeni != _yazilan) return;
        Orientation = Orientation.Horizontal;
        Children.Clear();
        foreach (var u in uygulamalar)
        {
            var simdiki = u.Kimlik == m.Kimlik;
            if (simdiki) adi(u.Ad);
            var ic = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
            if (u.Ikon is not null) ic.Children.Add(new Image { Source = u.Ikon, Width = yaziBoyu * 1.34, Height = yaziBoyu * 1.34 });
            if (simdiki || u.Ikon is null)
            {
                var ad = Yazi(u.Ad, yaziBoyu);
                (ad.Margin, ad.MaxWidth) = (new Thickness(u.Ikon is null ? 0 : 6, 0, 0, 0), yaziBoyu * 9);
                ic.Children.Add(ad);
            }
            // Tek uygulamada seçecek bir şey yoktur; yalnızca nereden çaldığı yazar.
            if (uygulamalar.Count == 1) { ic.Margin = new Thickness(0); ic.Opacity = 0.8; Children.Add(ic); continue; }
            var secili = u.Kimlik == MedyaKaynagi.Secili;
            var ipucu = secili ? Dil.C("Seçimi bırak, en son çalan gelsin") : Dil.B($"{u.Ad} yönetilsin");
            var d = new Button { Style = Kaynak<Style>("SimgeDugmesi"), Width = double.NaN, Height = yaziBoyu * 2.2, Content = ic, ToolTip = ipucu, Opacity = simdiki ? 1 : 0.65 };
            AutomationProperties.SetName(d, ipucu);
            d.Click += (_, _) => MedyaKaynagi.Sec(secili ? null : u.Kimlik);
            var kutu = new Border { Kose = 10, Child = d, Margin = new Thickness(0, 0, 4, 0) };
            if (simdiki) kutu.SetResourceReference(Border.BackgroundProperty, "Ortu2E");
            Children.Add(kutu);
        }
    }
}
