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
            Sarki.Text = string.IsNullOrWhiteSpace(b.Title) ? "Adsız" : b.Title;
            Sanatci.Text = b.Artist;
            var kapak = b.Thumbnail is null ? null : await KapakAl(b.Thumbnail);
            if (surum == _surum) Kapak.ImageSource = kapak;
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

    private void DurumuYaz()
    {
        if (_oturum?.GetPlaybackInfo() is not { } b) return;
        var caliyor = b.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        OynatSimgesi.Text = caliyor ? "\uE769" : "\uE768";
        AutomationProperties.SetName(Oynat, caliyor ? "Duraklat" : "Oynat");
        Oynat.IsEnabled = b.Controls.IsPlayPauseToggleEnabled || b.Controls.IsPlayEnabled || b.Controls.IsPauseEnabled;
        Onceki.IsEnabled = b.Controls.IsPreviousEnabled;
        Sonraki.IsEnabled = b.Controls.IsNextEnabled;
        Konum.IsEnabled = b.Controls.IsPlaybackPositionEnabled;
        if (caliyor) _saniye.Start(); else _saniye.Stop();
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
        Konum.Value = konum / _sure;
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
