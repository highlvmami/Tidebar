using System.Globalization;
using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Caps Lock durumu ve öndeki pencerenin klavye dili. Tuşları dinlemez, yalnızca durumu sorar.</summary>
public static partial class Klavye
{
    public static bool CapsLock => (GetKeyState(0x14) & 1) != 0;

    /// <returns>Dil bilinemiyorsa 0.</returns>
    public static int Dil => (int)(GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), 0)) & 0xFFFF);

    public static string? DilAdi(int dil)
    {
        try { return dil == 0 ? null : CultureInfo.GetCultureInfo(dil).NativeName.Split(" (")[0]; }
        catch (CultureNotFoundException) { return null; }
    }

    [LibraryImport("user32.dll")] private static partial short GetKeyState(int tus);
    [LibraryImport("user32.dll")] private static partial nint GetKeyboardLayout(uint isParcacigi);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, nint pid);
    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();
}
