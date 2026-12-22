using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static partial class Ses
{
    /// <summary>Tidebar'ın kendi değişikliklerini klavyeden gelenlerden ayırır.</summary>
    private static readonly Guid Kendi = new("5b0c8a52-6f0e-4b57-9a5e-1c4b7d1f2a63");

    /// <summary>Varsayılan çıkışın sesi Tidebar dışından değişince haber verir. Sürekli bakmaz; Windows bildirir.</summary>
    /// <returns>Ses çıkışı yoksa null. Varsayılan çıkış değişince yenisi alınmalıdır.</returns>
    public static IDisposable? Izle(Action<double, bool> degisti)
    {
        object? sayici = null, aygit = null, ham = null;
        try
        {
            sayici = new MMDeviceEnumerator();
            if (((IMMDeviceEnumerator)sayici).GetDefaultAudioEndpoint(0, 1, out var a) != 0) return null;
            aygit = a;
            var iid = typeof(IAudioEndpointVolume).GUID;
            if (a.Activate(ref iid, 1, 0, out ham) != 0) return null;
            var izleyici = new Izleyici((IAudioEndpointVolume)ham, degisti);
            ham = null;
            return izleyici;
        }
        catch (COMException) { return null; }
        finally
        {
            foreach (var n in new[] { ham, aygit, sayici })
                if (n is not null) Marshal.ReleaseComObject(n);
        }
    }

    private sealed class Izleyici : IAudioEndpointVolumeCallback, IDisposable
    {
        private readonly IAudioEndpointVolume _ses;
        private readonly Action<double, bool> _degisti;
        private readonly nint _ben;

        public Izleyici(IAudioEndpointVolume ses, Action<double, bool> degisti)
        {
            (_ses, _degisti) = (ses, degisti);
            _ben = Marshal.GetComInterfaceForObject<Izleyici, IAudioEndpointVolumeCallback>(this);
            _ses.RegisterControlChangeNotify(_ben);
        }

        public unsafe int OnNotify(nint veri)
        {
            var v = (Bildirim*)veri;
            if (v->Olay != Kendi) _degisti(v->Duzey, v->Sessiz != 0);
            return 0;
        }

        public void Dispose()
        {
            try { _ses.UnregisterControlChangeNotify(_ben); }
            catch (COMException) { } // Aygıt çıkarılmış.
            Marshal.Release(_ben);
            Marshal.ReleaseComObject(_ses);
        }
    }

    [StructLayout(LayoutKind.Sequential)] private struct Bildirim { public Guid Olay; public int Sessiz; public float Duzey; }

    [ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolumeCallback { [PreserveSig] int OnNotify(nint veri); }
}
