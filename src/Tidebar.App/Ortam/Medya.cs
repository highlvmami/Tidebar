using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.Core;
using Windows.Media;
using Windows.Media.Control;
using Durumu = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
using Oturum = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Tidebar.App.Ortam;

/// <summary>Oynatıcının o an izin verdiği işler.</summary>
internal sealed record MedyaIzni(bool Oynat = false, bool Onceki = false, bool Sonraki = false, bool Konum = false, bool Karistir = false, bool Tekrar = false);

/// <summary>Çalan medyanın durumu ve düğmeleri. Müzik sekmesi, sabit oynatıcı, büyük mod ve dock kullanır.</summary>
internal sealed class Medya : IDisposable
{
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private Yonetici? _yonetici;
    private Oturum? _oturum;
    private bool _durdu, _video;

    public event Action? Degisti;
    /// <summary>Oynatıcı şarkının yerini bildirdi. Yalnızca <see cref="Ayrinti"/> istenince gelir.</summary>
    public event Action? KonumDegisti;
    public bool Var => _oturum is not null;
    /// <summary>İlk bakış bitti; öncesinde çalan bir şey olup olmadığı bilinmez.</summary>
    public bool Hazir { get; private set; }
    public bool Caliyor { get; private set; }
    /// <summary>Şarkının kapağı hangi ende alınsın. Kapak büyük olabildiği için yalnızca gösteren ister.</summary>
    public int KapakEni { get; init; }
    public bool Ayrinti { get; init; }
    public BitmapImage? Kapak { get; private set; }
    /// <summary>Kapağın ait olduğu şarkı; şarkı değişince kapak biraz sonra gelir.</summary>
    public string KapakSarkisi { get; private set; } = "";
    public string Kimlik { get; private set; } = "";
    public IReadOnlyList<string> Kaynaklar => MedyaKaynagi.Hepsi(_yonetici);
    public MedyaIzni Izin { get; private set; } = new();
    public bool Karisik { get; private set; }
    public MediaPlaybackAutoRepeatMode Tekrar { get; private set; }
    public bool Atlanir => Izin.Konum && MedyaUygulama.Atlanir(_video, Kapak?.PixelWidth ?? 0, Kapak?.PixelHeight ?? 0, Yer?.Sure ?? default);

    /// <summary>Şarkının neresinde olunduğu ve süresi. Canlı yayın gibi süresi bilinmeyen içerikte null.</summary>
    public (TimeSpan Konum, TimeSpan Sure)? Yer
    {
        get
        {
            try
            {
                if (_oturum?.GetTimelineProperties() is not { } z || z.EndTime <= z.StartTime) return null;
                var (konum, sure) = (z.Position - z.StartTime, z.EndTime - z.StartTime);
                // Oynatıcılar konumu seyrek bildirir; aradaki süre hesaplanır.
                if (Caliyor) konum += (DateTimeOffset.Now - z.LastUpdatedTime) * (_oturum.GetPlaybackInfo()?.PlaybackRate ?? 1);
                return (TimeSpan.FromSeconds(Math.Clamp(konum.TotalSeconds, 0, sure.TotalSeconds)), sure);
            }
            catch (COMException) { return null; }
        }
    }
    /// <summary>0 ile 1 arası.</summary>
    public double? Oran => Yer is { } y ? y.Konum / y.Sure : null;
    public string Sarki { get; private set; } = "";
    public string Baslik { get; private set; } = "";
    public string Sanatci { get; private set; } = "";

    public async void Baslat()
    {
        try { _yonetici = await Yonetici.RequestAsync(); }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { return; }
        if (_durdu) return;
        _yonetici.CurrentSessionChanged += OturumDegisti;
        _yonetici.SessionsChanged += OturumlarDegisti;
        MedyaKaynagi.Degisti += Al;
        Al();
    }

    public void Dispose()
    {
        if (_durdu) return;
        _durdu = true;
        MedyaKaynagi.Degisti -= Al;
        if (_yonetici is not null)
        {
            _yonetici.CurrentSessionChanged -= OturumDegisti;
            _yonetici.SessionsChanged -= OturumlarDegisti;
        }
        Birak();
    }

