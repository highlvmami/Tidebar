using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Tidebar.Native;

/// <param name="Komut">Run kaydındaki komut veya kısayolun hedefi.</param>
/// <param name="Degisir">Yönetici izni gerekmeden açılıp kapatılabilir.</param>
public sealed record BaslangicProgrami(string Kimlik, string Ad, string Komut, bool Acik, bool Degisir);

/// <summary>Windows'la başlayan programlar. Kapatma, Görev Yöneticisi'nin kullandığı yerdir: kayıt silinmez, istenince geri açılır.</summary>
public static unsafe partial class BaslangicListesi
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Run32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private const string Onay = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public static IReadOnlyList<BaslangicProgrami> Al()
    {
        var l = new List<BaslangicProgrami>();
        Kayitlar("k", Registry.CurrentUser, Run, "Run");
        Kayitlar("m", Registry.LocalMachine, Run, "Run");
        Kayitlar("m32", Registry.LocalMachine, Run32, "Run32");
        Klasor("kk", Registry.CurrentUser, Environment.SpecialFolder.Startup);
        Klasor("mk", Registry.LocalMachine, Environment.SpecialFolder.CommonStartup);
        return l;

        void Kayitlar(string on, RegistryKey kok, string yol, string onay)
        {
            using var k = kok.OpenSubKey(yol);
            foreach (var ad in k?.GetValueNames() ?? [])
                if (ad.Length > 0 && k!.GetValue(ad) is string { Length: > 0 } komut) l.Add(new($"{on}:{ad}", ad, komut, Acik(kok, onay, ad), on == "k"));
        }
        void Klasor(string on, RegistryKey kok, Environment.SpecialFolder f)
        {
            var yer = Environment.GetFolderPath(f);
            if (!Directory.Exists(yer)) return;
            foreach (var d in Directory.EnumerateFiles(yer))
            {
                var ad = Path.GetFileName(d);
                if (ad.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                var hedef = ad.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && Kabuk.KisayolCoz(d) is { } h ? $"\"{h.Hedef}\" {h.Arguman}" : $"\"{d}\"";
                l.Add(new($"{on}:{ad}", Path.GetFileNameWithoutExtension(ad), hedef, Acik(kok, "StartupFolder", ad), on == "kk"));
            }
        }
    }

    private static bool Acik(RegistryKey kok, string onay, string ad)
    {
        using var k = kok.OpenSubKey(Onay + onay);
        return k?.GetValue(ad) is not byte[] { Length: > 0 } b || (b[0] & 1) == 0;
    }

    /// <summary>Yalnızca kullanıcının kendi kayıtlarını açar veya kapatır.</summary>
    public static bool Yaz(BaslangicProgrami p, bool acik)
    {
        if (!p.Degisir) return false;
        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(Onay + (p.Kimlik.StartsWith("kk:", StringComparison.Ordinal) ? "StartupFolder" : "Run"));
            var b = new byte[12];
            b[0] = acik ? (byte)2 : (byte)3;
            if (!acik) BitConverter.TryWriteBytes(b.AsSpan(4), DateTime.UtcNow.ToFileTimeUtc());
            k.SetValue(p.Kimlik[(p.Kimlik.IndexOf(':') + 1)..], b, RegistryValueKind.Binary);
            return true;
        }
        catch (Exception h) when (h is UnauthorizedAccessException or IOException or System.Security.SecurityException) { return false; }
    }

    /// <summary>Bu oturumun açıldığı an; Windows kabuğunun başlangıcıdır. Bulunamazsa null.</summary>
    public static DateTime? OturumBasi()
    {
        using var ben = Process.GetCurrentProcess();
        DateTime? en = null;
        foreach (var p in Process.GetProcessesByName("explorer"))
            using (p)
                try { if (p.SessionId == ben.SessionId && (en is null || p.StartTime < en)) en = p.StartTime; }
                catch (Exception h) when (h is System.ComponentModel.Win32Exception or InvalidOperationException) { }
        return en;
    }

    /// <summary>Bu oturumdaki süreçlerin yolu, harcadığı işlemci süresi ve disk trafiği. Yalnızca sınırlı sorgu izni kullanılır.</summary>
    public static IReadOnlyList<(string Yol, double IslemciSn, double DiskMb)> Surecler()
    {
        var l = new List<(string, double, double)>();
        using var ben = Process.GetCurrentProcess();
        var ad = stackalloc char[1024];
        foreach (var p in Process.GetProcesses())
            using (p)
            {
                if (p.Id <= 4 || p.SessionId != ben.SessionId) continue;
                var s = OpenProcess(0x1000, false, (uint)p.Id);
                if (s == 0) continue;
                try
                {
                    var n = 1024u;
                    if (!QueryFullProcessImageName(s, 0, ad, ref n) || !GetProcessTimes(s, out _, out _, out var cekirdek, out var kullanici)) continue;
                    var disk = GetProcessIoCounters(s, out var io) ? (io.OkunanBayt + io.YazilanBayt) / 1048576.0 : 0;
                    l.Add((new string(ad, 0, (int)n), (cekirdek + kullanici) / 1e7, disk));
                }
                finally { CloseHandle(s); }
            }
        return l;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoSayaci { public ulong Okuma, Yazma, Diger, OkunanBayt, YazilanBayt, DigerBayt; }

    [LibraryImport("kernel32.dll")] private static partial nint OpenProcess(uint erisim, [MarshalAs(UnmanagedType.Bool)] bool miras, uint pid);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool CloseHandle(nint s);
    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool QueryFullProcessImageName(nint s, uint bayrak, char* ad, ref uint boy);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetProcessTimes(nint s, out long bas, out long bitis, out long cekirdek, out long kullanici);
    [LibraryImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetProcessIoCounters(nint s, out IoSayaci io);
}
