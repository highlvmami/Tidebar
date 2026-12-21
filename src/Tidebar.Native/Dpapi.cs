using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Windows DPAPI: veriyi yalnızca bu Windows kullanıcısının açabileceği biçimde şifreler.</summary>
public static unsafe partial class Dpapi
{
    private const uint ArayuzGosterme = 1;

    public static byte[] Sifrele(ReadOnlySpan<byte> veri)
    {
        fixed (byte* p = veri)
        {
            var giris = new Blob { Boy = veri.Length, Veri = p };
            Blob cikis;
            if (CryptProtectData(&giris, 0, 0, 0, 0, ArayuzGosterme, &cikis) == 0) throw new Win32Exception();
            return Al(cikis);
        }
    }

    /// <returns>Veri bozuksa veya başka bir kullanıcınınsa null.</returns>
    public static byte[]? Coz(ReadOnlySpan<byte> sifreli)
    {
        fixed (byte* p = sifreli)
        {
            var giris = new Blob { Boy = sifreli.Length, Veri = p };
            Blob cikis;
            return CryptUnprotectData(&giris, 0, 0, 0, 0, ArayuzGosterme, &cikis) == 0 ? null : Al(cikis);
        }
    }

    private static byte[] Al(Blob b)
    {
        var sonuc = new ReadOnlySpan<byte>(b.Veri, b.Boy).ToArray();
        new Span<byte>(b.Veri, b.Boy).Clear();
        LocalFree((nint)b.Veri);
        return sonuc;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Blob { public int Boy; public byte* Veri; }

    [LibraryImport("crypt32.dll", SetLastError = true)]
    private static partial int CryptProtectData(Blob* giris, nint ad, nint ek, nint ayrilmis, nint istem, uint bayrak, Blob* cikis);
    [LibraryImport("crypt32.dll", SetLastError = true)]
    private static partial int CryptUnprotectData(Blob* giris, nint ad, nint ek, nint ayrilmis, nint istem, uint bayrak, Blob* cikis);
    [LibraryImport("kernel32.dll")] private static partial nint LocalFree(nint bellek);
}
