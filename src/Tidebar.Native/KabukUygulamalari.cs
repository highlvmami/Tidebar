using System.Runtime.InteropServices;

namespace Tidebar.Native;

/// <param name="Yol">shell:AppsFolder\ ile başlayan açma yolu.</param>
public sealed record KabukUygulamasi(string Ad, string Yol);

public static partial class Kabuk
{
    /// <summary>Windows'un Başlat menüsündeki bütün uygulamalar, Store uygulamaları dahil.</summary>
    public static List<KabukUygulamasi> Uygulamalar()
    {
        var liste = new List<KabukUygulamasi>();
        var iid = typeof(IShellItem).GUID;
        if (SHCreateItemFromParsingName(UygulamaOneki.TrimEnd('\\'), 0, ref iid, out var klasor) != 0) return liste;
        try
        {
            var sayici = new Guid("94f60519-2850-4924-aa5a-d15e84868039"); // BHID_EnumItems
            var arayuz = typeof(IEnumShellItems).GUID;
            ((IShellItem)klasor).BindToHandler(0, ref sayici, ref arayuz, out var ham);
            var ogeler = (IEnumShellItems)Marshal.GetObjectForIUnknown(ham);
            Marshal.Release(ham);
            try
            {
                while (ogeler.Next(1, out var oge, out var alinan) == 0 && alinan == 1)
                {
                    try
                    {
                        if (oge.GetDisplayName(0, out var ad) == 0 && oge.GetDisplayName(SIGDN_PARENTRELATIVEPARSING, out var kimlik) == 0)
                            liste.Add(new KabukUygulamasi(ad, UygulamaOneki + kimlik));
                    }
                    finally { Marshal.ReleaseComObject(oge); }
                }
            }
            finally { Marshal.ReleaseComObject(ogeler); }
        }
        finally { Marshal.ReleaseComObject(klasor); }
        return liste;
    }

    private const uint SIGDN_PARENTRELATIVEPARSING = 0x80018001;

    [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumShellItems { [PreserveSig] int Next(uint sayi, out IShellItem oge, out uint alinan); }
}
