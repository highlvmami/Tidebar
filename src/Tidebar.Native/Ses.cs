using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Varsayılan ses çıkışının düzeyi. Aygıt her çağrıda yeniden bulunur, çünkü kulaklık takılınca değişir.</summary>
public static partial class Ses
{
    /// <returns>Ses çıkışı yoksa null.</returns>
    public static (double Duzey, bool Sessiz)? Oku() => Kullan(s =>
    {
        s.GetMasterVolumeLevelScalar(out var d);
        s.GetMute(out var m);
        return ((double)d, m != 0);
    });

    /// <param name="duzey">0 ile 1 arası.</param>
    public static void DuzeyYaz(double duzey) => Kullan(s =>
    {
        var kimlik = Kendi;
        s.SetMasterVolumeLevelScalar((float)Math.Clamp(duzey, 0, 1), ref kimlik);
        return true;
    });

    public static void SessizYaz(bool sessiz) => Kullan(s =>
    {
        var kimlik = Kendi;
        s.SetMute(sessiz ? 1 : 0, ref kimlik);
        return true;
    });

    private static T? Kullan<T>(Func<IAudioEndpointVolume, T> isle) where T : struct => AygitKullan<T>(aygit =>
    {
        var iid = typeof(IAudioEndpointVolume).GUID;
        if (aygit.Activate(ref iid, 1, 0, out var ses) != 0) return null;
        try { return isle((IAudioEndpointVolume)ses); }
        finally { Marshal.ReleaseComObject(ses); }
    });

    private static T? AygitKullan<T>(Func<IMMDevice, T?> isle) where T : struct
    {
        object? sayici = null, aygit = null;
        try
        {
            sayici = new MMDeviceEnumerator();
            if (((IMMDeviceEnumerator)sayici).GetDefaultAudioEndpoint(0, 1, out var a) != 0) return null;
            aygit = a;
            return isle(a);
        }
        catch (COMException) { return null; } // Aygıt tam o anda çıkarılmış olabilir.
        finally
        {
            foreach (var n in new[] { aygit, sayici })
                if (n is not null) Marshal.ReleaseComObject(n);
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] private class MMDeviceEnumerator;

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int akis, int durum, out nint aygitlar);
        [PreserveSig] int GetDefaultAudioEndpoint(int akis, int rol, out IMMDevice aygit);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint baglam, nint ayar, [MarshalAs(UnmanagedType.IUnknown)] out object nesne);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(nint geri);
        void UnregisterControlChangeNotify(nint geri);
        void GetChannelCount(out uint sayi);
        void SetMasterVolumeLevel(float db, ref Guid olay);
        void SetMasterVolumeLevelScalar(float duzey, ref Guid olay);
        void GetMasterVolumeLevel(out float db);
        void GetMasterVolumeLevelScalar(out float duzey);
        void SetChannelVolumeLevel(uint kanal, float db, ref Guid olay);
        void SetChannelVolumeLevelScalar(uint kanal, float duzey, ref Guid olay);
        void GetChannelVolumeLevel(uint kanal, out float db);
        void GetChannelVolumeLevelScalar(uint kanal, out float duzey);
        void SetMute(int sessiz, ref Guid olay);
        void GetMute(out int sessiz);
    }
}
