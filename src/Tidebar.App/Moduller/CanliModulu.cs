using System.Runtime.InteropServices;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;
using Windows.System.Power;

namespace Tidebar.App.Moduller;

/// <summary>Ses ve parlaklık tuşlarında, şarj takılınca ve ses çıkışı değişince adada kısa gösterge. Hepsini Windows bildirir, sürekli bakılmaz.</summary>
internal sealed class CanliModulu(Baglam baglam) : IModul
{
    private static readonly int[] PilUyarilari = [20, 10];
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private IDisposable? _ses;
    private ParlaklikIzleyici? _parlaklik;
    private int _sonParlaklik = -1, _sonPil;
    private bool _fiste, _durdu;
    private long _gucDegisti;

    public void Baslat()
    {
        _fiste = Fiste();
        _sonPil = PowerManager.RemainingChargePercent;
        _ses = Ses.Izle(SesDegisti);
        _parlaklik = new ParlaklikIzleyici(y => Arayuzde(() => ParlaklikDegisti(y)));
        MediaDevice.DefaultAudioRenderDeviceChanged += CikisDegisti;
        PowerManager.PowerSupplyStatusChanged += GucDegisti;
        PowerManager.RemainingChargePercentChanged += PilDegisti;
    }

    public void Durdur()
    {
        _durdu = true;
        MediaDevice.DefaultAudioRenderDeviceChanged -= CikisDegisti;
        PowerManager.PowerSupplyStatusChanged -= GucDegisti;
        PowerManager.RemainingChargePercentChanged -= PilDegisti;
        _parlaklik?.Dispose();
        _ses?.Dispose();
    }

    private void Arayuzde(Action i) => _dongu.InvokeAsync(() => { if (!_durdu) i(); });

    private void SesDegisti(double duzey, bool sessiz) => Arayuzde(() =>
        baglam.AdadaGoster(new AdaIletisi(sessiz ? Dil.C("Sessiz") : Dil.B($"%{duzey * 100:0}"), sessiz ? "\uE74F" : "\uE767", sessiz ? 0 : duzey)));

    private void ParlaklikDegisti(int yuzde)
    {
        var once = _sonParlaklik;
        _sonParlaklik = yuzde;
        // İlk bildirim o anki değerdir. Fiş takılıp çıkarılınca Windows parlaklığı kendisi değiştirir; onu şarj iletisi anlatır.
        if (once < 0 || once == yuzde || Parlaklik.YeniYazildi || Environment.TickCount64 - _gucDegisti < 3000) return;
        baglam.AdadaGoster(new AdaIletisi(Dil.B($"%{yuzde}"), "\uE706", yuzde / 100.0));
    }

    private void GucDegisti(object? s, object e) => Arayuzde(() =>
    {
        if (Fiste() == _fiste) return;
        _fiste = !_fiste;
        _gucDegisti = Environment.TickCount64;
        if (PowerManager.BatteryStatus == BatteryStatus.NotPresent) return;
        var pil = PowerManager.RemainingChargePercent;
        baglam.AdadaGoster(new AdaIletisi(_fiste ? Dil.B($"Şarja takıldı, %{pil}") : Dil.B($"Pilde çalışıyor, %{pil}"), _fiste ? "\uEA93" : "\uE83F"));
    });

    private void PilDegisti(object? s, object e) => Arayuzde(() =>
    {
        var once = _sonPil;
        _sonPil = PowerManager.RemainingChargePercent;
        if (!Fiste() && PilUyarilari.Any(u => once > u && _sonPil <= u)) baglam.AdadaGoster(new AdaIletisi(Dil.B($"Pil azaldı, %{_sonPil}"), "\uE851"));
    });

    private void CikisDegisti(object s, DefaultAudioRenderDeviceChangedEventArgs e)
    {
        if (e.Role != AudioDeviceRole.Default) return;
        Arayuzde(async () =>
        {
            _ses?.Dispose();
            _ses = Ses.Izle(SesDegisti);
            if (string.IsNullOrEmpty(e.Id)) return;
            try
            {
                var aygit = await DeviceInformation.CreateFromIdAsync(e.Id);
                if (!_durdu) baglam.AdadaGoster(new AdaIletisi(aygit.Name, "\uE7F6"));
            }
            // Aygıt adı okunana kadar çıkarılmış olabilir.
            catch (Exception h) when (h is COMException or ArgumentException or System.IO.FileNotFoundException) { }
        });
    }

    private static bool Fiste() => PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent;
}
