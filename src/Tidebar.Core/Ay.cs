namespace Tidebar.Core;

/// <summary>Ayın evresi. Ortalama kavuşum süresinden hesaplanır, birkaç saat yanılabilir.</summary>
public static class Ay
{
    private const double Donem = 29.530588853;
    private static readonly DateTime YeniAy = new(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
    private static readonly string[] Adlar = [Dil.C("Yeni ay"), Dil.C("Hilal"), Dil.C("İlk dördün"), Dil.C("Şişkin ay"), Dil.C("Dolunay"), Dil.C("Şişkin ay"), Dil.C("Son dördün"), Dil.C("Hilal")];

    /// <returns>0 yeni ay, 0,5 dolunay.</returns>
    public static double Evre(DateTime utc)
    {
        var e = (utc - YeniAy).TotalDays % Donem / Donem;
        return e < 0 ? e + 1 : e;
    }

    public static string Ad(double evre) => Adlar[(int)Math.Floor(evre * 8 + 0.5) % 8];

    /// <summary>Yüzeyin aydınlık oranı.</summary>
    public static double Aydinlik(double evre) => (1 - Math.Cos(2 * Math.PI * evre)) / 2;
}
