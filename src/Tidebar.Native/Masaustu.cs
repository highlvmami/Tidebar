using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Masaüstündeki ikon katmanı ve duvar kâğıdı. Dosyalara ve ikonların kayıtlı yerlerine dokunmaz.</summary>
public static unsafe partial class Masaustu
{
    private const int SW_HIDE = 0, SW_SHOWNA = 8;

    public static void IkonlariGoster(bool goster)
    {
        if (IkonListesi() is var p && p != 0 && (IsWindowVisible(p) != 0) != goster) ShowWindow(p, goster ? SW_SHOWNA : SW_HIDE);
    }

    private static nint IkonListesi()
    {
        var g = FindWindowExW(FindWindowExW(0, 0, "Progman", null), 0, "SHELLDLL_DefView", null);
        // Duvar kâğıdı sunusunda ikonlar başka bir pencerenin altına geçer.
        for (nint w = 0; g == 0 && (w = FindWindowExW(0, w, "WorkerW", null)) != 0;) g = FindWindowExW(w, 0, "SHELLDLL_DefView", null);
        return g == 0 ? 0 : FindWindowExW(g, 0, "SysListView32", null);
    }

    /// <summary>Masaüstü ikonlarını gizler. Tidebar çökerse bekçi geri getirsin diye önce diske iz bırakır.</summary>
    public static void IkonlariGizle(string iz)
    {
        // Kullanıcı Windows'tan zaten gizlediyse dokunma, yoksa kapanınca istemediği hâlde açılır.
        if (IkonListesi() is var p && (p == 0 || IsWindowVisible(p) == 0)) return;
        Isaretle(iz, "ikon");
        ShowWindow(p, SW_HIDE);
    }

    public static void Isaretle(string iz, string ad)
    {
        var eski = File.Exists(iz) ? File.ReadAllLines(iz) : [];
        if (!eski.Contains(ad)) Core.Dosya.AtomikYaz(iz, string.Join('\n', [.. eski, ad]));
    }

