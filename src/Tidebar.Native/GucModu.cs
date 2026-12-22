using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Windows'un etkin güç modu. Değiştirmenin açık bir yolu olmadığı için yalnızca okunur.</summary>
public static unsafe partial class GucModu
{
    private static readonly Lock Kilit = new();
    private static readonly AutoResetEvent Geldi = new(false);
    private static volatile int s_mod = -1;

    /// <summary>Kısa süre bekletebilir; arayüz iş parçacığında çağrılmamalıdır.</summary>
    public static string? Oku()
    {
        lock (Kilit)
        {
            Geldi.Reset();
            // Windows kayıttan hemen sonra o anki modu bildirir.
            if (PowerRegisterForEffectivePowerModeNotifications(2, &Bildirim, 0, out var kayit) != 0) return null;
            var geldi = Geldi.WaitOne(500);
            _ = PowerUnregisterFromEffectivePowerModeNotifications(kayit);
            return geldi ? s_mod switch
            {
                0 => "Pil tasarrufu",
                1 => "En iyi güç verimliliği",
                2 => "Dengeli",
                3 => "Yüksek performans",
                4 => "En iyi performans",
                5 => "Oyun modu",
                _ => null,
            } : null;
        }
    }

    [UnmanagedCallersOnly]
    private static void Bildirim(int mod, nint baglam) { s_mod = mod; Geldi.Set(); }

    [LibraryImport("powrprof.dll")] private static partial int PowerRegisterForEffectivePowerModeNotifications(uint surum, delegate* unmanaged<int, nint, void> islem, nint baglam, out nint kayit);
    [LibraryImport("powrprof.dll")] private static partial int PowerUnregisterFromEffectivePowerModeNotifications(nint kayit);
}
