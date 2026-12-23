using System.Diagnostics;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;
using Windows.System.Power;

namespace Tidebar.App.Otomasyon;

/// <summary>Kuralları izler. Yalnızca açık kuralların gerektirdiği bilgiyi okur, kural yoksa hiçbir şey okumaz.</summary>
internal sealed class KuralModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
    private readonly KuralMotoru _motor = new();
    private string? _aygit;
    private bool _dinliyor;

    public void Baslat() { _tik.Tick += Bak; _tik.Start(); }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Bak;
        if (_dinliyor) MediaDevice.DefaultAudioRenderDeviceChanged -= AygitDegisti;
        _dinliyor = false;
    }

    private void Bak(object? s, EventArgs e)
    {
        var k = baglam.Yan.Veri.Kurallar.Where(x => x.Acik).ToList();
        if (k.Count == 0) return;
        bool Var(Tetik t) => k.Exists(x => x.Tetik == t);
        if (Var(Tetik.Kulaklik) && !_dinliyor)
        {
            _dinliyor = true;
            MediaDevice.DefaultAudioRenderDeviceChanged += AygitDegisti;
            AygitOku(MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default));
        }
        var pil = Var(Tetik.Sarj) || Var(Tetik.Pil);
        var d = new KuralDurumu(DateTime.Now, Var(Tetik.Wifi) ? Wifi() : null, _aygit, Var(Tetik.Uygulama) ? Surecler() : new HashSet<string>(),
            pil && PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent, pil ? PowerManager.RemainingChargePercent : null);
        foreach (var x in _motor.Guncelle(k, d)) Calistir(x);
    }

    private void Calistir(Kural k)
    {
        baglam.AdadaGoster(new Ada.AdaIletisi(Dil.B($"Kural çalıştı: {k.Ad}"), "\uE945"));
        foreach (var c in k.Komutlar) baglam.KomutCalistir(c);
    }

    private void AygitDegisti(object s, DefaultAudioRenderDeviceChangedEventArgs e) => _tik.Dispatcher.InvokeAsync(() => AygitOku(e.Id));

    private async void AygitOku(string? kimlik)
    {
        try { _aygit = string.IsNullOrEmpty(kimlik) ? null : (await DeviceInformation.CreateFromIdAsync(kimlik)).Name; }
        catch (Exception h) when (h is System.Runtime.InteropServices.COMException or ArgumentException or System.IO.FileNotFoundException) { _aygit = null; }
    }

    private static string? Wifi()
    {
        try { return Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile() is { IsWlanConnectionProfile: true } p ? p.ProfileName : null; }
        catch (System.Runtime.InteropServices.COMException) { return null; }
    }

    private static HashSet<string> Surecler()
    {
        var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses()) using (p) l.Add(p.ProcessName + ".exe");
        return l;
    }
}
