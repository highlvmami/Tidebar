using System.Runtime.InteropServices;
using System.Text.Json;
using Tidebar.Core;

namespace Tidebar.Native;

/// <summary>
/// Windows görev çubuğunu gizler ve ilk durumuna döndürür. Explorer'a kod sokmaz, kalıcı ayar olarak
/// yalnızca "otomatik gizle" durumunu değiştirir; ilk hâli gizlemeden önce diske yazılır.
/// </summary>
public sealed partial class GorevCubugu(string durumDosyasi)
{
    private sealed record Kayit(int IlkDurum);

    public void Gizle()
    {
        // Dosya zaten varsa önceki çalışma yarıda kalmıştır; gerçek ilk durum odur, ezilmez.
        if (!File.Exists(durumDosyasi))
            Dosya.AtomikYaz(durumDosyasi, JsonSerializer.Serialize(new Kayit(DurumOku())));

        DurumYaz(OtomatikGizle);
        foreach (var p in Pencereler()) ShowWindow(p, SW_HIDE);
    }

    /// <summary>Çubuğu gösterir. Birden çok kez çağrılması güvenlidir.</summary>
    public void GeriGetir()
    {
        if (File.Exists(durumDosyasi))
        {
            var durum = 0;
            try { durum = JsonSerializer.Deserialize<Kayit>(File.ReadAllText(durumDosyasi))?.IlkDurum ?? 0; }
            catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { }
            DurumYaz(durum);
        }
        foreach (var p in Pencereler()) ShowWindow(p, SW_SHOWNA);
        try { File.Delete(durumDosyasi); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    public static nint AnaPencere() => FindWindowExW(0, 0, "Shell_TrayWnd", null);

    public static bool CubukMu(nint pencere) => Pencereler().Contains(pencere);

    private static List<nint> Pencereler()
    {
        // Explorer yeniden başlarken pencere bir süre bulunmayabilir.
        var liste = new List<nint>();
        if (AnaPencere() is var ana && ana != 0) liste.Add(ana);
        for (nint p = 0; (p = FindWindowExW(0, p, "Shell_SecondaryTrayWnd", null)) != 0;) liste.Add(p);
        return liste;
    }

    private const int SW_HIDE = 0, SW_SHOWNA = 8;
    private const uint ABM_GETSTATE = 4, ABM_SETSTATE = 10;
    private const int OtomatikGizle = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public nint hWnd;
        public uint uCallbackMessage, uEdge;
        public int sol, ust, sag, alt;
        public nint lParam;
    }

    private static int DurumOku()
    {
        var v = new APPBARDATA { cbSize = Marshal.SizeOf<APPBARDATA>() };
        return (int)SHAppBarMessage(ABM_GETSTATE, ref v);
    }

    private static void DurumYaz(int durum)
    {
        var v = new APPBARDATA { cbSize = Marshal.SizeOf<APPBARDATA>(), hWnd = AnaPencere(), lParam = durum };
        if (v.hWnd != 0) SHAppBarMessage(ABM_SETSTATE, ref v);
    }

    [LibraryImport("shell32.dll")]
    private static partial nint SHAppBarMessage(uint ileti, ref APPBARDATA veri);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowExW(nint ust, nint sonraki, string sinif, string? baslik);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint pencere, int komut);
}