    /// <summary>Geçici değişiklikleri geri alır: masaüstü ikonları ve imleç. Birden çok kez çağrılabilir.</summary>
    /// <param name="ad">Yalnızca bunu geri al. null hepsi.</param>
    public static void GeriAl(string iz, string? ad = null)
    {
        try
        {
            if (!File.Exists(iz)) return;
            var kalan = File.ReadAllLines(iz).ToList();
            if (ad is null or "ikon" && kalan.Remove("ikon")) IkonlariGoster(true);
            // Windows imleçleri kayıtlı ayardan yeniden okur.
            if (ad is null or "imlec" && kalan.Remove("imlec")) SystemParametersInfoW(0x57, 0, null, 0);
            if (kalan.Count == 0) File.Delete(iz); else Core.Dosya.AtomikYaz(iz, string.Join('\n', kalan));
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Oturum boyunca imleci değiştirir. Kayıtlı imleç ayarına dokunmaz.</summary>
    /// <param name="bgra">Kare, önceden çarpılmamış BGRA pikseller.</param>
    public static void ImlecDegistir(string iz, uint hangisi, byte[] bgra, int boy, int x, int y)
    {
        Isaretle(iz, "imlec");
        fixed (byte* b = bgra)
        {
            var maske = stackalloc byte[boy * boy / 8 + boy * 2];
            new Span<byte>(maske, boy * boy / 8 + boy * 2).Clear();
            var bilgi = new ICONINFO { Ikon = 0, X = x, Y = y, Maske = CreateBitmap(boy, boy, 1, 1, maske), Renk = CreateBitmap(boy, boy, 1, 32, b) };
            var i = CreateIconIndirect(ref bilgi);
            Kabuk.DeleteObject(bilgi.Maske);
            Kabuk.DeleteObject(bilgi.Renk);
            // SetSystemCursor tutamacı kendisi yok eder.
            if (i != 0) SetSystemCursor(i, hangisi);
        }
    }

    /// <summary>Tıklamalar pencerenin altına geçer.</summary>
    public static void GecirgenYap(nint p) => SetWindowLongPtrW(p, -20, GetWindowLongPtrW(p, -20) | 0x80000 | 0x20 | 0x80 | 0x8000000);

    /// <summary>Bu sürecin bütün pencerelerini ekran yakalamalarından çıkarır veya geri koyar.</summary>
    public static void YakalamadanGizle(bool gizle)
    {
        if (gizle && s_gorunen == 0)
        {
            // Menü, açılır liste ve cam katmanı gibi sonradan görünenler de kaçmasın. Yalnızca bu süreç dinlenir.
            s_gorunen = SetWinEventHook(0x8002, 0x8002, 0, &Gorundu, (uint)Environment.ProcessId, 0, 0);
        }
        else if (!gizle && s_gorunen != 0)
        {
            _ = UnhookWinEvent(s_gorunen);
            s_gorunen = 0;
        }
        EnumWindows(&Gizle, gizle ? 0x11 : 0);
    }

    private static nint s_gorunen;

    [UnmanagedCallersOnly]
    private static void Gorundu(nint kanca, uint olay, nint p, int nesne, int cocuk, uint is_, uint an)
    {
        if (nesne == 0 && s_gorunen != 0) SetWindowDisplayAffinity(p, 0x11);
    }

    [LibraryImport("user32.dll")] private static partial nint SetWinEventHook(uint ilk, uint son, nint modul, delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void> f, uint surec, uint is_, uint bayrak);
    [LibraryImport("user32.dll")] private static partial int UnhookWinEvent(nint kanca);

    [UnmanagedCallersOnly]
    private static int Gizle(nint p, nint deger)
    {
        _ = GetWindowThreadProcessId(p, out var pid);
        if (pid == Environment.ProcessId) SetWindowDisplayAffinity(p, (uint)deger);
        return 1;
    }

    [LibraryImport("user32.dll")] private static partial int EnumWindows(delegate* unmanaged<nint, nint, int> f, nint v);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, out uint pid);
    [LibraryImport("user32.dll")] private static partial int SetWindowDisplayAffinity(nint p, uint d);

    /// <summary>Tek bir tuşun o anki durumu, örneğin sürüklerken Shift.</summary>
    public static bool TusBasili(int tus) => (GetAsyncKeyState(tus) & 0x8000) != 0;

    /// <summary>Bir uygulama ekranın açık kalmasını istiyor mu, örneğin video oynarken.</summary>
    public static bool EkranAcikKalsinIsteniyor() => CallNtPowerInformation(16, null, 0, out var d, 4) == 0 && (d & 2) != 0;

    [StructLayout(LayoutKind.Sequential)] private struct ICONINFO { public int Ikon, X, Y; public nint Maske, Renk; }
    [LibraryImport("user32.dll")] private static partial nint CreateIconIndirect(ref ICONINFO b);
    [LibraryImport("user32.dll")] private static partial int SetSystemCursor(nint i, uint k);
    [LibraryImport("gdi32.dll")] private static partial nint CreateBitmap(int en, int boy, uint d, uint bit, void* v);
    [LibraryImport("user32.dll")] private static partial nint GetWindowLongPtrW(nint p, int n);
    [LibraryImport("user32.dll")] private static partial nint SetWindowLongPtrW(nint p, int n, nint d);
    [LibraryImport("user32.dll")] private static partial short GetAsyncKeyState(int t);
    [LibraryImport("powrprof.dll")] private static partial int CallNtPowerInformation(int n, void* g, uint gb, out uint c, uint cb);

    public static string? DuvarKagidi()
    {
        var t = stackalloc char[600];
        return SystemParametersInfoW(0x73, 600, t, 0) != 0 && new string(t) is { Length: > 0 } y ? y : null;
    }

    /// <summary>Pencereyi bütün pencerelerin arkasına, masaüstünün önüne koyar.</summary>
    public static void EnAltaKoy(nint p) => SetWindowPos(p, 1, 0, 0, 0, 0, 0x13);

    /// <summary>Pencereyi verilen pencerenin hemen arkasına koyar.</summary>
    public static void ArkasinaKoy(nint p, nint onundeki) => SetWindowPos(p, onundeki, 0, 0, 0, 0, 0x13);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial nint FindWindowExW(nint ust, nint sonra, string sinif, string? ad);
    [LibraryImport("user32.dll")] private static partial int ShowWindow(nint p, int k);
    [LibraryImport("user32.dll")] private static partial int IsWindowVisible(nint p);
    [LibraryImport("user32.dll")] private static partial int SystemParametersInfoW(uint i, uint n, char* t, uint f);
    [LibraryImport("user32.dll")] private static partial int SetWindowPos(nint p, nint sonra, int x, int y, int en, int boy, uint b);
}
