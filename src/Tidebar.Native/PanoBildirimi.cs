using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Pano değişince pencereye <see cref="Ileti"/> gelir.</summary>
public static partial class PanoBildirimi
{
    public const int Ileti = 0x031D;
    public const int YalnizcaIletiPenceresi = -3;

    public static bool Baslat(nint pencere) => AddClipboardFormatListener(pencere);
    public static bool Durdur(nint pencere) => RemoveClipboardFormatListener(pencere);

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool AddClipboardFormatListener(nint p);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool RemoveClipboardFormatListener(nint p);
}
