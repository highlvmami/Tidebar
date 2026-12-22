using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Ekran parlaklığı değişince Windows'un verdiği bildirim. Olay başka iş parçacığından gelir.</summary>
public sealed unsafe partial class ParlaklikIzleyici : IDisposable
{
    private static Action<int>? s_degisti;
    private nint _kayit;

    public ParlaklikIzleyici(Action<int> degisti)
    {
        s_degisti = degisti;
        var kimlik = new Guid("aded5e82-b909-4619-9949-f5d71dac0bcb"); // GUID_DEVICE_POWER_POLICY_VIDEO_BRIGHTNESS
        var p = new Parametre { Islem = &Geldi };
        if (PowerSettingRegisterNotification(ref kimlik, 2, &p, out _kayit) != 0) _kayit = 0;
    }

    public void Dispose()
    {
        if (_kayit != 0) _ = PowerSettingUnregisterNotification(_kayit);
        _kayit = 0;
        s_degisti = null;
    }

    [UnmanagedCallersOnly]
    private static uint Geldi(nint baglam, uint tur, nint ayar)
    {
        // Buradan hata sızarsa Windows süreci anında kapatır; dinleyici yalnızca işi arayüze aktarır.
        if (tur == 0x8013 && ayar != 0) s_degisti?.Invoke(((Ayar*)ayar)->Yuzde);
        return 0;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Parametre { public delegate* unmanaged<nint, uint, nint, uint> Islem; public nint Baglam; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] private struct Ayar { public Guid Kimlik; public uint Boy; public int Yuzde; }

    [LibraryImport("powrprof.dll")] private static partial uint PowerSettingRegisterNotification(ref Guid kimlik, uint bayrak, Parametre* alici, out nint kayit);
    [LibraryImport("powrprof.dll")] private static partial uint PowerSettingUnregisterNotification(nint kayit);
}
