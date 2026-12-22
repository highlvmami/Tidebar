using Tidebar.Core;

namespace Tidebar.Native;

/// <summary>Izgara hesapları.</summary>
public static class Izgara
{
    public const int Bosluk = 8;
    public readonly record struct Oran(double Sol, double Ust, double Sag, double Alt);

    public static readonly IReadOnlyList<IReadOnlyList<Oran>> Duzenler =
    [
        [new(0, 0, 0.5, 1), new(0.5, 0, 1, 1)],
        [new(0, 0, 1 / 3.0, 1), new(1 / 3.0, 0, 2 / 3.0, 1), new(2 / 3.0, 0, 1, 1)],
        [new(0, 0, 0.5, 0.5), new(0.5, 0, 1, 0.5), new(0, 0.5, 0.5, 1), new(0.5, 0.5, 1, 1)],
        [new(0, 0, 0.66, 1), new(0.66, 0, 1, 0.5), new(0.66, 0.5, 1, 1)],
    ];

    /// <summary>Kenarlarda tam, aralarda da aynı boşluk kalır.</summary>
    public static Dikdortgen Cevir(Oran o, Dikdortgen a)
    {
        double en = a.Genislik - Bosluk, boy = a.Yukseklik - Bosluk;
        return new((int)Math.Round(a.Sol + Bosluk + o.Sol * en), (int)Math.Round(a.Ust + Bosluk + o.Ust * boy), (int)Math.Round(a.Sol + o.Sag * en), (int)Math.Round(a.Ust + o.Alt * boy));
    }

    /// <summary>n pencereyi boş yer kalmadan döşer; son satır geri kalanlarla dolar.</summary>
    public static IReadOnlyList<Oran> Dose(int n)
    {
        if (n <= 0) return [];
        var sutun = (int)Math.Ceiling(Math.Sqrt(n));
        var satir = (n + sutun - 1) / sutun;
        var l = new List<Oran>();
        for (var i = 0; i < n; i++)
        {
            var (s, k) = (i / sutun, i % sutun);
            var bu = s == satir - 1 ? n - s * sutun : sutun;
            l.Add(new((double)k / bu, (double)s / satir, (double)(k + 1) / bu, (double)(s + 1) / satir));
        }
        return l;
    }

    /// <summary>Kayıtlı her pencereye açık bir pencere bulur: önce aynı başlık, sonra aynı program. Bulunamayan -1.</summary>
    public static int[] Eslestir(IReadOnlyList<PencereYeri> kayit, IReadOnlyList<(string Yol, string Baslik)> acik)
    {
        var sonuc = Enumerable.Repeat(-1, kayit.Count).ToArray();
        var dolu = new bool[acik.Count];
        foreach (var baslikla in (bool[])[true, false])
            for (var i = 0; i < kayit.Count; i++)
                for (var j = 0; j < acik.Count && sonuc[i] < 0; j++)
                    if (!dolu[j] && acik[j].Yol.Equals(kayit[i].Yol, StringComparison.OrdinalIgnoreCase) && (!baslikla || acik[j].Baslik == kayit[i].Baslik)) (sonuc[i], dolu[j]) = (j, true);
        return sonuc;
    }
}
