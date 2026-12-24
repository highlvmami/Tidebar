namespace Tidebar.Core;

public enum SaatYuzu { Dijital, Ibreli, Yazili, Ikili, KumSaati, Halkalar, Gunes, Yaprakli }

/// <summary>Saatin başka biçimlerde söylenişi.</summary>
public static class SaatYazisi
{
    private static readonly string[] Yalin = ["on iki", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz", "on", "on bir"];
    private static readonly string[] Belirtme = ["on ikiyi", "biri", "ikiyi", "üçü", "dördü", "beşi", "altıyı", "yediyi", "sekizi", "dokuzu", "onu", "on biri"];
    private static readonly string[] Yonelme = ["on ikiye", "bire", "ikiye", "üçe", "dörde", "beşe", "altıya", "yediye", "sekize", "dokuza", "ona", "on bire"];
    private static readonly string[] Dakikalar = ["", "beş", "on", "çeyrek", "yirmi", "yirmi beş"];

    private static readonly string[] Ingilizce = ["twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven"];
    private static readonly string[] IngilizceDakikalar = ["", "five", "ten", "quarter", "twenty", "twenty-five"];

    /// <summary>"üçü çeyrek geçiyor", "dörde on var", "yarım". En yakın beş dakikaya yuvarlar.</summary>
    public static string Yazili(TimeOnly t)
    {
        var d = (int)Math.Round((t.Hour * 60 + t.Minute) / 5.0, MidpointRounding.AwayFromZero) * 5 % 1440;
        var (s, dk) = (d / 60 % 12, d % 60);
        if (Dil.Ingilizce)
            return dk switch
            {
                0 => $"{Ingilizce[s]} o'clock",
                30 => $"half past {Ingilizce[s]}",
                < 30 => $"{IngilizceDakikalar[dk / 5]} past {Ingilizce[s]}",
                _ => $"{IngilizceDakikalar[(60 - dk) / 5]} to {Ingilizce[(s + 1) % 12]}",
            };
        return dk switch
        {
            0 => $"saat {Yalin[s]}",
            30 => d / 60 == 0 || s == 0 ? "yarım" : $"{Yalin[s]} buçuk",
            < 30 => $"{Belirtme[s]} {Dakikalar[dk / 5]} geçiyor",
            _ => $"{Yonelme[(s + 1) % 12]} {Dakikalar[(60 - dk) / 5]} var",
        };
    }

    /// <summary>Güneşin veya ayın ufuktan ufka yolunun ne kadarını geçtiği. Gündüz 06:00-20:00, gece kalan saatlerdir.</summary>
    public static (bool Gunduz, double Oran) GokYolu(TimeOnly t)
    {
        double d = t.Hour * 60 + t.Minute;
        return d is >= 360 and < 1200 ? (true, (d - 360) / 840) : (false, (d >= 1200 ? d - 1200 : d + 240) / 600);
    }

    /// <summary>Her basamak ayrı sütundur, sütunda en alttaki kutu 1, üstündekiler 2, 4 ve 8.</summary>
    public static IReadOnlyList<int> Ikili(TimeOnly t) => [t.Hour / 10, t.Hour % 10, t.Minute / 10, t.Minute % 10];
}
