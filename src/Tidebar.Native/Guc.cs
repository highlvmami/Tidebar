using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static partial class Guc
{
    public static bool Kilitle() => LockWorkStation();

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

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool LockWorkStation();
    [LibraryImport("powrprof.dll")] [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool SetSuspendState([MarshalAs(UnmanagedType.U1)] bool hazirda, [MarshalAs(UnmanagedType.U1)] bool zorla, [MarshalAs(UnmanagedType.U1)] bool uyandirmaKapali);
}
