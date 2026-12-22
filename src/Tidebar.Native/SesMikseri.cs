using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <param name="Surec">Süreç adı; sistem sesleri için boş.</param>
public sealed record SesOturumu(string Surec, double Duzey, bool Sessiz);

public static partial class Ses
{
    /// <summary>Ses çalan uygulamalar. Süreçler açılmaz, adları Windows'un süreç listesinden alınır.</summary>
    public static List<SesOturumu> Uygulamalar()
    {
        var liste = new List<SesOturumu>();
        Oturumlar((ad, ses) =>
        {
            ses.GetMasterVolume(out var d);
            ses.GetMute(out var m);
            // Tarayıcı gibi uygulamalar birden çok oturum açar; tek satırda gösterilir.
            if (liste.All(o => o.Surec != ad)) liste.Add(new SesOturumu(ad, d, m != 0));
        });
        return liste;
    }

    public static void UygulamaDuzeyi(string surec, double duzey) => Oturumlar((ad, ses) =>
    {
        var bos = Guid.Empty;
        if (ad == surec) ses.SetMasterVolume((float)Math.Clamp(duzey, 0, 1), ref bos);
    });

    public static void UygulamaSessiz(string surec, bool sessiz) => Oturumlar((ad, ses) =>
    {
        var bos = Guid.Empty;
        if (ad == surec) ses.SetMute(sessiz ? 1 : 0, ref bos);
    });

    private static void Oturumlar(Action<string, ISimpleAudioVolume> isle) => AygitKullan<bool>(aygit =>
    {
        var iid = typeof(IAudioSessionManager2).GUID;
        if (aygit.Activate(ref iid, 1, 0, out var ham) != 0) return false;
        object? sayici = null;
        try
        {
            ((IAudioSessionManager2)ham).GetSessionEnumerator(out var o);
            sayici = o;
            o.GetCount(out var n);
            for (var i = 0; i < n; i++)
            {
                o.GetSession(i, out var oturum);
                try
                {
                    var denetim = (IAudioSessionControl2)oturum;
                    denetim.GetState(out var durum);
                    if (durum == 2) continue; // Kapanmış uygulama.
                    var sistem = denetim.IsSystemSoundsSession() == 0;
                    // Birden çok süreçli oturumda hata kodu döner ama kimlik yine geçerlidir.
                    _ = denetim.GetProcessId(out var pid);
                    if ((sistem ? "" : OrtamIzleyici.SurecAdi(pid)) is { } ad) isle(ad, (ISimpleAudioVolume)oturum);
                }
                finally { Marshal.ReleaseComObject(oturum); }
            }
            return true;
        }
        finally
        {
            if (sayici is not null) Marshal.ReleaseComObject(sayici);
            Marshal.ReleaseComObject(ham);
        }
    });

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        void GetAudioSessionControl(nint oturum, uint bayrak, out nint denetim);
        void GetSimpleAudioVolume(nint oturum, uint bayrak, out nint ses);
        void GetSessionEnumerator(out IAudioSessionEnumerator sayici);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        void GetCount(out int sayi);
        void GetSession(int sira, [MarshalAs(UnmanagedType.IUnknown)] out object oturum);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        void GetState(out int durum);
        void GetDisplayName(out nint ad);
        void SetDisplayName(nint ad, nint olay);
        void GetIconPath(out nint yol);
        void SetIconPath(nint yol, nint olay);
        void GetGroupingParam(out Guid grup);
        void SetGroupingParam(nint grup, nint olay);
        void RegisterAudioSessionNotification(nint geri);
        void UnregisterAudioSessionNotification(nint geri);
        void GetSessionIdentifier(out nint kimlik);
        void GetSessionInstanceIdentifier(out nint kimlik);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISimpleAudioVolume
    {
        void SetMasterVolume(float duzey, ref Guid olay);
        void GetMasterVolume(out float duzey);
        void SetMute(int sessiz, ref Guid olay);
        void GetMute(out int sessiz);
    }
}
