using System.Text.Json;

namespace Tidebar.Core.YapayZeka;

/// <param name="Nereden">"panel" veya "komut".</param>
/// <param name="Hata">Başarılıysa boş.</param>
public sealed record IsKaydi(DateTime Zaman, string Is, string Nereden, long Girdi, long Cikti, string Hata = "");

/// <summary>Gemini'ye verilen işlerin kaydı. Gönderilen metin ve yanıt yazılmaz, yalnızca işin türü ve token sayısı tutulur.</summary>
public sealed class IsGunlugu(string dosya)
{
    private const int EnFazla = 1000;
    private readonly List<IsKaydi> _kayitlar = Oku(dosya);

    public IReadOnlyList<IsKaydi> Kayitlar => _kayitlar;

    public event Action? Degisti;

    public void Ekle(IsKaydi k)
    {
        _kayitlar.Add(k);
        if (_kayitlar.Count > EnFazla) _kayitlar.RemoveRange(0, _kayitlar.Count - EnFazla);
        // Günlük yazılamadı diye gelen yanıt kaybolmasın.
        try { Dosya.AtomikYaz(dosya, JsonSerializer.Serialize(_kayitlar)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        Degisti?.Invoke();
    }

    public void Temizle()
    {
        _kayitlar.Clear();
        File.Delete(dosya);
        Degisti?.Invoke();
    }

    public (int Istek, long Token) Gun(DateTime gun)
    {
        var o = _kayitlar.Where(k => k.Zaman.Date == gun.Date).ToList();
        return (o.Count, o.Sum(k => k.Girdi + k.Cikti));
    }

    private static List<IsKaydi> Oku(string dosya)
    {
        try { return File.Exists(dosya) ? JsonSerializer.Deserialize<List<IsKaydi>>(File.ReadAllText(dosya)) ?? [] : []; }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { return []; }
    }
}
