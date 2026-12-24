using System.Runtime.InteropServices;
using System.Text;

namespace Tidebar.Native;

/// <summary>Kabuk (shell) COM çağrıları: ikonlar, kısayollar, uygulama kimlikleri, kabuk kısayol tuşları.</summary>
public static partial class Kabuk
{
    public const string UygulamaOneki = @"shell:AppsFolder\";

    /// <summary>Dosyanın veya uygulamanın ikonunu HBITMAP olarak verir. Çağıran DeleteObject ile bırakır.</summary>
    public static nint Ikon(string yol, int boyut)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(yol, 0, ref iid, out var nesne) != 0) return 0;
        try
        {
            return ((IShellItemImageFactory)nesne).GetImage(new SIZE { cx = boyut, cy = boyut }, SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK, out var bmp) == 0 ? bmp : 0;
        }
        finally { Marshal.ReleaseComObject(nesne); }
    }

    /// <summary>Kabuğun gösterdiği ad, örneğin "Hesap Makinesi".</summary>
    public static string? GorunenAd(string yol)
    {
        var iid = typeof(IShellItem).GUID;
        if (SHCreateItemFromParsingName(yol, 0, ref iid, out var nesne) != 0) return null;
        try { return ((IShellItem)nesne).GetDisplayName(0, out var ad) == 0 ? ad : null; }
        finally { Marshal.ReleaseComObject(nesne); }
    }

    /// <summary>Kısayolun hedefi ve argümanı. Dosyaya değil özel bir yere işaret ediyorsa null.</summary>
    public static (string Hedef, string Arguman)? KisayolCoz(string lnk)
    {
        var baglanti = new ShellLink();
        try
        {
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)baglanti).Load(lnk, 0);
            var kisayol = (IShellLinkW)baglanti;
            var hedef = new StringBuilder(1024);
            var arguman = new StringBuilder(1024);
            kisayol.GetPath(hedef, hedef.Capacity, 0, 0);
            kisayol.GetArguments(arguman, arguman.Capacity);
            return hedef.Length == 0 ? null : (Environment.ExpandEnvironmentVariables(hedef.ToString()), arguman.ToString());
        }
        catch (Exception h) when (h is COMException or IOException or UnauthorizedAccessException) { return null; }
        finally { Marshal.ReleaseComObject(baglanti); }
    }

    /// <summary>Pencerenin uygulama kimliği (AUMID).</summary>
    public static string? PencereKimligi(nint pencere)
    {
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(pencere, ref iid, out var depo) != 0) return null;
        try
        {
            var anahtar = new PROPERTYKEY { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
            if (depo.GetValue(ref anahtar, out var deger) != 0) return null;
            try { return deger.vt == 31 ? Marshal.PtrToStringUni(deger.p) : null; }
            finally { PropVariantClear(ref deger); }
        }
        finally { Marshal.ReleaseComObject(depo); }
    }

    /// <summary>Kullanıcının tıklamasıyla Windows tuşu birleşimi gönderir (Başlat, hızlı ayarlar, bildirimler).</summary>
    public static void WindowsTusu(char? tus = null)
    {
        const byte Win = 0x5B;
        const uint Birak = 2;
        keybd_event(Win, 0, 0, 0);
        if (tus is { } t) { keybd_event((byte)t, 0, 0, 0); keybd_event((byte)t, 0, Birak, 0); }
        keybd_event(Win, 0, Birak, 0);
    }

    /// <summary>Windows+Ctrl ile birlikte verilen tuş; sanal masaüstleri arasında geçmek için.</summary>
    public static void WindowsCtrlTusu(byte tus)
    {
        const byte Win = 0x5B, Ctrl = 0x11;
        const uint Birak = 2, Uzatilmis = 1;
        var ok = tus is 0x25 or 0x27 ? Uzatilmis : 0;
        keybd_event(Win, 0, 0, 0);
        keybd_event(Ctrl, 0, 0, 0);
        keybd_event(tus, 0, ok, 0);
        keybd_event(tus, 0, ok | Birak, 0);
        keybd_event(Ctrl, 0, Birak, 0);
        keybd_event(Win, 0, Birak, 0);
    }

    /// <summary>Klavyedeki çal, sonraki gibi medya tuşlarını veya kumandadan gelen ok tuşlarını gönderir.</summary>
    public static void MedyaTusu(byte tus) { keybd_event(tus, 0, 0, 0); keybd_event(tus, 0, 2, 0); }

    [LibraryImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool DeleteObject(nint nesne);
    [LibraryImport("user32.dll")] private static partial void keybd_event(byte tus, byte tarama, uint bayrak, nint ek);

    private const int SIIGBF_BIGGERSIZEOK = 1, SIIGBF_ICONONLY = 4;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string yol, nint baglam, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object nesne);
    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(nint pencere, ref Guid iid, out IPropertyStore depo);
    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PROPVARIANT deger);

    [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] private struct PROPERTYKEY { public Guid fmtid; public uint pid; }
    [StructLayout(LayoutKind.Sequential)] private struct PROPVARIANT { public ushort vt, r1, r2, r3; public nint p, p2; }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] private class ShellLink;

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE boyut, int bayrak, out nint bmp); }

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(nint b, ref Guid h, ref Guid r, out nint p);
        void GetParent(out IShellItem ust);
        [PreserveSig] int GetDisplayName(uint tur, [MarshalAs(UnmanagedType.LPWStr)] out string ad);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint sayi);
        void GetAt(uint dizin, out PROPERTYKEY anahtar);
        [PreserveSig] int GetValue(ref PROPERTYKEY anahtar, out PROPVARIANT deger);
    }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder yol, int boy, nint bul, uint bayrak);
        void GetIDList(out nint pidl);
        void SetIDList(nint pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder ad, int boy);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string ad);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder yol, int boy);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string yol);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arg, int boy);
    }
}
