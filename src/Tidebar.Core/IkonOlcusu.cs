namespace Tidebar.Core;

/// <summary>Büyük ikonu olmayan uygulamada Windows küçük ikonu boş bir çerçevenin ortasına koyar.</summary>
public static class IkonOlcusu
{
    /// <summary>Kenardaki çerçeve sayılmadan çizimin iki yönde de alanın yarısından küçük olup olmadığı.</summary>
    /// <param name="bgra">Piksel başına dört bayt, satır arası boşluksuz.</param>
    public static bool CerceveliMi(byte[] bgra, int en, int boy)
    {
        var pay = Math.Max(2, en / 16);
        int sol = en, sag = -1, ust = boy, alt = -1;
        for (var y = pay; y < boy - pay; y++)
            for (var x = pay; x < en - pay; x++)
                if (bgra[(y * en + x) * 4 + 3] > 24) { sol = Math.Min(sol, x); sag = Math.Max(sag, x); ust = Math.Min(ust, y); alt = Math.Max(alt, y); }
        return sag >= 0 && (sag - sol + 1) * 2 < en && (alt - ust + 1) * 2 < boy;
    }
}
