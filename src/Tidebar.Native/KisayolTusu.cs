using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Windows'a kayıtlı genel kısayol. Klavyeyi dinlemez; yalnızca bu birleşim basılınca Windows ileti gönderir.</summary>
public sealed partial class KisayolTusu : IDisposable
{
    public const int Ileti = 0x0312; // WM_HOTKEY
    private const uint MOD_ALT = 1, MOD_NOREPEAT = 0x4000;
    private readonly int _kimlik;

    private KisayolTusu(int kimlik) => _kimlik = kimlik;

    /// <summary>Verilen yardımcı tuşlar (Alt 1, Ctrl 2, Shift 4, Windows 8) ve tuş. Başka bir uygulama almışsa null. İleti çağıran iş parçacığına gelir.</summary>
    public static KisayolTusu? Al(int kimlik, uint degistirici, uint tus) => RegisterHotKey(0, kimlik, degistirici | MOD_NOREPEAT, tus) ? new KisayolTusu(kimlik) : null;

    /// <summary>Ctrl+Alt+Shift+tuş. Başka bir uygulama almışsa null.</summary>
    public static KisayolTusu? CtrlAltShift(int kimlik, uint tus) => RegisterHotKey(0, kimlik, 2 | MOD_ALT | 4 | MOD_NOREPEAT, tus) ? new KisayolTusu(kimlik) : null;

    public void Dispose() => UnregisterHotKey(0, _kimlik);

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint p, int kimlik, uint degistirici, uint tus);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint p, int kimlik);
}
