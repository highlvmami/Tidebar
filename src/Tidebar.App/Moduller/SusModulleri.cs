using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Windows.Media.Control;
using Windows.Media.Devices;
using Windows.System.Power;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Tidebar.App.Moduller;

/// <summary>Adanın kenarındaki pil çizgisi. Yüzde değişince Windows haber verir.</summary>
internal sealed class PilHalkasiModulu(Baglam baglam) : IModul
{
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private bool _durdu;

    public void Baslat()
    {
        PowerManager.RemainingChargePercentChanged += Degisti;
        PowerManager.PowerSupplyStatusChanged += Degisti;
        Yaz();
    }

    public void Durdur()
    {
        _durdu = true;
        PowerManager.RemainingChargePercentChanged -= Degisti;
        PowerManager.PowerSupplyStatusChanged -= Degisti;
        baglam.PilYaz(null, false);
    }

    private void Degisti(object? s, object e) => _dongu.InvokeAsync(() => { if (!_durdu) Yaz(); });

    private void Yaz() => baglam.PilYaz(PowerManager.BatteryStatus == BatteryStatus.NotPresent ? null : PowerManager.RemainingChargePercent / 100.0,
        PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent);
}

/// <summary>Adanın imlece eğilmesi ve nefesi.</summary>
internal sealed class AdaHareketModulu(Baglam baglam) : IModul
{
    public void Baslat() => baglam.AdaCanliYaz(true);
    public void Durdur() => baglam.AdaCanliYaz(false);
}

/// <summary>Uzun süre iş yoksa ada noktaya küçülür.</summary>
internal sealed class AdaNoktaModulu(Baglam baglam) : IModul
{
    public void Baslat() => baglam.AdaNoktaYaz(true);
    public void Durdur() => baglam.AdaNoktaYaz(false);
}

