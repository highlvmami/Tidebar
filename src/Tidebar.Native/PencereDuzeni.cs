using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Başka uygulamaların pencerelerini yerleştirir. Yalnızca <see cref="AcikPencereler.Listele"/>'nin verdiği pencerelerle kullanılır; oyunlar o listede yoktur.</summary>
public static unsafe partial class PencereDuzeni
{
    /// <summary>Görünen kenarlara göre yer ve ekranı kaplıyor mu.</summary>
    public static (Dikdortgen Yer, bool Kapli, bool Kucuk)? Al(nint p)
    {
        var y = new WINDOWPLACEMENT { Boy = sizeof(WINDOWPLACEMENT) };
        if (GetWindowPlacement(p, ref y) == 0) return null;
        return y.Durum is 2 or 3 || !Gorunen(p, out var g) ? (y.Normal, y.Durum == 3, y.Durum == 2) : (g, false, false);
    }

    public static void Yerlestir(nint p, Dikdortgen y)
    {
        if (IsZoomed(p) != 0 || IsIconic(p) != 0) ShowWindow(p, 9);
        // Windows 10 ve sonrasında pencerenin çevresinde görünmeyen bir pay vardır.
        var pay = GetWindowRect(p, out var d) != 0 && Gorunen(p, out var g) ? new Dikdortgen(g.Sol - d.Sol, g.Ust - d.Ust, d.Sag - g.Sag, d.Alt - g.Alt) : default;
        SetWindowPos(p, 0, y.Sol - pay.Sol, y.Ust - pay.Ust, y.Genislik + pay.Sol + pay.Sag, y.Yukseklik + pay.Ust + pay.Alt, 0x4014);
    }

    public static void Kapla(nint p) => ShowWindow(p, 3);
    public static void GeriYukle(nint p) => ShowWindow(p, 9);

    private static bool Gorunen(nint p, out Dikdortgen d) => DwmGetWindowAttribute(p, 9, out d, sizeof(Dikdortgen)) == 0;

    [StructLayout(LayoutKind.Sequential)] private struct WINDOWPLACEMENT { public int Boy, Bayrak, Durum, A, B, C, D; public Dikdortgen Normal; }
    [LibraryImport("user32.dll")] private static partial int GetWindowPlacement(nint p, ref WINDOWPLACEMENT y);
    [LibraryImport("user32.dll")] private static partial int GetWindowRect(nint p, out Dikdortgen d);
    [LibraryImport("user32.dll")] private static partial int IsZoomed(nint p);
    [LibraryImport("user32.dll")] private static partial int IsIconic(nint p);
    [LibraryImport("user32.dll")] private static partial int ShowWindow(nint p, int k);
    [LibraryImport("user32.dll")] private static partial int SetWindowPos(nint p, nint sonra, int x, int y, int en, int boy, uint b);
    [LibraryImport("dwmapi.dll")] private static partial int DwmGetWindowAttribute(nint p, int o, out Dikdortgen d, int boy);
}

/// <summary>Bir pencerenin sürüklenmeye başlayıp bittiğini Windows'tan öğrenir. Fareyi dinlemez.</summary>
public sealed unsafe partial class TasimaIzleyici : IDisposable
{
    private static TasimaIzleyici? s_tek;
    private readonly nint _kanca;

    public TasimaIzleyici()
    {
        s_tek = this;
        _kanca = SetWinEventHook(0xA, 0xB, 0, &Geldi, 0, 0, 2);
    }

    /// <summary>Pencere ve sürükleme başladı mı (true) bitti mi.</summary>
    public event Action<nint, bool>? Degisti;

    public void Dispose()
    {
        UnhookWinEvent(_kanca);
        if (s_tek == this) s_tek = null;
    }

    [UnmanagedCallersOnly]
    private static void Geldi(nint kanca, uint olay, nint pencere, int nesne, int cocuk, uint ip, uint zaman) => s_tek?.Degisti?.Invoke(pencere, olay == 0xA);

    [LibraryImport("user32.dll")] private static partial nint SetWinEventHook(uint a, uint b, nint m, delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void> f, uint s, uint i, uint k);
    [LibraryImport("user32.dll")] private static partial int UnhookWinEvent(nint k);
}
