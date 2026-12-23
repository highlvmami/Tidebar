namespace Tidebar.Core;

public enum Tur { Uygulama, Klasor, Belge, Resim, Video, Muzik, Arsiv, Kurulum, Kod, Diger }

/// <summary>Dosyaları uzantısına göre gruplar. Masaüstü kutuları ve İndirilenler düzenleme kullanır.</summary>
public static class DosyaTuru
{
    private static readonly Dictionary<string, Tur> Uzantilar = new(StringComparer.OrdinalIgnoreCase);

    static DosyaTuru()
    {
        void E(Tur t, string u) { foreach (var x in u.Split(' ')) Uzantilar["." + x] = t; }
        E(Tur.Uygulama, "lnk url exe appref-ms");
        E(Tur.Belge, "pdf doc docx odt rtf txt md xls xlsx csv ods ppt pptx odp epub");
        E(Tur.Resim, "png jpg jpeg gif webp bmp svg heic avif tif tiff ico psd");
        E(Tur.Video, "mp4 mkv mov avi webm m4v wmv");
        E(Tur.Muzik, "mp3 wav flac m4a ogg opus aac wma");
        E(Tur.Arsiv, "zip rar 7z tar gz bz2 xz iso");
        E(Tur.Kurulum, "msi msix msixbundle appx appxbundle");
        E(Tur.Kod, "cs js ts py java c cpp h html css json xml yml yaml sql sh ps1 ipynb kt go rs php");
    }

    public static Tur Bul(string ad, bool klasor = false) => klasor ? Tur.Klasor : Uzantilar.GetValueOrDefault(Path.GetExtension(ad), Tur.Diger);

    public static string Ad(Tur t) => t switch
    {
        Tur.Uygulama => Dil.C("Uygulamalar"), Tur.Klasor => Dil.C("Klasörler"), Tur.Belge => Dil.C("Belgeler"), Tur.Resim => Dil.C("Resimler"), Tur.Video => Dil.C("Videolar"),
        Tur.Muzik => Dil.C("Müzik"), Tur.Arsiv => Dil.C("Arşivler"), Tur.Kurulum => Dil.C("Kurulum dosyaları"), Tur.Kod => Dil.C("Kod"), _ => Dil.C("Diğer"),
    };
}
