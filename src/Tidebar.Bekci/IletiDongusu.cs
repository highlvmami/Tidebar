using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Tidebar.Native;

namespace Tidebar.Bekci;

/// <summary>Bekçinin tek iş parçacığı: kısayolu, zamanlayıcıyı, Explorer olaylarını ve kanaldan gelen işleri sırayla çalıştırır.</summary>
internal sealed unsafe partial class IletiDongusu
{
    private const uint WM_DESTROY = 2, WM_TIMER = 0x113, WM_HOTKEY = 0x312, WM_IS = 0x8001;
    private const uint EVENT_OBJECT_SHOW = 0x8002;
    private const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;

    private static IletiDongusu? s_tek;

    private readonly ConcurrentQueue<Action> _isler = new();
    private readonly uint _cubukOlustu = RegisterWindowMessageW("TaskbarCreated");
    private readonly nint _pencere;
    private nint _kanca;

    public Action? Kisayol, Tik, CubukGorundu;

    public bool KisayolVar { get; }

    public IletiDongusu(TimeSpan tikAraligi)
    {
        s_tek = this;
        fixed (char* ad = "TidebarBekci")
        {
            var sinif = new WNDCLASSW
            {
                lpfnWndProc = &PencereIslemi,
                hInstance = GetModuleHandleW(0),
                lpszClassName = ad,
            };
            if (RegisterClassW(&sinif) == 0) throw new Win32Exception();
            // Görünmeyen ama üst düzey pencere: TaskbarCreated yayını yalnızca üst düzey pencerelere gelir.
            _pencere = CreateWindowExW(0, ad, ad, 0x80000000, 0, 0, 0, 0, 0, 0, sinif.hInstance, 0);
        }
        if (_pencere == 0) throw new Win32Exception();
        KisayolVar = RegisterHotKey(_pencere, 1, MOD_CONTROL | MOD_ALT | MOD_SHIFT | MOD_NOREPEAT, 'Q');
        SetTimer(_pencere, 1, (uint)tikAraligi.TotalMilliseconds, 0);
        CubuguIzle();
    }

    public void Gonder(Action yapilacak)
    {
        _isler.Enqueue(yapilacak);
        PostMessageW(_pencere, WM_IS, 0, 0);
    }

    public void Calistir()
    {
        MSG m;
        while (GetMessageW(&m, 0, 0, 0) > 0) DispatchMessageW(&m);
        if (_kanca != 0) UnhookWinEvent(_kanca);
    }

    public void Bitir() => DestroyWindow(_pencere);

    /// <summary>Explorer'ın çubuğu kendiliğinden göstermesini dinler. Süreç dışı kancadır, hiçbir sürece kod sokmaz.</summary>
    private void CubuguIzle()
    {
        if (_kanca != 0) UnhookWinEvent(_kanca);
        _kanca = 0;
        var cubuk = GorevCubugu.AnaPencere();
        if (cubuk == 0) return;
        GetWindowThreadProcessId(cubuk, out var pid);
        _kanca = SetWinEventHook(EVENT_OBJECT_SHOW, EVENT_OBJECT_SHOW, 0, &OlayGeldi, pid, 0, 0);
    }

    [UnmanagedCallersOnly]
    private static void OlayGeldi(nint kanca, uint olay, nint pencere, int nesne, int cocuk, uint ipKimlik, uint zaman)
    {
        if (nesne == 0 && cocuk == 0 && GorevCubugu.CubukMu(pencere)) s_tek?.CubukGorundu?.Invoke();
    }

    [UnmanagedCallersOnly]
    private static nint PencereIslemi(nint pencere, uint ileti, nint w, nint l)
    {
        var ben = s_tek!;
        if (ileti == WM_HOTKEY) ben.Kisayol?.Invoke();
        else if (ileti == WM_TIMER) ben.Tik?.Invoke();
        else if (ileti == WM_IS) { while (ben._isler.TryDequeue(out var yapilacak)) yapilacak(); }
        else if (ileti == WM_DESTROY) PostQuitMessage(0);
        else if (ileti == ben._cubukOlustu) { ben.CubuguIzle(); ben.CubukGorundu?.Invoke(); }
        else return DefWindowProcW(pencere, ileti, w, l);
        return 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WNDCLASSW
    {
        public uint style;
        public delegate* unmanaged<nint, uint, nint, nint, nint> lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public nint hInstance, hIcon, hCursor, hbrBackground;
        public char* lpszMenuName;
        public char* lpszClassName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG { public nint hwnd; public uint message; public nint wParam, lParam; public uint time; public int x, y; }

    [LibraryImport("kernel32.dll")] private static partial nint GetModuleHandleW(nint ad);
    [LibraryImport("user32.dll", SetLastError = true)] private static partial ushort RegisterClassW(WNDCLASSW* sinif);
    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial nint CreateWindowExW(uint ex, char* sinif, char* ad, uint stil, int x, int y, int g, int b, nint ust, nint menu, nint ornek, nint veri);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool DestroyWindow(nint p);
    [LibraryImport("user32.dll")] private static partial nint DefWindowProcW(nint p, uint ileti, nint w, nint l);
    [LibraryImport("user32.dll")] private static partial int GetMessageW(MSG* m, nint p, uint ilk, uint son);
    [LibraryImport("user32.dll")] private static partial nint DispatchMessageW(MSG* m);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool PostMessageW(nint p, uint ileti, nint w, nint l);
    [LibraryImport("user32.dll")] private static partial void PostQuitMessage(int kod);
    [LibraryImport("user32.dll")] private static partial nint SetTimer(nint p, nint kimlik, uint ms, nint islem);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool RegisterHotKey(nint p, int kimlik, uint degistirici, uint tus);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial uint RegisterWindowMessageW(string ad);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, out uint pid);
    [LibraryImport("user32.dll")]
    private static partial nint SetWinEventHook(uint ilk, uint son, nint modul, delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void> islem, uint pid, uint tid, uint bayrak);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool UnhookWinEvent(nint kanca);
}
