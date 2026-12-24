using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.Native;
using Windows.Devices.Enumeration;
using Windows.System.Power;

namespace Tidebar.App.Sekmeler;

/// <summary>Bilgisayarın ve bağlı Bluetooth aygıtlarının pili. Yalnızca sekme görünürken okur.</summary>
internal sealed partial class PilIcerik : UserControl
{
    private sealed record Aygit(string Ad, string Yazi);

    // Windows'un kendi Bluetooth ayarlarında gösterdiği pil düzeyi ve bağlantı durumu.
    private const string Duzey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", Bagli = "{83DA6326-97A6-4088-9453-A1923F573B29} 15", Kap = "System.Devices.ContainerId";
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(20) };

    public PilIcerik()
    {
        InitializeComponent();
        _tik.Tick += async (_, _) => await Yenile();
        IsVisibleChanged += async (_, _) =>
        {
            _tik.IsEnabled = IsVisible;
            if (IsVisible) await Yenile();
        };
        Unloaded += (_, _) => _tik.Stop();
    }

    private async Task Yenile()
    {
        Baslik.Text = Bilgisayar();
        var mod = await Task.Run(GucModu.Oku);
        Mod.Text = mod is null ? "" : Dil.B($"Güç modu: {mod}");
        var liste = await AygitlariOku();
        Aygitlar.ItemsSource = liste;
        AygitYok.Visibility = liste.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string Bilgisayar()
    {
        if (PowerManager.BatteryStatus == BatteryStatus.NotPresent) return Dil.C("Bu bilgisayarda pil yok");
        var kalan = PowerManager.RemainingDischargeTime;
        var ek = PowerManager.BatteryStatus == BatteryStatus.Charging ? Dil.C("şarj oluyor")
            : PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent ? Dil.C("fişte")
            // Windows süreyi henüz hesaplamadıysa çok büyük bir değer verir.
            : kalan > TimeSpan.Zero && kalan < TimeSpan.FromDays(2) ? Dil.B($"yaklaşık {(int)kalan.TotalHours} sa {kalan.Minutes} dk kaldı") : "pilde";
        return Dil.B($"Bilgisayar %{PowerManager.RemainingChargePercent}, {ek}");
    }

    private static async Task<List<Aygit>> AygitlariOku() =>
        [.. (await BluetoothOku()).Where(a => a.Pil is not null).Select(a => new Aygit(a.Ad, Dil.B($"%{a.Pil}"))).OrderBy(a => a.Ad)];

    /// <summary>Bağlı Bluetooth aygıtları. Windows bilmiyorsa pil null'dır.</summary>
    internal static async Task<List<(string Ad, int? Pil, object? Kap)>> BluetoothOku()
    {
        try
        {
            var hepsi = await DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"", [Duzey, Bagli, Kap], DeviceInformationKind.Device);
            // Kulaklıkta pil bir düğümde, bağlantı durumu başka düğümde durur; ikisini aygıtın kimliği birleştirir.
            return [.. hepsi.GroupBy(a => a.Properties.GetValueOrDefault(Kap))
                .Where(g => g.Any(a => a.Properties.GetValueOrDefault(Bagli) is true))
                .Select(g => g.FirstOrDefault(a => a.Properties.GetValueOrDefault(Duzey) is byte) is { } p
                    ? (p.Name.Replace(" Hands-Free AG", ""), (int?)(byte)p.Properties[Duzey], g.Key)
                    : (g.First(a => a.Properties.GetValueOrDefault(Bagli) is true).Name, null, g.Key))];
        }
        catch (Exception h) when (h is COMException or ArgumentException or UnauthorizedAccessException) { return []; }
    }

    private void AyarTikla(object s, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:powersleep") { UseShellExecute = true })?.Dispose(); }
        catch (Win32Exception) { Kabuk.WindowsTusu('I'); }
    }

    private void BluetoothAc(object? s, EventArgs e) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true })?.Dispose();
}
