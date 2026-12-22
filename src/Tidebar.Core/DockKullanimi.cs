using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Hangi uygulamanın günün hangi saatinde açıldığı. Yalnızca bu bilgisayarda durur.</summary>
public sealed class DockKullanimi
{
    public static readonly TimeSpan TozSuresi = TimeSpan.FromDays(14);
    private const int Dilim = 6;

    public sealed class Kayit
    {
        public DateTime Son { get; set; }
        /// <summary>Günün dört saatlik altı diliminde açılma sayısı.</summary>
        public int[] Saatler { get; set; } = new int[Dilim];
    }

    private readonly string _dosya;
    private readonly Dictionary<string, Kayit> _k;

    public DockKullanimi(string dosya)
    {
        _dosya = dosya;
        Dictionary<string, Kayit>? k = null;
        try { if (File.Exists(dosya)) k = JsonSerializer.Deserialize<Dictionary<string, Kayit>>(File.ReadAllText(dosya)); }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { }
        _k = new(k?.Where(x => x.Value is { Saatler.Length: Dilim }) ?? [], StringComparer.OrdinalIgnoreCase);
    }

    public void Acildi(string yol, DateTime simdi)
    {
        if (!_k.TryGetValue(yol, out var k)) _k[yol] = k = new Kayit();
        k.Son = simdi;
        k.Saatler[simdi.Hour / 4]++;
        Kaydet();
    }

    /// <summary>İlk kez görülen uygulama bugün açılmış sayılır, hemen tozlanmaz.</summary>
    public bool Tozlu(string yol, DateTime simdi)
    {
        if (_k.TryGetValue(yol, out var k)) return simdi - k.Son > TozSuresi;
        _k[yol] = new Kayit { Son = simdi };
        Kaydet();
        return false;
    }

    /// <summary>O saat diliminde çok açılan öne gelir, eşitler yerinde kalır.</summary>
    public IEnumerable<T> Sirala<T>(IEnumerable<T> ogeler, Func<T, string> yol, DateTime simdi) =>
        ogeler.OrderByDescending(o => _k.TryGetValue(yol(o), out var k) ? k.Saatler[simdi.Hour / 4] : 0);

    private void Kaydet()
    {
        try { Dosya.AtomikYaz(_dosya, JsonSerializer.Serialize(_k)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }
}
