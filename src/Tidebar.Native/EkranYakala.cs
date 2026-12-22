using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <summary>Ekranın bir alanını BGRA piksellere kopyalar. Yalnızca kullanıcı istediğinde çağrılır.</summary>
public sealed unsafe partial class EkranYakala : IDisposable
{
    private readonly nint _ekran, _dc, _bmp, _eski;
    private readonly byte* _piksel;
    private readonly Dikdortgen _alan;

    public EkranYakala(Dikdortgen alan)
    {
        _alan = alan;
        _ekran = GetDC(0);
        _dc = CreateCompatibleDC(_ekran);
        // Eksi yükseklik: satırlar yukarıdan aşağı.
        var b = new BITMAPINFO { Boy = 40, En = alan.Genislik, Yukseklik = -alan.Yukseklik, Duzlem = 1, Bit = 32 };
        _bmp = CreateDIBSection(_ekran, ref b, 0, out var p, 0, 0);
        _piksel = (byte*)p;
        _eski = SelectObject(_dc, _bmp);
    }

    /// <returns>Satır başı En*4 bayt BGRA.</returns>
    public byte[] Al(bool imlec = false)
    {
        var sonuc = new byte[_alan.Genislik * _alan.Yukseklik * 4];
        if (_piksel is null) return sonuc;
        BitBlt(_dc, 0, 0, _alan.Genislik, _alan.Yukseklik, _ekran, _alan.Sol, _alan.Ust, 0x40CC0020);
        if (imlec)
        {
            var c = new CURSORINFO { Boy = sizeof(CURSORINFO) };
            if (GetCursorInfo(ref c) != 0 && c.Bayrak == 1) DrawIconEx(_dc, c.X - _alan.Sol, c.Y - _alan.Ust, c.Imlec, 0, 0, 0, 0, 3);
        }
        GdiFlush();
        new ReadOnlySpan<byte>(_piksel, sonuc.Length).CopyTo(sonuc);
        for (var i = 3; i < sonuc.Length; i += 4) sonuc[i] = 255;
        return sonuc;
    }

    public void Dispose()
    {
        SelectObject(_dc, _eski);
        DeleteObject(_bmp);
        DeleteDC(_dc);
        _ = ReleaseDC(0, _ekran);
    }

    [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFO { public int Boy, En, Yukseklik; public short Duzlem, Bit; public int Sikistirma, Bayt, X, Y, Renk, Onemli, Palet; }
    [StructLayout(LayoutKind.Sequential)] private struct CURSORINFO { public int Boy, Bayrak; public nint Imlec; public int X, Y; }
    [LibraryImport("user32.dll")] private static partial nint GetDC(nint p);
    [LibraryImport("user32.dll")] private static partial int ReleaseDC(nint p, nint d);
    [LibraryImport("user32.dll")] private static partial int GetCursorInfo(ref CURSORINFO c);
    [LibraryImport("user32.dll")] private static partial int DrawIconEx(nint d, int x, int y, nint i, int en, int boy, uint k, nint f, uint b);
    [LibraryImport("gdi32.dll")] private static partial nint CreateCompatibleDC(nint d);
    [LibraryImport("gdi32.dll")] private static partial nint CreateDIBSection(nint d, ref BITMAPINFO b, uint k, out nint p, nint s, uint o);
    [LibraryImport("gdi32.dll")] private static partial nint SelectObject(nint d, nint n);
    [LibraryImport("gdi32.dll")] private static partial int DeleteObject(nint n);
    [LibraryImport("gdi32.dll")] private static partial int DeleteDC(nint d);
    [LibraryImport("gdi32.dll")] private static partial int GdiFlush();
    [LibraryImport("gdi32.dll")] private static partial int BitBlt(nint d, int x, int y, int w, int h, nint s, int sx, int sy, uint r);
}
