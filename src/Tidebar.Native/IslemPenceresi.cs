using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Windows'un kopyalama ve arşiv programlarının ilerleme pencereleri. Yalnızca pencerenin başlığı okunur.</summary>
public static unsafe partial class IslemPenceresi
{
    private const string WindowsIslemi = "OperationStatusWindow";
    private static readonly HashSet<string> Arsivciler = new(StringComparer.OrdinalIgnoreCase) { "7zG", "7zFM", "WinRAR", "PeaZip", "NanaZip.Modern", "NanaZip.Windows", "Bandizip" };

    /// <returns>Başlığında yüzde yazan ilerleme pencereleri: tutamaç, başlık ve arşiv programı mı.</returns>
    public static IReadOnlyList<(nint Tutamac, string Baslik, bool Arsiv)> Listele()
    {
        var l = new List<(nint, string, bool)>();
        var g = GCHandle.Alloc(l);
        try { EnumWindows(&Bak, GCHandle.ToIntPtr(g)); }
        finally { g.Free(); }
        return l;
    }

    [UnmanagedCallersOnly]
    private static int Bak(nint p, nint veri)
    {
        if (!IsWindowVisible(p)) return 1;
        var t = stackalloc char[200];
        var baslik = new ReadOnlySpan<char>(t, GetWindowTextW(p, t, 200));
        if (!baslik.Contains('%')) return 1;
        var s = stackalloc char[64];
        var windows = new ReadOnlySpan<char>(s, GetClassNameW(p, s, 64)).SequenceEqual(WindowsIslemi);
        if (!windows && !Arsivci(p)) return 1;
        ((List<(nint, string, bool)>)GCHandle.FromIntPtr(veri).Target!).Add((p, baslik.ToString(), !windows));
        return 1;
    }

    private static bool Arsivci(nint p)
    {
        GetWindowThreadProcessId(p, out var pid);
        try { using var s = System.Diagnostics.Process.GetProcessById((int)pid); return Arsivciler.Contains(s.ProcessName); }
        catch (Exception h) when (h is ArgumentException or InvalidOperationException) { return false; }
    }

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool EnumWindows(delegate* unmanaged<nint, nint, int> islem, nint veri);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool IsWindowVisible(nint p);
    [LibraryImport("user32.dll")] private static partial int GetWindowTextW(nint p, char* metin, int boy);
    [LibraryImport("user32.dll")] private static partial int GetClassNameW(nint p, char* metin, int boy);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, out uint pid);
}
