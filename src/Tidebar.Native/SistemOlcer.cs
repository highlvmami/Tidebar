using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <param name="Cpu">0-100.</param>
/// <param name="Gpu">0-100; Windows bu ekran kartı için ölçüm vermiyorsa null.</param>
/// <param name="Inen">Saniyede bayt.</param>
public sealed record SistemOlcumu(double? Cpu, ulong BellekDolu, ulong BellekToplam, double? Gpu, double Inen, double Giden);

/// <summary>İşlemci, bellek, ekran kartı ve ağ kullanımı. İki okuma arasındaki farkı hesaplar; kimse bakmazken çalıştırılmaz.</summary>
public sealed unsafe partial class SistemOlcer : IDisposable
{
    private const uint PDH_FMT_DOUBLE = 0x200, PDH_MORE_DATA = 0x800007D2;
    private readonly nint _sorgu, _gpu;
    private long _bosta, _toplam, _inen, _giden, _an;
    private string? _ag;
    /// <summary>200 ms, 100 nanosaniyelik birimle ve çekirdek başına.</summary>
    private const long EnAzAralik = 2_000_000;

    public SistemOlcer()
    {
        if (PdhOpenQueryW(0, 0, out _sorgu) != 0) _sorgu = 0;
        else if (PdhAddEnglishCounterW(_sorgu, @"\GPU Engine(*)\Utilization Percentage", 0, out _gpu) != 0) _gpu = 0;
        Oku();
    }

    /// <summary>Yalnızca işlemci. Önceki okumayı saklayıp yenisiyle karşılaştırır, çok ucuzdur.</summary>
    public static double Islemci(ref (long Bosta, long Toplam) onceki)
    {
        GetSystemTimes(out var bosta, out var cekirdek, out var kullanici);
        var (o, t) = (onceki, cekirdek + kullanici);
        onceki = (bosta, t);
        return o.Toplam == 0 || t <= o.Toplam ? 0 : 100.0 * (1 - (double)(bosta - o.Bosta) / (t - o.Toplam));
    }

    public SistemOlcumu Oku()
    {
        GetSystemTimes(out var bosta, out var cekirdek, out var kullanici);
        var toplam = cekirdek + kullanici;
        // Çok kısa aralıktan çıkan oran anlamsızdır (çoğu zaman 0 veya 100); yeterince süre geçene kadar değer verilmez.
        double? cpu = null;
        if (_toplam == 0) (_bosta, _toplam) = (bosta, toplam);
        else if (toplam - _toplam >= EnAzAralik * Environment.ProcessorCount)
        {
            cpu = Math.Clamp(100.0 * (1 - (double)(bosta - _bosta) / (toplam - _toplam)), 0, 100);
            (_bosta, _toplam) = (bosta, toplam);
        }

        var b = new MEMORYSTATUSEX { dwLength = (uint)sizeof(MEMORYSTATUSEX) };
        GlobalMemoryStatusEx(&b);

        var (inen, giden) = AgHizi();
        return new SistemOlcumu(cpu, b.ullTotalPhys - b.ullAvailPhys, b.ullTotalPhys, GpuOku(), inen, giden);
    }

    public void Dispose()
    {
        if (_sorgu != 0) _ = PdhCloseQuery(_sorgu);
    }

    /// <summary>Yalnızca ağ hızı. Kartı seçip saklar, her ölçümde bütün kartları taramaz.</summary>
    public sealed class AgOlcer
    {
        private NetworkInterface? _kart;
        private long _secim, _inen, _giden, _an;