/// <summary>Müzik çalarken adada oynayan çubuklar, kapağın rengiyle. Çalan bir şey yokken hiç uyanmaz.</summary>
internal sealed class DalgaModulu(Baglam baglam) : IModul
{
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(70) };
    private Yonetici? _yonetici;
    private GlobalSystemMediaTransportControlsSession? _oturum;
    private Ses.TepeOlcer? _olcer;
    private Brush? _renk;
    private bool _durdu;

    public async void Baslat()
    {
        _tik.Tick += (_, _) => Olc();
        _renkGecikme.Tick += (_, _) => { _renkGecikme.Stop(); baglam.SarkiRengiYaz(_tik.IsEnabled ? _sarkiRengi : null); };
        try { _yonetici = await Yonetici.RequestAsync(); }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { return; }
        if (_durdu) return;
        _yonetici.CurrentSessionChanged += OturumDegisti;
        _yonetici.SessionsChanged += OturumlarDegisti;
        MedyaKaynagi.Degisti += OturumuAl;
        MediaDevice.DefaultAudioRenderDeviceChanged += CikisDegisti;
        OturumuAl();
    }

    public void Durdur()
    {
        _durdu = true;
        if (_yonetici is not null)
        {
            _yonetici.CurrentSessionChanged -= OturumDegisti;
            _yonetici.SessionsChanged -= OturumlarDegisti;
            MedyaKaynagi.Degisti -= OturumuAl;
            MediaDevice.DefaultAudioRenderDeviceChanged -= CikisDegisti;
        }
        OturumuBirak();
        Sus();
        _renkGecikme.Stop();
        baglam.SarkiRengiYaz(null);
    }

    private void Arayuzde(Action i) => _dongu.InvokeAsync(() => { if (!_durdu) i(); });
    private void OturumDegisti(Yonetici s, CurrentSessionChangedEventArgs e) => Arayuzde(OturumuAl);
    private void OturumlarDegisti(Yonetici s, SessionsChangedEventArgs e) => Arayuzde(OturumuAl);
    private void DurumDegisti(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => Arayuzde(Bak);
    private void SarkiDegisti(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => Arayuzde(() => _ = RengiAl());
    private void CikisDegisti(object s, DefaultAudioRenderDeviceChangedEventArgs e) => Arayuzde(() => { OlceriBirak(); });

    private void OturumuBirak()
    {
        if (_oturum is null) return;
        _oturum.PlaybackInfoChanged -= DurumDegisti;
        _oturum.MediaPropertiesChanged -= SarkiDegisti;
        _oturum = null;
    }

    private void OturumuAl()
    {
        OturumuBirak();
        _oturum = MedyaKaynagi.Bul(_yonetici);
        if (_oturum is not null)
        {
            _oturum.PlaybackInfoChanged += DurumDegisti;
            _oturum.MediaPropertiesChanged += SarkiDegisti;
            _ = RengiAl();
        }
        Bak();
    }

    private void Bak()
    {
        if (_oturum?.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) _tik.Start(); else Sus();
        RengiBildir();
    }

    private string? _sarkiRengi;
    private readonly DispatcherTimer _renkGecikme = new(DispatcherPriority.Background);

    // Şarkı değişirken oynatıcı bir an durur; tema o arada geri dönüp gelmesin.
    private void RengiBildir()
    {
        var r = _tik.IsEnabled ? _sarkiRengi : null;
        _renkGecikme.Stop();
        if (r == baglam.SarkiRengi) return;
        _renkGecikme.Interval = TimeSpan.FromSeconds(r is null ? 3 : 0.4);
        _renkGecikme.Start();
    }

    private void Olc()
    {
        _olcer ??= Ses.TepeAc();
        var tepe = _olcer?.Oku();
        if (tepe is null) OlceriBirak();
        baglam.DalgaYaz(tepe ?? 0, _renk);
    }

    private void OlceriBirak() { _olcer?.Dispose(); _olcer = null; }

    private void Sus()
    {
        _tik.Stop();
        OlceriBirak();
        baglam.DalgaYaz(null, null);
    }

    private async Task RengiAl()
    {
        var oturum = _oturum;
        try
        {
            if (oturum is null || await oturum.TryGetMediaPropertiesAsync() is not { } b) return;
            var kapak = b.Thumbnail is null ? null : await MuzikIcerik.KapakAl(b.Thumbnail);
            if (oturum == _oturum) 
            {
                (_renk, baglam.CalanKapak) = (kapak is null ? null : Canli(kapak), kapak);
                baglam.CalanAd = b.Title ?? "";
                _sarkiRengi = kapak is null ? null : Gorsel.TemaHizmeti.Renk(kapak);
                RengiBildir();
            }
        }
        catch (COMException) { } // Oynatıcı tam o anda kapandı.
    }

    /// <summary>Kapağın en canlı rengi; koyu camda okunsun diye parlaklığı yükseltilir.</summary>
    internal static SolidColorBrush? Canli(BitmapSource kapak)
    {
        var kucuk = new FormatConvertedBitmap(new TransformedBitmap(kapak, new ScaleTransform(16.0 / kapak.PixelWidth, 16.0 / kapak.PixelHeight)), PixelFormats.Bgr32, null, 0);
        var p = new byte[kucuk.PixelWidth * kucuk.PixelHeight * 4];
        kucuk.CopyPixels(p, kucuk.PixelWidth * 4, 0);
        var (en, r, g, m) = (-1, 0, 0, 0);
        for (var i = 0; i < p.Length; i += 4)
        {
            var fark = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])) - Math.Min(p[i], Math.Min(p[i + 1], p[i + 2]));
            if (fark > en) (en, m, g, r) = (fark, p[i], p[i + 1], p[i + 2]);
        }
        if (en < 40) return null; // Siyah beyaz kapakta Tidebar'ın kendi rengi kalır.
        var k = 235.0 / Math.Max(r, Math.Max(g, m));
        byte Ac(int d) => (byte)Math.Min(255, 40 + d * k * 0.85);
        var f = new SolidColorBrush(Color.FromRgb(Ac(r), Ac(g), Ac(m)));
        f.Freeze();
        return f;
    }
}

/// <summary>Özel günlerde adada kısa bir selam. Günde bir kez, Tidebar açılınca veya gün dönünce.</summary>
internal sealed class OzelGunModulu(Baglam baglam) : IModul
{
    private static DateOnly s_son;
    public void Baslat() { Saat.Dakika += Bak; Bak(); }
    public void Durdur() => Saat.Dakika -= Bak;

    private void Bak()
    {
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (s_son == bugun) return;
        s_son = bugun;
        if (Zamanli.OzelGun(bugun) is { } ad) baglam.AdadaGoster(new Ada.AdaIletisi(Dil.B($"Bugün {ad}"), "\uE787"));
    }
}
