using System.Runtime.InteropServices;
using Tidebar.Native;
using Windows.Devices.Enumeration;
using Windows.System.Power;

namespace Tidebar.App.HizliAyarlar;

/// <summary>Bilgisayarın ve bağlı Bluetooth aygıtlarının pili.</summary>
internal static class PilBilgisi
{
    // Windows'un kendi Bluetooth ayarlarında gösterdiği pil düzeyi ve bağlantı durumu.
    private const string Duzey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2", Bagli = "{83DA6326-97A6-4088-9453-A1923F573B29} 15", Kap = "System.Devices.ContainerId";

    /// <returns>Pil yoksa null.</returns>
    public static string? Bilgisayar()
    {
        if (PowerManager.BatteryStatus == BatteryStatus.NotPresent) return null;
        var kalan = PowerManager.RemainingDischargeTime;
        var ek = PowerManager.BatteryStatus == BatteryStatus.Charging ? Dil.C("şarj oluyor")
            : PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent ? Dil.C("fişte")
            // Windows süreyi henüz hesaplamadıysa çok büyük bir değer verir.
            : kalan > TimeSpan.Zero && kalan < TimeSpan.FromDays(2) ? Dil.B($"yaklaşık {(int)kalan.TotalHours} sa {kalan.Minutes} dk kaldı") : Dil.C("pilde");
        return Dil.B($"Bilgisayar %{PowerManager.RemainingChargePercent}, {ek}");
    }

    /// <summary>Dar yere sığan biçim: yüzde ve varsa kalan süre.</summary>
    public static string? Kisa()
    {
        if (PowerManager.BatteryStatus == BatteryStatus.NotPresent) return null;
        var kalan = PowerManager.RemainingDischargeTime;
        var ek = PowerManager.BatteryStatus == BatteryStatus.Charging ? Dil.C("şarj oluyor") : PowerManager.PowerSupplyStatus != PowerSupplyStatus.NotPresent ? Dil.C("fişte")
            : kalan > TimeSpan.Zero && kalan < TimeSpan.FromDays(2) ? kalan.TotalHours < 1 ? Dil.B($"{kalan.Minutes} dk") : Dil.B($"{(int)kalan.TotalHours} sa {kalan.Minutes} dk") : Dil.C("pilde");
        return Dil.B($"%{PowerManager.RemainingChargePercent}, {ek}");
    }

    /// <summary>Güç modu ve pilini bildiren Bluetooth aygıtları, her biri kendi satırında.</summary>
    public static async Task<string> Ayrinti()
    {
        var mod = await Task.Run(GucModu.Oku);
        var aygitlar = (await BluetoothOku()).Where(a => a.Pil is not null).OrderBy(a => a.Ad).Select(a => $"{a.Ad} {Dil.B($"%{a.Pil}")}");
        return string.Join("\n", (mod is null ? [] : new[] { Dil.B($"Güç modu: {mod}") }).Concat(aygitlar));
    }

    /// <summary>Bağlı Bluetooth aygıtları. Windows bilmiyorsa pil null'dır.</summary>
    public static async Task<List<(string Ad, int? Pil, object? Kap)>> BluetoothOku()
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
}
