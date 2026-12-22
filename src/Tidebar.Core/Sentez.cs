namespace Tidebar.Core;

public enum SesTuru { Tik, Ac, Kapat, Kagit, Basari, Hata, Acilis, Kapanis, Rozet }

/// <summary>Kısa sesleri hazır dosya kullanmadan hesaplar. Sonuç 16 bit stereo WAV'dır.</summary>
public static class Sentez
{
    public const int Hz = 44100;

    /// <param name="yon">-1 sol, 0 orta, 1 sağ.</param>
    public static byte[] Uret(SesTuru tur, double siddet = 0.5, double yon = 0) => tur switch
    {
        SesTuru.Tik => Wav(0.05, siddet * 0.5, yon, t => Math.Sin(2 * Math.PI * 1900 * t) * Math.Exp(-t * 110)),
        SesTuru.Ac => Wav(0.16, siddet * 0.45, yon, t => Math.Sin(2 * Math.PI * (420 * t + 1500 * t * t)) * Zarf(t, 0.16)),
        SesTuru.Kapat => Wav(0.16, siddet * 0.45, yon, t => Math.Sin(2 * Math.PI * (880 * t - 1500 * t * t)) * Zarf(t, 0.16)),
        SesTuru.Kagit => Kagit(siddet, yon),
        SesTuru.Basari => Notalar([659, 880], 0.11, siddet, yon),
        SesTuru.Hata => Notalar([330, 247], 0.13, siddet, yon),
        SesTuru.Rozet => Notalar([523, 659, 784, 1047], 0.09, siddet, yon),
        SesTuru.Acilis => Notalar([392, 523, 659, 784], 0.16, siddet, yon),
        _ => Notalar([784, 659, 523, 392], 0.14, siddet, yon),
    };

    private static byte[] Notalar(double[] f, double uzunluk, double siddet, double yon) =>
        Wav(uzunluk * f.Length + 0.25, siddet * 0.4, yon, t =>
        {
            var toplam = 0.0;
            for (var i = 0; i < f.Length; i++)
            {
                var u = t - i * uzunluk;
                if (u > 0) toplam += (Math.Sin(2 * Math.PI * f[i] * u) + 0.25 * Math.Sin(4 * Math.PI * f[i] * u)) * Math.Min(1, u * 200) * Math.Exp(-u * 9);
            }
            return toplam * 0.7;
        });

    private static byte[] Kagit(double siddet, double yon)
    {
        var r = new Random(7);
        double onceki = 0, buruk = 0;
        return Wav(0.55, siddet * 0.6, yon, t =>
        {
            var g = r.NextDouble() * 2 - 1;
            var tiz = g - onceki; // Basit yüksek geçiren süzgeç: hışırtı.
            onceki = g;
            if (r.NextDouble() < 0.0016) buruk = 1;
            buruk *= 0.9975;
            return tiz * (0.12 + buruk * 0.8) * Zarf(t, 0.55);
        });
    }

    private static double Zarf(double t, double sure) => Math.Min(1, t * 120) * Math.Max(0, 1 - t / sure);

    public static byte[] Wav(double sure, double siddet, double yon, Func<double, double> ornek)
    {
        var n = (int)(sure * Hz);
        var veri = new byte[44 + n * 4];
        using var y = new BinaryWriter(new MemoryStream(veri));
        y.Write("RIFF"u8); y.Write(36 + n * 4); y.Write("WAVEfmt "u8); y.Write(16); y.Write((short)1); y.Write((short)2);
        y.Write(Hz); y.Write(Hz * 4); y.Write((short)4); y.Write((short)16); y.Write("data"u8); y.Write(n * 4);
        yon = Math.Clamp(yon, -1, 1);
        // Eşit güç: ortada da uçlarda da aynı yükseklikte duyulur.
        var (sol, sag) = (Math.Cos((yon + 1) * Math.PI / 4), Math.Sin((yon + 1) * Math.PI / 4));
        for (var i = 0; i < n; i++)
        {
            var d = Math.Clamp(ornek((double)i / Hz) * siddet, -1, 1) * short.MaxValue;
            y.Write((short)(d * sol)); y.Write((short)(d * sag));
        }
        return veri;
    }
}
