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

    /// <summary>Windows'un bütün üst düzey pencerelere yolladığı adlandırılmış iletinin numarası.</summary>
    public static uint IletiAdi(string ad) => RegisterWindowMessageW(ad);

    /// <summary>Tıklanınca öne geçmeyen pencereye yazı yazarken geçici olarak izin verir.</summary>
    public static void OdakIzni(nint p, bool izin)
    {
        var b = GetWindowLongPtrW(p, GWL_EXSTYLE);
        SetWindowLongPtrW(p, GWL_EXSTYLE, izin ? b & ~(nint)WS_EX_NOACTIVATE : b | WS_EX_NOACTIVATE);
    }

    /// <summary>İmlecin yeri, fiziksel piksel.</summary>
    public static (int X, int Y) Imlec() => GetCursorPos(out var n) != 0 ? ((int)(n & 0xFFFFFFFF), (int)(n >> 32)) : (0, 0);
    [LibraryImport("user32.dll")] private static partial int GetCursorPos(out long n);

    /// <summary>Son bakıştan beri fare düğmesine basıldı ve imleç başka bir uygulamanın üstünde.</summary>
    public static bool DisariTiklandi()
    {
        // Üç düğme de okunur: okumak "basıldı" işaretini siler.
        var basildi = GetAsyncKeyState(1) != 0 | GetAsyncKeyState(2) != 0 | GetAsyncKeyState(4) != 0;
        return basildi && GetCursorPos(out var n) != 0 && !Bizim(WindowFromPoint(n));
    }

    public static bool Bizim(nint p)
    {
        _ = GetWindowThreadProcessId(p, out var pid);
        return pid == Environment.ProcessId;
    }

    /// <summary>İmlecin altındaki pencere Tidebar'ın mı.</summary>
    public static bool ImlecBizde() => GetCursorPos(out var n) != 0 && Bizim(WindowFromPoint(n));

    /// <summary>Öndeki uygulamanın süreç adı. Tidebar'ın kendisi öndeyse veya ad bilinmiyorsa null. Süreç açılmaz.</summary>
    public static string? OndekiUygulama()
    {
        if (GetWindowThreadProcessId(GetForegroundWindow(), out var pid) == 0 || pid == Environment.ProcessId) return null;
        // Mağaza uygulamalarının hepsi aynı süreçte görünür; hangisi olduğu adından anlaşılmaz.
        return OrtamIzleyici.SurecAdi(pid, taze: false) is { } ad && !ad.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase) ? ad.ToLowerInvariant() : null;
    }

    /// <summary>
    /// Öndeki pencerede yazı imlecinin yeri, fiziksel piksel. Bildirmeyen uygulamada null. Tuşlara ve yazılan metne bakılmaz.
    /// Karşı uygulama yanıt vermezse bekletebilir, arayüz iş parçacığında çağrılmaz.
    /// </summary>
    public static unsafe (int X, int Y)? YaziImleci()
    {
        var onde = GetForegroundWindow();
        var is_ = GetWindowThreadProcessId(onde, out var pid);
        if (is_ == 0 || pid == Environment.ProcessId) return null;
        var b = new GUITHREADINFO { cbSize = (uint)sizeof(GUITHREADINFO) };
        if (GetGUIThreadInfo(is_, ref b) != 0 && b.Yazan != 0 && b.Imlec.Alt > b.Imlec.Ust)
        {
            var n = new NOKTA { X = b.Imlec.Sol, Y = (b.Imlec.Ust + b.Imlec.Alt) / 2 };
            if (ClientToScreen(b.Yazan, ref n) != 0) return (n.X, n.Y);
        }
        // Tarayıcılar ve yeni düzenleyiciler imleci yalnızca erişilebilirlik üzerinden bildirir.
        var tur = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
        if (AccessibleObjectFromWindow(b.Odak != 0 ? b.Odak : onde, 0xFFFFFFF8, ref tur, out var nesne) != 0 || nesne == 0) return null;
        try
        {
            int sol = 0, ust = 0, en = 0, boy = 0;
            var ben = new VARIANT { Tur = 3 };
            var yer = (delegate* unmanaged<nint, int*, int*, int*, int*, VARIANT, int>)(*(void***)nesne)[22];
            return yer(nesne, &sol, &ust, &en, &boy, ben) == 0 && boy > 0 ? (sol, ust + boy / 2) : null;
        }
        finally { Marshal.Release(nesne); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO { public uint cbSize, flags; public nint Etkin, Odak, Yakalayan, Menu, Tasinan, Yazan; public Dikdortgen Imlec; }
    [StructLayout(LayoutKind.Sequential)]
    private struct NOKTA { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct VARIANT { public ushort Tur, A, B, C; public nint Deger, Ek; }
    [LibraryImport("user32.dll")] private static partial int GetGUIThreadInfo(uint is_, ref GUITHREADINFO b);
    [LibraryImport("user32.dll")] private static partial int ClientToScreen(nint p, ref NOKTA n);
    [LibraryImport("oleacc.dll")] private static partial int AccessibleObjectFromWindow(nint p, uint nesne, ref Guid tur, out nint sonuc);

    [LibraryImport("user32.dll")] private static partial short GetAsyncKeyState(int tus);
    [LibraryImport("user32.dll")] private static partial nint WindowFromPoint(long nokta);
    [LibraryImport("user32.dll")] private static partial uint GetWindowThreadProcessId(nint p, out uint pid);

    public static nint Ondeki() => GetForegroundWindow();
    public static void OneGetir(nint p) => SetForegroundWindow(p);

    public static void EnUsteYerlestir(nint p, int x, int y, int genislik, int yukseklik) =>
        SetWindowPos(p, HWND_TOPMOST, x, y, genislik, yukseklik, SWP_NOACTIVATE);

    /// <summary>Windows 11'de köşeleri yuvarlar, eskisinde etkisizdir.</summary>
    public static void YuvarlakKose(nint p)
    {
        var tur = 2;
        _ = DwmSetWindowAttribute(p, 33, ref tur, sizeof(int));
    }

    /// <summary>Başlık çubuğunu koyu yapar. Desteklenmeyen Windows sürümünde etkisizdir.</summary>
    /// <summary>Başlık çubuğunu, kenar çizgisini ve başlık yazısını verilen renklere boyar. Renkler 0xBBGGRR. Windows 10'da yalnızca koyu veya açık olur.</summary>
    public static void BaslikRengi(nint p, bool koyu, int zemin, int yazi, int kenar)
    {
        var k = koyu ? 1 : 0;
        _ = DwmSetWindowAttribute(p, 20, ref k, sizeof(int));
        _ = DwmSetWindowAttribute(p, 35, ref zemin, sizeof(int));
        _ = DwmSetWindowAttribute(p, 36, ref yazi, sizeof(int));
        _ = DwmSetWindowAttribute(p, 34, ref kenar, sizeof(int));
    }

    [LibraryImport("user32.dll")] private static partial nint GetForegroundWindow();
    [LibraryImport("user32.dll")] private static partial int SetForegroundWindow(nint p);
    [LibraryImport("user32.dll")] private static partial nint GetWindowLongPtrW(nint p, int dizin);
    [LibraryImport("user32.dll")] private static partial nint SetWindowLongPtrW(nint p, int dizin, nint deger);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint p, nint sonra, int x, int y, int g, int b, uint bayrak);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)] private static partial uint RegisterWindowMessageW(string ad);
    [LibraryImport("dwmapi.dll")] private static partial int DwmSetWindowAttribute(nint p, int oznitelik, ref int deger, int boyut);
}
