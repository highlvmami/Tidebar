using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static partial class Guc
{
    public static bool Kilitle() => LockWorkStation();

    /// <summary>Bu oturumun ekranı kilitli mi.</summary>
    public static bool Kilitli
    {
        get
        {
            if (!WTSQuerySessionInformationW(0, BuOturum, OturumBilgisi, out var p, out var boy)) return false;
            try { return boy > BayrakYeri + sizeof(int) && Marshal.ReadInt32(p) == 1 && Marshal.ReadInt32(p, BayrakYeri) == 0; }
            finally { WTSFreeMemory(p); }
        }
    }

    // WTSINFOEX: düzey, hizalama boşluğu, oturum no, durum, bayrak. Bayrak kilitliyken 0, açıkken 1'dir.
    private const int BuOturum = -1, OturumBilgisi = 25, BayrakYeri = 16;

    /// <summary>Çağıran iş parçacığı yaşadıkça ve false verilene kadar ekran kararmaz.</summary>
    public static void EkranAcikKalsin(bool kalsin) => _ = SetThreadExecutionState(0x80000000 | (kalsin ? 2u : 0));

    public static bool Uyut() => SetSuspendState(false, false, false);

    // Zorlama yok: kaydedilmemiş işi olan uygulama kapanmayı durdurup sorabilir.
    public static void Kapat() => Calistir("/s /t 0");
    public static void YenidenBaslat() => Calistir("/r /t 0");

    private static void Calistir(string arguman) =>
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), arguman)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        })?.Dispose();

    [LibraryImport("wtsapi32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WTSQuerySessionInformationW(nint sunucu, int oturum, int tur, out nint bilgi, out int boy);
    [LibraryImport("wtsapi32.dll")] private static partial void WTSFreeMemory(nint p);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool LockWorkStation();
    [LibraryImport("kernel32.dll")] private static partial uint SetThreadExecutionState(uint durum);
    [LibraryImport("powrprof.dll")] [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool SetSuspendState([MarshalAs(UnmanagedType.U1)] bool hazirda, [MarshalAs(UnmanagedType.U1)] bool zorla, [MarshalAs(UnmanagedType.U1)] bool uyandirmaKapali);
}
