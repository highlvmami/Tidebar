using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.Core;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Oturum = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Tidebar.App.Sekmeler;

/// <summary>Windows'un bildirdiği çalan medya: Spotify, tarayıcı, oynatıcılar. Yalnızca sekme görünürken dinler.</summary>
internal sealed partial class MuzikIcerik : UserControl
{
    private readonly DispatcherTimer _saniye = new() { Interval = TimeSpan.FromSeconds(1) };
    private Yonetici? _yonetici;
    private Oturum? _oturum;
    private TimeSpan _sure;
    private int _surum;
    private System.Windows.Media.Animation.AnimationClock? _donus;
    private IReadOnlyList<SarkiSozu.Satir> _soz = [];

    /// <summary>Şu an çalan şarkı, dinlemeye başlamadan bir kez sorar.</summary>
    public static async Task<(string? Sarki, string Sanatci)> Calan()
    {
        try
        {
            var y = await Yonetici.RequestAsync();
            if (y.GetCurrentSession() is not { } o || await o.TryGetMediaPropertiesAsync() is not { } b || string.IsNullOrWhiteSpace(b.Title)) return (null, "");
            return (b.Title, string.IsNullOrWhiteSpace(b.Artist) ? Dil.C("Çalıyor") : b.Artist);
        }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { return (null, ""); }
    }

    public MuzikIcerik()
    {
        InitializeComponent();
        _saniye.Tick += (_, _) => KonumuYaz();
        IsVisibleChanged += async (_, _) => { if (IsVisible) await Dinle(); else Birak(); };
        Unloaded += (_, _) => Birak();
    }

    private async Task Dinle()
    {
        try { _yonetici ??= await Yonetici.RequestAsync(); }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { return; }
        if (!IsVisible) return;
        _yonetici.CurrentSessionChanged -= OturumDegisti;
        _yonetici.CurrentSessionChanged += OturumDegisti;
        OturumuAl();
    }

    private void Birak()
    {
        _saniye.Stop();
        Cevir(false);
        if (_yonetici is not null) _yonetici.CurrentSessionChanged -= OturumDegisti;
        OturumuBirak();
    }

    private void OturumuBirak()
    {
        if (_oturum is null) return;
        _oturum.MediaPropertiesChanged -= SarkiDegisti;
        _oturum.PlaybackInfoChanged -= DurumDegisti;
        _oturum.TimelinePropertiesChanged -= KonumDegisti;
        _oturum = null;
    }

    private void OturumuAl()
    {
        OturumuBirak();
        _oturum = _yonetici?.GetCurrentSession();
        Dolu.Visibility = _oturum is null ? Visibility.Collapsed : Visibility.Visible;
        Bos.Visibility = _oturum is null ? Visibility.Visible : Visibility.Collapsed;
        if (_oturum is null) { _saniye.Stop(); return; }
        _oturum.MediaPropertiesChanged += SarkiDegisti;
        _oturum.PlaybackInfoChanged += DurumDegisti;
        _oturum.TimelinePropertiesChanged += KonumDegisti;
        _ = SarkiyiYaz();
        DurumuYaz();
    }

    // Olaylar başka iş parçacığından gelir; o arada sekme kapanmış olabilir.
    private void OturumDegisti(Yonetici s, CurrentSessionChangedEventArgs e) => Arayuzde(OturumuAl);
    private void SarkiDegisti(Oturum s, MediaPropertiesChangedEventArgs e) => Arayuzde(() => _ = SarkiyiYaz());
    private void DurumDegisti(Oturum s, PlaybackInfoChangedEventArgs e) => Arayuzde(DurumuYaz);
    private void KonumDegisti(Oturum s, TimelinePropertiesChangedEventArgs e) => Arayuzde(KonumuYaz);

    private void Arayuzde(Action i) => Dispatcher.InvokeAsync(() => { if (IsVisible) i(); });

    private async Task SarkiyiYaz()
    {
        var surum = ++_surum;
        try
        {
            if (_oturum is not { } o || await o.TryGetMediaPropertiesAsync() is not { } b || surum != _surum) return;
            Sarki.Text = string.IsNullOrWhiteSpace(b.Title) ? Dil.C("Adsız") : b.Title;
            Sanatci.Text = b.Artist;
            var kapak = b.Thumbnail is null ? null : await KapakAl(b.Thumbnail);
            if (surum != _surum) return;
            Kapak.ImageSource = kapak;
            Boya(kapak);
            var (ad, sanatci) = (b.Title ?? "", b.Artist ?? "");
            var soz = await Task.Run(() => SozOku(sanatci, ad));
            if (surum != _surum) return;
            _soz = soz;
            _saniye.Interval = TimeSpan.FromMilliseconds(_soz.Count > 0 ? 250 : 1000);
            Sozler.Visibility = _soz.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            KonumuYaz();
        }
        // Oynatıcı tam o anda kapanmış olabilir.
        catch (COMException) { }
    }

