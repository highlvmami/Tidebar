using System.Runtime.InteropServices;
using System.Windows.Threading;
using Windows.Media.Control;
using Oturum = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Tidebar.App.Ortam;

/// <summary>Çalan medyanın kısa durumu ve düğmeleri. Dock ve komut paleti kullanır.</summary>
internal sealed class Medya : IDisposable
{
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private Yonetici? _yonetici;
    private Oturum? _oturum;
    private bool _durdu;

    public event Action? Degisti;
    public bool Var => _oturum is not null;
    public bool Caliyor { get; private set; }
    /// <summary>Şarkının kapağı da alınsın mı. Kapak büyük olabildiği için yalnızca gösteren ister.</summary>
    public bool KapakIste { get; init; }
    public System.Windows.Media.ImageSource? Kapak { get; private set; }
    /// <summary>Şarkının neresinde olunduğu, 0 ile 1 arası. Canlı yayın gibi süresi bilinmeyen içerikte null.</summary>
    public double? Oran
    {
        get
        {
            try
            {
                if (_oturum?.GetTimelineProperties() is not { } z || z.EndTime <= z.StartTime) return null;
                var konum = z.Position - z.StartTime;
                // Oynatıcılar konumu seyrek bildirir; aradaki süre hesaplanır.
                if (Caliyor) konum += (DateTimeOffset.Now - z.LastUpdatedTime) * (_oturum.GetPlaybackInfo()?.PlaybackRate ?? 1);
                return Math.Clamp(konum / (z.EndTime - z.StartTime), 0, 1);
            }
            catch (COMException) { return null; }
        }
    }
    public string Sarki { get; private set; } = "";
    public string Baslik { get; private set; } = "";
    public string Sanatci { get; private set; } = "";

    public async void Baslat()
    {
        try { _yonetici = await Yonetici.RequestAsync(); }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { return; }
        if (_durdu) return;
        _yonetici.CurrentSessionChanged += OturumDegisti;
        Al();
    }

    public void Dispose()
    {
        _durdu = true;
        if (_yonetici is not null) _yonetici.CurrentSessionChanged -= OturumDegisti;
        Birak();
    }

    public void CalDuraklat() => Dene(o => _ = o.TryTogglePlayPauseAsync());
    public void Sonraki() => Dene(o => _ = o.TrySkipNextAsync());
    public void Onceki() => Dene(o => _ = o.TrySkipPreviousAsync());
    public void Cal() => Dene(o => _ = o.TryPlayAsync());

    private void Dene(Action<Oturum> i)
    {
        try { if (_oturum is { } o) i(o); }
        catch (COMException) { }
    }

    private void Arayuzde(Action i) => _dongu.InvokeAsync(() => { if (!_durdu) i(); });
    private void OturumDegisti(Yonetici s, CurrentSessionChangedEventArgs e) => Arayuzde(Al);
    private void DurumDegisti(Oturum s, PlaybackInfoChangedEventArgs e) => Arayuzde(Bak);
    private void SarkiDegisti(Oturum s, MediaPropertiesChangedEventArgs e) => Arayuzde(() => { Bak(); KapagaBak(); });

    private void Birak()
    {
        if (_oturum is null) return;
        _oturum.PlaybackInfoChanged -= DurumDegisti;
        _oturum.MediaPropertiesChanged -= SarkiDegisti;
        _oturum = null;
    }

    private void Al()
    {
        Birak();
        _oturum = _yonetici?.GetCurrentSession();
        if (_oturum is not null)
        {
            _oturum.PlaybackInfoChanged += DurumDegisti;
            _oturum.MediaPropertiesChanged += SarkiDegisti;
        }
        Bak();
        KapagaBak();
    }

    private int _kapakSurumu;
    private async void KapagaBak()
    {
        if (!KapakIste) return;
        var (o, surum) = (_oturum, ++_kapakSurumu);
        System.Windows.Media.ImageSource? kapak = null;
        try { if (o is not null && await o.TryGetMediaPropertiesAsync() is { Thumbnail: { } k }) kapak = await Sekmeler.MuzikIcerik.KapakAl(k); }
        catch (COMException) { }
        if (_durdu || surum != _kapakSurumu) return;
        Kapak = kapak;
        Degisti?.Invoke();
    }

    private async void Bak()
    {
        var o = _oturum;
        try
        {
            Caliyor = o?.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            Sarki = Baslik = Sanatci = "";
            if (o is not null && await o.TryGetMediaPropertiesAsync() is { } b)
            {
                (Baslik, Sanatci) = (b.Title ?? "", b.Artist?.Trim() ?? "");
                Sarki = Sanatci.Length == 0 ? Baslik : $"{Baslik}, {Sanatci}";
            }
        }
        // Oynatıcı tam o anda kapanmış olabilir.
        catch (COMException) { }
        if (!_durdu && o == _oturum) Degisti?.Invoke();
    }
}
