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

    /// <summary>
    /// Kenardaki boşluğu atıp çizimi kare bir alanın ortasına koyar, böylece ikonlar aynı boyda görünür.
    /// Köşeleri dolu kare ikon gözü yuvarlaktan büyük doldurduğu için biraz daha pay alır.
    /// </summary>
    /// <param name="kutuda">İkon ortak bir kutuya konacak. Kutuyu kendisi dolduran kare ikon pay almaz.</param>
    /// <returns>Yeni pikseller, karenin kenarı ve çizimin dolu bir kare olup olmadığı. Çizim boşsa null.</returns>
    public static (byte[] Bgra, int Kenar, bool Kare)? Esitle(byte[] bgra, int en, int boy, bool kutuda = false)
    {
        int sol = en, sag = -1, ust = boy, alt = -1;
        var dolu = 0;
        for (var y = 0; y < boy; y++)
            for (var x = 0; x < en; x++)
                if (bgra[(y * en + x) * 4 + 3] > 24) { dolu++; sol = Math.Min(sol, x); sag = Math.Max(sag, x); ust = Math.Min(ust, y); alt = Math.Max(alt, y); }
        if (sag < 0) return null;
        var (w, h) = (sag - sol + 1, alt - ust + 1);
        var uzun = Math.Max(w, h);
        var kare = dolu > uzun * uzun * 0.9;
        var kenar = (int)Math.Ceiling(uzun * (!kare ? 1.02 : kutuda ? 1 : 1.12));
        var yeni = new byte[kenar * kenar * 4];
        var (kx, ky) = ((kenar - w) / 2, (kenar - h) / 2);
        for (var y = 0; y < h; y++) Array.Copy(bgra, ((ust + y) * en + sol) * 4, yeni, ((ky + y) * kenar + kx) * 4, w * 4);
        return (yeni, kenar, kare);
    }
}
