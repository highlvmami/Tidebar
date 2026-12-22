using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Tidebar.Native;

/// <summary>Dizüstünün kendi ekranının parlaklığı. Harici monitörleri kapsamaz.</summary>
public static unsafe partial class Parlaklik
{
    private const uint Sorgula = 0x230498, Ayarla = 0x23049C;

    /// <returns>0-100 arası; bu ekranda ayarlanamıyorsa null.</returns>
    public static int? Oku() => Sor() is { } d ? (d.Ilke == 2 ? d.Pil : d.Fis) : null;

    /// <summary>Son bir saniyede Tidebar değiştirdi mi; o zaman ayrıca gösterge çıkmaz.</summary>
    public static bool YeniYazildi => Environment.TickCount64 - s_yazma < 1000;
    private static long s_yazma = -1000;

    public static bool Yaz(int yuzde)
    {
        s_yazma = Environment.TickCount64;
        if (Sor() is not { } d) return false;
        var y = (byte)Math.Clamp(yuzde, 0, 100);
        // Yalnızca o anki güç durumunun parlaklığı değişir, diğeri kullanıcının ayarında kalır.
        if (d.Ilke == 2) d.Pil = y; else d.Fis = y;
        using var ekran = Ac();
        return !ekran.IsInvalid && DeviceIoControl(ekran, Ayarla, &d, sizeof(Durum), null, 0, out _, 0) != 0;
    }

    private static Durum? Sor()
    {
        using var ekran = Ac();
        Durum d;
        return !ekran.IsInvalid && DeviceIoControl(ekran, Sorgula, null, 0, &d, sizeof(Durum), out var boy, 0) != 0 && boy == sizeof(Durum) ? d : null;
    }

    private static SafeFileHandle Ac() => CreateFileW(@"\\.\LCD", 0x80000000 | 0x40000000, 3, 0, 3, 0, 0);

    /// <summary>Ilke: 1 fişte, 2 pilde.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)] private struct Durum { public byte Ilke, Fis, Pil; }

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFileW(string ad, uint erisim, uint paylasim, nint guvenlik, uint acma, uint bayrak, nint sablon);
    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial int DeviceIoControl(SafeFileHandle aygit, uint kod, void* giris, int girisBoy, void* cikis, int cikisBoy, out int donen, nint ortusme);
}
