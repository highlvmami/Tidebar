using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Tidebar.Native;

/// <summary>Çıkarılabilir sürücüler. Aygıt takılıp çıkınca Windows üst düzey pencerelere ileti yollar.</summary>
public static partial class UsbSurucu
{
    public const int Ileti = 0x0219;
    private const int Takildi = 0x8000, Cikarildi = 0x8004;

    public static bool SurucuOlayi(nint w) => w is Takildi or Cikarildi;

    public static IReadOnlyList<DriveInfo> Liste() => [.. DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Removable && d.IsReady)];

    /// <summary>Açık dosya varsa çıkarmaz. Kilit alınabildiyse yazılacak veri kalmamıştır.</summary>
    /// <returns>Çıkarıldıysa null, yoksa nedeni.</returns>
    public static string? Cikar(char harf)
    {
        if (!char.IsAsciiLetter(harf) || new DriveInfo(harf.ToString()).DriveType != DriveType.Removable) return Dil.C("Bu sürücü çıkarılamaz");
        using var s = CreateFileW($@"\\.\{harf}:", 0xC0000000, 3, 0, 3, 0, 0);
        if (s.IsInvalid) return Dil.C("Sürücüye ulaşılamadı");
        for (var i = 0; !Denetim(s, 0x90018); i++)
        {
            if (i == 5) return Dil.C("Açık dosya var, kapatıp yeniden dene");
            Thread.Sleep(200);
        }
        if (!Denetim(s, 0x90020)) return Dil.C("Sürücü ayrılamadı");
        return Denetim(s, 0x2D4808) ? null : Dil.C("Çıkarılamadı: ") + new Win32Exception(Marshal.GetLastPInvokeError()).Message;
    }

    private static bool Denetim(SafeFileHandle s, uint kod) => DeviceIoControl(s, kod, 0, 0, 0, 0, out _, 0);

    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFileW(string yol, uint erisim, uint paylasim, nint guvenlik, uint acma, uint ozellik, nint kalip);
    [LibraryImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle s, uint kod, nint giris, uint girisBoyu, nint cikis, uint cikisBoyu, out uint donen, nint ortusen);
}
