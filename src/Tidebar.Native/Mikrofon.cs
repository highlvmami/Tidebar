using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static partial class Ses
{
    /// <summary>Görüşme uygulamaları varsayılan mikrofonu veya iletişim mikrofonunu kullanır; ikisi de yazılır.</summary>
    /// <returns>Mikrofon yoksa null, varsa yazıldıktan sonraki durum.</returns>
    public static bool? MikrofonSessizYaz(bool sessiz)
    {
        bool? son = null;
        foreach (var rol in (int[])[1, 2])
            son = MikrofonKullan(rol, s => { var kimlik = Kendi; s.SetMute(sessiz ? 1 : 0, ref kimlik); s.GetMute(out var m); return m != 0; }) ?? son;
        return son;
    }

    public static bool? MikrofonSessiz() => MikrofonKullan(2, s => { s.GetMute(out var m); return m != 0; });

    private static bool? MikrofonKullan(int rol, Func<IAudioEndpointVolume, bool> isle)
    {
        object? sayici = null, aygit = null, ses = null;
        try
        {
            sayici = new MMDeviceEnumerator();
            if (((IMMDeviceEnumerator)sayici).GetDefaultAudioEndpoint(1, rol, out var a) != 0) return null;
            aygit = a;
            var iid = typeof(IAudioEndpointVolume).GUID;
            return a.Activate(ref iid, 1, 0, out ses) == 0 ? isle((IAudioEndpointVolume)ses) : null;
        }
        catch (COMException) { return null; }
        finally
        {
            foreach (var n in new[] { ses, aygit, sayici })
                if (n is not null) Marshal.ReleaseComObject(n);
        }
    }
}
