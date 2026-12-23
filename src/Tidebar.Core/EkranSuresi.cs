namespace Tidebar.Core;

public sealed class GunKaydi
{
    public Dictionary<string, int> Uygulamalar { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Aynı uygulamada en az on dakika süren çalışmaların toplamı, saniye.</summary>
    public int Odak { get; set; }
    public int Gecis { get; set; }
    public double FareMetre { get; set; }
    public int Toplam => Uygulamalar.Values.Sum();
    /// <summary>Odakla geçen sürenin yüzdesi.</summary>
    public int Puan => Toplam == 0 ? 0 : Math.Min(100, 100 * Odak / Toplam);
}

public sealed class SureVerisi
{
    public Dictionary<DateOnly, GunKaydi> Gunler { get; set; } = [];

    public GunKaydi Gun(DateOnly g) => Gunler.TryGetValue(g, out var k) ? k : Gunler[g] = new();

    public void Eskileri(DateOnly bugun, int gun = 100) { foreach (var g in Gunler.Keys.Where(g => g < bugun.AddDays(-gun)).ToList()) Gunler.Remove(g); }

    public IReadOnlyList<(string Ad, int Saniye)> EnCok(DateOnly bas, DateOnly bit, int n) =>
        [.. Aralik(bas, bit).SelectMany(k => k.Uygulamalar).GroupBy(u => u.Key, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, g.Sum(x => x.Value))).OrderByDescending(x => x.Item2).Take(n)];

    public IEnumerable<GunKaydi> Aralik(DateOnly bas, DateOnly bit) => Gunler.Where(g => g.Key >= bas && g.Key <= bit).Select(g => g.Value);
}

/// <summary>Öndeki uygulamayı saniye saniye toplar.</summary>
public sealed class SureSayaci(SureVerisi veri)
{
    public const int OdakEsigi = 600;
    private string? _son;
    private int _seri;

    public void Ekle(DateOnly gun, string? uygulama, int saniye)
    {
        if (uygulama is null) { (_son, _seri) = (null, 0); return; }
        var k = veri.Gun(gun);
        k.Uygulamalar[uygulama] = k.Uygulamalar.GetValueOrDefault(uygulama) + saniye;
        if (_son != uygulama) { if (_son is not null) k.Gecis++; (_son, _seri) = (uygulama, 0); }
        var once = _seri;
        _seri += saniye;
        // Eşik aşıldığı an önceki dakikalar da odak sayılır.
        if (_seri >= OdakEsigi) k.Odak += once < OdakEsigi ? _seri : saniye;
    }
}

public static class Mesafe
{
    private static readonly (double Km, string Ad)[] Yollar =
    [
        (0.1, Dil.C("Bir futbol sahasını boydan boya geçtin")), (0.3, Dil.C("Eyfel Kulesi'ni bir kez tırmandın")), (1, Dil.C("Galata Köprüsü'nü iki kez geçtin")), (3, Dil.C("Kordon'u baştan sona yürüdün")),
        (10, Dil.C("Boğaz'ı kıyıdan epey dolaştın")), (30, Dil.C("Turgutlu'dan Manisa'ya gittin")), (50, Dil.C("Turgutlu'dan İzmir'e gittin")), (100, Dil.C("İzmir'den Aydın'a gittin")), (330, Dil.C("İzmir'den Bursa'ya gittin")), (580, Dil.C("İzmir'den Ankara'ya gittin")),
    ];

    public static string Anlat(double metre)
    {
        var km = metre / 1000;
        return Yollar.LastOrDefault(y => km >= y.Km).Ad ?? Dil.C("Daha yolun başındasın");
    }

    public static string Yaz(double metre) => metre < 1000 ? $"{metre:0} m" : $"{metre / 1000:0.0} km";
    public static string Sure(int sn) => sn < 60 ? Dil.C("1 dakikadan az") : sn < 3600 ? Dil.B($"{sn / 60} dk") : Dil.B($"{sn / 3600} sa {sn / 60 % 60} dk");
}
