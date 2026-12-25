using System.Text.Json;

namespace Tidebar.Core.Arama;

/// <summary>Aramada seçilenlerin sayısı; sık seçilen üste çıkar. Yazılan metin saklanmaz, kayıt bilgisayardan çıkmaz.</summary>
public sealed class AramaGecmisi
{
    private const int EnCok = 300;
    public sealed class Kayit { public double Puan { get; set; } public DateTime Son { get; set; } }

    private readonly string _dosya;
    private readonly Dictionary<string, Kayit> _k = [];

    public AramaGecmisi(string dosya)
    {
        _dosya = dosya;
        try { if (File.Exists(dosya)) _k = JsonSerializer.Deserialize<Dictionary<string, Kayit>>(File.ReadAllText(dosya)) ?? []; }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { }
    }

    public void Secildi(string anahtar, DateTime simdi)
    {
        if (!_k.TryGetValue(anahtar, out var k)) _k[anahtar] = k = new Kayit { Son = simdi };
        (k.Puan, k.Son) = (Eskit(k, simdi) + 1, simdi);
        if (_k.Count > EnCok) _k.Remove(_k.MinBy(x => Eskit(x.Value, simdi)).Key);
        try { Dosya.AtomikYaz(_dosya, JsonSerializer.Serialize(_k)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    public bool Var(string anahtar) => _k.ContainsKey(anahtar);

    /// <summary>Hiç seçilmemişler kendi sırasında, sonda kalır.</summary>
    public IReadOnlyList<T> Sirala<T>(IEnumerable<T> l, Func<T, string?> anahtar, DateTime simdi) =>
        [.. l.OrderByDescending(x => anahtar(x) is { } a && _k.TryGetValue(a, out var k) ? Eskit(k, simdi) : 0)];

    public void Unut()
    {
        _k.Clear();
        try { File.Delete(_dosya); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Üç haftada yarıya iner; bir dönem çok kullanılan sonsuza dek üstte kalmaz.</summary>
    private static double Eskit(Kayit k, DateTime simdi) => k.Puan * Math.Pow(0.5, Math.Max(0, (simdi - k.Son).TotalDays) / 21);
}