    public void CalDuraklat() => Dene(o => _ = o.TryTogglePlayPauseAsync());
    public void Sonraki() => Dene(o => _ = o.TrySkipNextAsync());
    public void Onceki() => Dene(o => _ = o.TrySkipPreviousAsync());
    public void Karistir() => Dene(o => _ = o.TryChangeShuffleActiveAsync(!Karisik));
    /// <summary>Kapalı, liste, tek şarkı sırasıyla döner.</summary>
    public void TekrarCevir() => Dene(o => _ = o.TryChangeAutoRepeatModeAsync(Tekrar switch
    {
        MediaPlaybackAutoRepeatMode.None => MediaPlaybackAutoRepeatMode.List,
        MediaPlaybackAutoRepeatMode.List => MediaPlaybackAutoRepeatMode.Track,
        _ => MediaPlaybackAutoRepeatMode.None,
    }));
    public void Git(TimeSpan konum) => Dene(o => _ = o.TryChangePlaybackPositionAsync((o.GetTimelineProperties().StartTime + konum).Ticks));
    public void Atla(int saniye)
    {
        if (Yer is { } y) Git(TimeSpan.FromSeconds(Math.Clamp(y.Konum.TotalSeconds + saniye, 0, y.Sure.TotalSeconds)));
    }

    private void Dene(Action<Oturum> i)
    {
        try { if (_oturum is { } o) i(o); }
        catch (COMException) { }
    }

    // Olaylar başka iş parçacığından gelir; o arada gösteren kapanmış olabilir.
    private void Arayuzde(Action i) => _dongu.InvokeAsync(() => { if (!_durdu) i(); });
    private void OturumDegisti(Yonetici s, CurrentSessionChangedEventArgs e) => Arayuzde(Al);
    private void OturumlarDegisti(Yonetici s, SessionsChangedEventArgs e) => Arayuzde(Al);
    private void DurumDegisti(Oturum s, PlaybackInfoChangedEventArgs e) => Arayuzde(Bak);
    private void SarkiDegisti(Oturum s, MediaPropertiesChangedEventArgs e) => Arayuzde(() => { Bak(); KapagaBak(); });
    private void YerDegisti(Oturum s, TimelinePropertiesChangedEventArgs e) => Arayuzde(() => KonumDegisti?.Invoke());

    private void Birak()
    {
        if (_oturum is null) return;
        _oturum.PlaybackInfoChanged -= DurumDegisti;
        _oturum.MediaPropertiesChanged -= SarkiDegisti;
        if (Ayrinti) _oturum.TimelinePropertiesChanged -= YerDegisti;
        _oturum = null;
    }

    private void Al()
    {
        Birak();
        _oturum = MedyaKaynagi.Bul(_yonetici);
        if (_oturum is not null)
        {
            Kimlik = _oturum.SourceAppUserModelId ?? "";
            _oturum.PlaybackInfoChanged += DurumDegisti;
            _oturum.MediaPropertiesChanged += SarkiDegisti;
            if (Ayrinti) _oturum.TimelinePropertiesChanged += YerDegisti;
        }
        Bak();
        KapagaBak();
    }

    private int _kapakSurumu;
    private async void KapagaBak()
    {
        if (KapakEni == 0) return;
        var (o, surum) = (_oturum, ++_kapakSurumu);
        BitmapImage? kapak = null;
        var sarki = "";
        try
        {
            if (o is not null && await o.TryGetMediaPropertiesAsync() is { } b)
            {
                sarki = Anahtar(b.Title, b.Artist);
                if (b.Thumbnail is { } k) kapak = await Sekmeler.MuzikIcerik.KapakAl(k, KapakEni);
            }
        }
        catch (COMException) { }
        if (_durdu || surum != _kapakSurumu) return;
        (Kapak, KapakSarkisi) = (kapak, sarki);
        Degisti?.Invoke();
    }

    private static string Anahtar(string? baslik, string? sanatci) => $"{baslik}\n{sanatci?.Trim()}";

    private async void Bak()
    {
        var o = _oturum;
        try
        {
            if (o?.GetPlaybackInfo() is { } d)
            {
                var c = d.Controls;
                Caliyor = d.PlaybackStatus == Durumu.Playing;
                Izin = new(c.IsPlayPauseToggleEnabled || c.IsPlayEnabled || c.IsPauseEnabled, c.IsPreviousEnabled, c.IsNextEnabled, c.IsPlaybackPositionEnabled, c.IsShuffleEnabled, c.IsRepeatEnabled);
                (Karisik, Tekrar, _video) = (d.IsShuffleActive == true, d.AutoRepeatMode ?? MediaPlaybackAutoRepeatMode.None, d.PlaybackType == MediaPlaybackType.Video);
            }
            else (Caliyor, Izin) = (false, new());
            var b = o is null ? null : await o.TryGetMediaPropertiesAsync();
            if (_durdu || o != _oturum) return;
            (Baslik, Sanatci) = (b?.Title ?? "", b?.Artist?.Trim() ?? "");
            Sarki = Sanatci.Length == 0 ? Baslik : $"{Baslik}, {Sanatci}";
        }
        // Oynatıcı tam o anda kapanmış olabilir.
        catch (COMException) { if (_durdu || o != _oturum) return; }
        Hazir = true;
        Degisti?.Invoke();
    }
}
