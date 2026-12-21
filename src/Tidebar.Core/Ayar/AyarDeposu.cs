using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Tidebar.Core.Ayar;

/// <summary>Ayarları okur, eski şemaları taşır ve güvenli biçimde yazar.</summary>
public sealed class AyarDeposu
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>n. öğe, n+1 numaralı şemayı n+2'ye taşır.</summary>
    private static readonly Action<JsonObject>[] Tasimalar = [];

    private readonly string _yol;

    public AyarDeposu(string yol)
    {
        _yol = yol;
        Simdiki = Yukle();
    }

    public Ayarlar Simdiki { get; private set; }

    /// <summary>Okunamayan bir ayar dosyası bulunduysa yedeğinin yolu.</summary>
    public string? BozukYedek { get; private set; }

    public event Action? Degisti;

    public void Degistir(Action<Ayarlar> degisiklik)
    {
        degisiklik(Simdiki);
        Dosya.AtomikYaz(_yol, JsonSerializer.Serialize(Simdiki, Secenekler));
        Degisti?.Invoke();
    }

    private Ayarlar Yukle()
    {
        if (!File.Exists(_yol)) return new Ayarlar();
        try
        {
            var kok = JsonNode.Parse(File.ReadAllText(_yol)) as JsonObject
                ?? throw new JsonException("Ayar dosyası bir nesne değil.");
            var sema = kok[nameof(Ayarlar.SemaSurumu)]?.GetValue<int>() ?? 1;
            for (; sema < Ayarlar.GuncelSema; sema++)
            {
                Tasimalar[sema - 1](kok);
                kok[nameof(Ayarlar.SemaSurumu)] = sema + 1;
            }
            return kok.Deserialize<Ayarlar>(Secenekler) ?? new Ayarlar();
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException)
        {
            BozukYedek = $"{_yol}.bozuk-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(_yol, BozukYedek, overwrite: true);
            return new Ayarlar();
        }
    }
}