        public (double Inen, double Giden) Oku()
        {
            var an = Environment.TickCount64;
            try
            {
                if (_kart is null || an - _secim > 60_000)
                {
                    var yeni = NetworkInterface.GetAllNetworkInterfaces()
                        .Where(k => k.OperationalStatus == OperationalStatus.Up && k.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) && k.GetIPProperties().GatewayAddresses.Count > 0)
                        .MaxBy(k => k.GetIPStatistics().BytesReceived);
                    if (yeni?.Id != _kart?.Id) _an = 0;
                    (_kart, _secim) = (yeni, an);
                }
                if (_kart is null) return default;
                var s = _kart.GetIPStatistics();
                var sn = _an == 0 ? 0 : (an - _an) / 1000.0;
                var sonuc = sn > 0 ? (Math.Max(0, (s.BytesReceived - _inen) / sn), Math.Max(0, (s.BytesSent - _giden) / sn)) : (0.0, 0.0);
                (_inen, _giden, _an) = (s.BytesReceived, s.BytesSent, an);
                return sonuc;
            }
            // Kart tam o anda çıkarıldı.
            catch (NetworkInformationException) { (_kart, _an) = (null, 0); return default; }
        }
    }

    private (double Inen, double Giden) AgHizi()
    {
        var an = Environment.TickCount64;
        // VPN ve sanal ağ kartları aynı trafiği ikinci kez sayar; en çok veri taşıyan tek kart alınır.
        IPInterfaceStatistics? s = null;
        string? ag = null;
        try
        {
            foreach (var k in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (k.OperationalStatus != OperationalStatus.Up || k.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                if (k.GetIPProperties().GatewayAddresses.Count == 0) continue;
                var bu = k.GetIPStatistics();
                if (s is null || bu.BytesReceived > s.BytesReceived) (s, ag) = (bu, k.Id);
            }
        }
        catch (NetworkInformationException) { s = null; }

        var (inen, giden) = (s?.BytesReceived ?? 0, s?.BytesSent ?? 0);
        var sn = (an - _an) / 1000.0;
        var sonuc = ag is not null && ag == _ag && sn > 0 ? (Math.Max(0, (inen - _inen) / sn), Math.Max(0, (giden - _giden) / sn)) : (0.0, 0.0);
        (_an, _ag, _inen, _giden) = (an, ag, inen, giden);
        return sonuc;
    }

    /// <summary>Görev Yöneticisi gibi: her motorun süreçlerini toplar, en meşgul motoru verir.</summary>
    private double? GpuOku()
    {
        if (_gpu == 0 || PdhCollectQueryData(_sorgu) != 0) return null;
        uint boy = 0, sayi = 0;
        if (PdhGetFormattedCounterArrayW(_gpu, PDH_FMT_DOUBLE, ref boy, ref sayi, null) != PDH_MORE_DATA || boy == 0) return null;
        var tampon = (Oge*)NativeMemory.Alloc(boy);
        try
        {
            if (PdhGetFormattedCounterArrayW(_gpu, PDH_FMT_DOUBLE, ref boy, ref sayi, tampon) != 0) return null;
            var motorlar = new Dictionary<string, double>();
            for (var i = 0; i < sayi; i++)
            {
                var ad = new string(tampon[i].Ad); // pid_1234_luid_0x..._phys_0_eng_0_engtype_3D
                var motor = ad.IndexOf("luid", StringComparison.Ordinal);
                if (motor < 0 || tampon[i].Durum > 1) continue;
                motorlar[ad[motor..]] = motorlar.GetValueOrDefault(ad[motor..]) + tampon[i].Deger;
            }
            return motorlar.Count == 0 ? null : Math.Clamp(motorlar.Values.Max(), 0, 100);
        }
        finally { NativeMemory.Free(tampon); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct Oge { public char* Ad; public uint Durum; public double Deger; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [LibraryImport("kernel32.dll")] private static partial int GetSystemTimes(out long bosta, out long cekirdek, out long kullanici);
    /// <returns>Kullanılan belleğin 0-1 arası oranı.</returns>
    public static double BellekOrani()
    {
        var b = new MEMORYSTATUSEX { dwLength = (uint)sizeof(MEMORYSTATUSEX) };
        return GlobalMemoryStatusEx(&b) != 0 ? b.dwMemoryLoad / 100.0 : 0;
    }

    [LibraryImport("kernel32.dll")] private static partial int GlobalMemoryStatusEx(MEMORYSTATUSEX* b);
    [LibraryImport("pdh.dll")] private static partial uint PdhOpenQueryW(nint kaynak, nint veri, out nint sorgu);
    [LibraryImport("pdh.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial uint PdhAddEnglishCounterW(nint sorgu, string yol, nint veri, out nint sayac);
    [LibraryImport("pdh.dll")] private static partial uint PdhCollectQueryData(nint sorgu);
    [LibraryImport("pdh.dll")] private static partial uint PdhGetFormattedCounterArrayW(nint sayac, uint bicim, ref uint boy, ref uint sayi, Oge* tampon);
    [LibraryImport("pdh.dll")] private static partial uint PdhCloseQuery(nint sorgu);
}
