using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Üst katman pencereleri için Win32 yardımcıları.</summary>
public static partial class Pencere
{
    private const int GWL_EXSTYLE = -20;
    private const nint WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000;
    private const uint SWP_NOACTIVATE = 0x10;
    private static readonly nint HWND_TOPMOST = -1;

    /// <summary>Pencere Alt+Tab listesinde görünmez ve istenmedikçe odak almaz.</summary>
    public static void KatmanYap(nint p, bool odaklanir = false) =>
        SetWindowLongPtrW(p, GWL_EXSTYLE, GetWindowLongPtrW(p, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | (odaklanir ? 0 : WS_EX_NOACTIVATE));

    public static void EnUsteYerlestir(nint p, int x, int y, int genislik, int yukseklik) =>
        SetWindowPos(p, HWND_TOPMOST, x, y, genislik, yukseklik, SWP_NOACTIVATE);

    /// <summary>Başlık çubuğunu koyu yapar. Desteklenmeyen Windows sürümünde etkisizdir.</summary>
    public static void KoyuBaslik(nint p)
    {
        var acik = 1;
        _ = DwmSetWindowAttribute(p, 20, ref acik, sizeof(int));
    }

    [LibraryImport("user32.dll")] private static partial nint GetWindowLongPtrW(nint p, int dizin);
    [LibraryImport("user32.dll")] private static partial nint SetWindowLongPtrW(nint p, int dizin, nint deger);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint p, nint sonra, int x, int y, int g, int b, uint bayrak);
    [LibraryImport("dwmapi.dll")] private static partial int DwmSetWindowAttribute(nint p, int oznitelik, ref int deger, int boyut);
}
