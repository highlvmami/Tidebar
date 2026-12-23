namespace Tidebar.Core;

/// <summary>Ders programından zil iletileri ve süren dersin oranı.</summary>
public static class DersZili
{
    public const int OnceDakika = 10;

    /// <summary>İki bakış arasında çalması gereken ziller. Bilgisayar uykudan geç uyandıysa eskiyen zil çalmaz.</summary>
    public static IEnumerable<string> Calanlar(IEnumerable<Ders> dersler, DateTime once, DateTime simdi)
    {
        if (simdi - once > TimeSpan.FromMinutes(5)) once = simdi.AddMinutes(-1);
        foreach (var d in dersler)
        {
            foreach (var gun in (DateTime[])[simdi.Date, simdi.Date.AddDays(1)])
            {
                if (gun.DayOfWeek != d.Gun) continue;
                var (bas, bit) = (gun + d.Bas.ToTimeSpan(), gun + d.Bit.ToTimeSpan());
                var yer = d.Yer.Length > 0 ? $", {d.Yer}" : "";
                if (Gecti(bas.AddMinutes(-OnceDakika))) yield return Dil.B($"{OnceDakika} dakika sonra {d.Ad}{yer}");
                if (Gecti(bas)) yield return Dil.B($"{d.Ad} başladı{yer}");
                if (Gecti(bit)) yield return Dil.B($"{d.Ad} bitti");
            }
        }
        bool Gecti(DateTime an) => once < an && an <= simdi;
    }

    /// <returns>Şu an süren dersin geçen kısmı, 0 ile 1 arası. Ders yoksa null.</returns>
    public static double? Oran(IEnumerable<Ders> dersler, DateTime simdi)
    {
        var s = TimeOnly.FromDateTime(simdi);
        return dersler.FirstOrDefault(d => d.Gun == simdi.DayOfWeek && d.Bas <= s && s < d.Bit) is { } d
            ? (s.ToTimeSpan() - d.Bas.ToTimeSpan()) / (d.Bit.ToTimeSpan() - d.Bas.ToTimeSpan()) : null;
    }
}