    internal static async Task<BitmapImage?> KapakAl(IRandomAccessStreamReference kaynak)
    {
        try
        {
            using var akis = await kaynak.OpenReadAsync();
            using var bellek = new MemoryStream();
            await akis.AsStreamForRead().CopyToAsync(bellek);
            bellek.Position = 0;
            var r = new BitmapImage();
            r.BeginInit();
            r.CacheOption = BitmapCacheOption.OnLoad;
            r.DecodePixelWidth = 176;
            r.StreamSource = bellek;
            r.EndInit();
            r.Freeze();
            return r;
        }
        // Resmi başka uygulama veriyor: bozuk, boş veya tanınmayan biçimde olabilir. Kapaksız da çalışır.
        catch (Exception) { return null; }
    }

    private static IReadOnlyList<SarkiSozu.Satir> SozOku(string sanatci, string sarki)
    {
        try { return SarkiSozu.Bul(Yollar.Varsayilan.SarkiSozleri, sanatci, sarki) is { } d && new FileInfo(d).Length < 512 * 1024 ? SarkiSozu.Oku(File.ReadAllText(d)) : []; }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return []; }
    }

    /// <summary>Kartın zemini ve dalgası kapağın rengini alır. Kapak yoksa temanın rengi kalır.</summary>
    private void Boya(BitmapImage? kapak)
    {
        var renk = kapak is null ? null : Moduller.DalgaModulu.Canli(kapak);
        Cizgi.Renk = renk;
        if (renk is not null)
            Renkli.Background = new System.Windows.Media.LinearGradientBrush(renk.Color, System.Windows.Media.Color.FromArgb(0, renk.Color.R, renk.Color.G, renk.Color.B), 35);
        Renkli.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(renk is null ? 0 : 0.34, Gorsel.Hareket.Acilis));
    }

    /// <summary>Durunca plak olduğu açıda kalır.</summary>
    private void Cevir(bool don)
    {
        if (!don || Render.AnimasyonMotoru.HareketAzalt) { _donus?.Controller?.Pause(); return; }
        if (_donus is null)
        {
            var a = new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(14)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(a, 30);
            _donus = a.CreateClock();
            PlakDonus.ApplyAnimationClock(System.Windows.Media.RotateTransform.AngleProperty, _donus);
        }
        else _donus.Controller?.Resume();
    }

    private void DurumuYaz()
    {
        if (_oturum?.GetPlaybackInfo() is not { } b) return;
        var caliyor = b.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        OynatSimgesi.Text = caliyor ? "\uE769" : "\uE768";
        AutomationProperties.SetName(Oynat, caliyor ? Dil.C("Duraklat") : Dil.C("Oynat"));
        Oynat.IsEnabled = b.Controls.IsPlayPauseToggleEnabled || b.Controls.IsPlayEnabled || b.Controls.IsPauseEnabled;
        Onceki.IsEnabled = b.Controls.IsPreviousEnabled;
        Sonraki.IsEnabled = b.Controls.IsNextEnabled;
        Konum.IsEnabled = b.Controls.IsPlaybackPositionEnabled;
        if (caliyor) _saniye.Start(); else _saniye.Stop();
        Cizgi.Caliyor = caliyor;
        Cevir(caliyor);
        KonumuYaz();
    }

    private void KonumuYaz()
    {
        if (_oturum is null || Konum.IsMouseCaptureWithin || _oturum.GetTimelineProperties() is not { } z) return;
        _sure = z.EndTime - z.StartTime;
        // Canlı yayın gibi süresi bilinmeyen içerikte çubuk yanlış bilgi verirdi.
        Ilerleme.Visibility = _sure > TimeSpan.Zero ? Visibility.Visible : Visibility.Hidden;
        if (_sure <= TimeSpan.Zero) return;
        var konum = z.Position - z.StartTime;
        var durum = _oturum.GetPlaybackInfo();
        // Oynatıcılar konumu seyrek bildirir; aradaki süre hesaplanır.
        if (durum?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            konum += (DateTimeOffset.Now - z.LastUpdatedTime) * (durum.PlaybackRate ?? 1);
        konum = TimeSpan.FromSeconds(Math.Clamp(konum.TotalSeconds, 0, _sure.TotalSeconds));
        Konum.Value = Cizgi.Oran = konum / _sure;
        if (_soz.Count > 0)
        {
            var n = SarkiSozu.Simdiki(_soz, konum);
            Soz.Text = n < 0 || _soz[n].Metin.Length == 0 ? "♪" : _soz[n].Metin;
            SonrakiSoz.Text = n + 1 < _soz.Count ? _soz[n + 1].Metin : "";
        }
        Gecen.Text = Sayac.Bicim(konum, yukari: false);
        Toplam.Text = Sayac.Bicim(_sure, yukari: false);
    }

    private async void KonumBirakildi(object s, MouseButtonEventArgs e)
    {
        var hedef = Konum.Value * _sure;
        await Komut(o => o.TryChangePlaybackPositionAsync((o.GetTimelineProperties().StartTime + hedef).Ticks).AsTask());
    }

    private async void OncekiTikla(object s, RoutedEventArgs e) => await Komut(o => o.TrySkipPreviousAsync().AsTask());
    private async void SonrakiTikla(object s, RoutedEventArgs e) => await Komut(o => o.TrySkipNextAsync().AsTask());
    private async void OynatTikla(object s, RoutedEventArgs e) => await Komut(o => o.TryTogglePlayPauseAsync().AsTask());

    private async Task Komut(Func<Oturum, Task<bool>> komut)
    {
        if (_oturum is not { } o) return;
        try { await komut(o); }
        catch (COMException) { }
    }
}
