using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Bir pencereyi hep üstte tutar veya saydamlaştırır. Yalnızca <see cref="AcikPencereler.Listele"/>'nin verdiği pencerelerle kullanılır; oyunlar o listede yoktur.</summary>
public static partial class PencereDurumu
{
    private const long Ustte = 0x8, Katmanli = 0x80000;

    public static bool UstteMi(nint p) => (GetWindowLongPtrW(p, -20) & Ustte) != 0;

    /// <returns>Windows izin vermediyse false; yönetici olarak açılan pencerelerde böyledir.</returns>
    public static bool UstteTut(nint p, bool ustte) => SetWindowPos(p, ustte ? -1 : -2, 0, 0, 0, 0, 0x13) && UstteMi(p) == ustte;

    /// <summary>1 tam görünür.</summary>
    public static double Saydamlik(nint p) =>
        (GetWindowLongPtrW(p, -20) & Katmanli) != 0 && GetLayeredWindowAttributes(p, out _, out var a, out var b) && (b & 2) != 0 ? a / 255.0 : 1;

    /// <returns>Pencere kendi saydamlığını kendisi çiziyorsa veya izin yoksa false; ona dokunulmaz.</returns>
    public static bool SaydamYap(nint p, double oran)
    {
        var ex = GetWindowLongPtrW(p, -20);
        if ((ex & Katmanli) != 0 && !GetLayeredWindowAttributes(p, out _, out _, out _)) return false;
        if ((ex & Katmanli) == 0)
        {
            SetWindowLongPtrW(p, -20, (nint)(ex | Katmanli));
            if ((GetWindowLongPtrW(p, -20) & Katmanli) == 0) return false;
        }
        return SetLayeredWindowAttributes(p, 0, (byte)Math.Round(255 * Math.Clamp(oran, 0.3, 1)), 2);
    }

    /// <summary>Saydamlığı kaldırır ve pencereyi eski türüne döndürür.</summary>
    public static void SaydamlikKaldir(nint p)
    {
        if (!SetLayeredWindowAttributes(p, 0, 255, 2)) return;
        SetWindowLongPtrW(p, -20, (nint)(GetWindowLongPtrW(p, -20) & ~Katmanli));
    }

    [LibraryImport("user32.dll")] private static partial nint GetWindowLongPtrW(nint p, int i);
    [LibraryImport("user32.dll")] private static partial nint SetWindowLongPtrW(nint p, int i, nint d);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetWindowPos(nint p, nint sonra, int x, int y, int en, int boy, uint b);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetLayeredWindowAttributes(nint p, out uint renk, out byte alfa, out uint b);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool SetLayeredWindowAttributes(nint p, uint renk, byte alfa, uint b);
}
