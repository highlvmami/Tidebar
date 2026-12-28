namespace Tidebar.Core;

/// <param name="Islemci">Sürecin baştan beri harcadığı işlemci süresi, 100 nanosaniye.</param>
/// <param name="Baslama">Başlama anı; numarası yeniden kullanılan süreci ayırır.</param>
public readonly record struct SurecOkumasi(int Kimlik, string Ad, long Islemci, long Baslama, long Bellek);

/// <param name="Cekirdek">Ortalama kaç çekirdeği doldurduğu; 1 bir çekirdeğin tamamıdır.</param>
public sealed record UygulamaYuku(string Ad, double Cekirdek, long Bellek);

public static class YukOlcumu
{
    /// <summary>İki okumanın farkı. Aynı adlı süreçler toplanır, en yoran başta gelir.</summary>
    public static List<UygulamaYuku> Fark(IReadOnlyList<SurecOkumasi> eski, IReadOnlyList<SurecOkumasi> yeni, TimeSpan sure)
    {
        if (sure <= TimeSpan.Zero) return [];
        var once = eski.ToDictionary(s => (s.Kimlik, s.Baslama), s => s.Islemci);
        return [.. yeni.GroupBy(s => s.Ad, StringComparer.OrdinalIgnoreCase)
            // Arada açılan sürecin bütün süresi bu aralıkta harcanmıştır.
            .Select(g => new UygulamaYuku(g.First().Ad, g.Sum(s => Math.Max(0, s.Islemci - once.GetValueOrDefault((s.Kimlik, s.Baslama)))) / (double)sure.Ticks, g.Sum(s => s.Bellek)))
            .OrderByDescending(u => u.Cekirdek).ThenByDescending(u => u.Bellek)];
    }
}

/// <summary>Öndeki uygulama dışında, işlemciyi uzun süre aralıksız yoranı bulur. Kısa yükselmeler sayılmaz.</summary>
public sealed class KasmaDedektifi
{
    public const double Sinir = 0.8;
    public static readonly TimeSpan Sure = TimeSpan.FromMinutes(4), Tekrar = TimeSpan.FromHours(3), Ara = TimeSpan.FromMinutes(20);

    /// <summary>Kapatılması Windows'u bozan veya Tidebar'ın kendisi olanlar.</summary>
    private static readonly HashSet<string> Sayilmaz = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "Idle", "System", "Registry", "Memory Compression", "Secure System", "svchost", "dwm", "csrss", "smss", "wininit", "winlogon", "services", "lsass", "explorer",
        "fontdrvhost", "sihost", "ctfmon", "audiodg", "MsMpEng", "TidebarApp", "Tidebar.Bekci",
    };

    private readonly Dictionary<string, DateTime> _basi = new(StringComparer.OrdinalIgnoreCase), _soylenen = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _son = DateTime.MinValue;

    public static bool Sayilir(string ad) => !Sayilmaz.Contains(ad);

    /// <summary>Ölçüm kesintiye uğradı, süreler baştan sayılır.</summary>
    public void Sifirla() => _basi.Clear();

    /// <returns>Şimdi haber verilecek uygulama, yoksa null.</returns>
    public UygulamaYuku? Bak(IReadOnlyList<UygulamaYuku> yukler, string? onde, IReadOnlyCollection<string> sessiz, DateTime simdi)
    {
        var yoran = yukler.Where(u => u.Cekirdek >= Sinir && Sayilir(u.Ad) && !u.Ad.Equals(onde, StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var ad in _basi.Keys.Except(yoran.Select(u => u.Ad), StringComparer.OrdinalIgnoreCase).ToList()) _basi.Remove(ad);
        foreach (var u in yoran) _basi.TryAdd(u.Ad, simdi);
        if (simdi - _son < Ara) return null;
        var bulunan = yoran.FirstOrDefault(u => simdi - _basi[u.Ad] >= Sure && !sessiz.Contains(u.Ad, StringComparer.OrdinalIgnoreCase)
            && (!_soylenen.TryGetValue(u.Ad, out var s) || simdi - s >= Tekrar));
        if (bulunan is not null) _son = _soylenen[bulunan.Ad] = simdi;
        return bulunan;
    }
}
