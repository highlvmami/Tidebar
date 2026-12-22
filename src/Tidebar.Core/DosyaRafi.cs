using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Adaya bırakılan dosyaların yolları. Dosyaları kopyalamaz, taşımaz ve silmez.</summary>
public sealed class DosyaRafi
{
    public const int EnFazla = 30;
    private readonly string _dosya;
    private readonly List<string> _yollar;

    public DosyaRafi(string dosya)
    {
        _dosya = dosya;
        _yollar = Oku(dosya);
    }

    public IReadOnlyList<string> Yollar => _yollar;
    public event Action? Degisti;

    public void Ekle(IEnumerable<string> yollar)
    {
        var yeni = yollar.Where(y => !_yollar.Contains(y, StringComparer.OrdinalIgnoreCase)).Take(EnFazla - _yollar.Count).ToList();
        if (yeni.Count == 0) return;
        _yollar.AddRange(yeni);
        Kaydet();
    }

    public void Cikar(string yol) { if (_yollar.Remove(yol)) Kaydet(); }
    public void Bosalt() { _yollar.Clear(); Kaydet(); }

    private void Kaydet()
    {
        try { Dosya.AtomikYaz(_dosya, JsonSerializer.Serialize(_yollar)); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        Degisti?.Invoke();
    }

    private static List<string> Oku(string dosya)
    {
        try
        {
            if (!File.Exists(dosya)) return [];
            return JsonSerializer.Deserialize<List<string?>>(File.ReadAllText(dosya))?.OfType<string>().Take(EnFazla).ToList() ?? [];
        }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { return []; }
    }
}
