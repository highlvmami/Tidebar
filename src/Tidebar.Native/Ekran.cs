using System.Runtime.InteropServices;

namespace Tidebar.Native;

public readonly record struct Dikdortgen(int Sol, int Ust, int Sag, int Alt)
{
    public int Genislik => Sag - Sol;
    public int Yukseklik => Alt - Ust;
}

/// <summary>Bir monitör. Ölçüler fiziksel pikseldir. Çalışma alanı görev çubuğunun dışında kalan yerdir; dock'un kendi ayırdığı şerit içinde sayılır.</summary>
public sealed partial record Ekran(nint Tutamac, Dikdortgen Alan, Dikdortgen CalismaAlani, double Olcek, bool Ana)
{
    public static unsafe IReadOnlyList<Ekran> Hepsi()
    {
        var liste = new List<Ekran>();
        var tutamac = GCHandle.Alloc(liste);
        try { EnumDisplayMonitors(0, 0, &Ekle, GCHandle.ToIntPtr(tutamac)); }
        finally { tutamac.Free(); }
        return liste;
    }

    /// <summary>Uygulama pencerelerinin sığacağı yer: dock yer ayırıyorsa onun da dışı.</summary>
    public Dikdortgen PencereAlani
    {
        get
        {
            var bilgi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            return GetMonitorInfoW(Tutamac, ref bilgi) ? bilgi.rcWork : CalismaAlani;
        }
    }

    public static nint PencereninEkrani(nint pencere) => MonitorFromWindow(pencere, 2);

    [UnmanagedCallersOnly]
    private static int Ekle(nint ekran, nint dc, nint dikdortgen, nint veri)
    {
        var bilgi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfoW(ekran, ref bilgi)) return 1;
        if (GetDpiForMonitor(ekran, 0, out var dpi, out _) != 0) dpi = 96;
        ((List<Ekran>)GCHandle.FromIntPtr(veri).Target!).Add(new Ekran(ekran, bilgi.rcMonitor, AyrilanYer.Geri(ekran, bilgi.rcWork), dpi / 96.0, (bilgi.dwFlags & 1) != 0));
        return 1;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public Dikdortgen rcMonitor, rcWork;
        public uint dwFlags;
    }

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool EnumDisplayMonitors(nint dc, nint kirpma, delegate* unmanaged<nint, nint, nint, nint, int> islem, nint veri);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetMonitorInfoW(nint ekran, ref MONITORINFO bilgi);
    [LibraryImport("shcore.dll")] private static partial int GetDpiForMonitor(nint ekran, int tur, out uint x, out uint y);
    [LibraryImport("user32.dll")] private static partial nint MonitorFromWindow(nint pencere, uint bayrak);
}
