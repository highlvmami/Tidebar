using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Frankfurter'ın yayımladığı Avrupa Merkez Bankası kurları. Günde bir kez değişir, anahtar istemez.</summary>
public static class Doviz
{
    public const string Adres = "https://api.frankfurter.dev/v1/latest?base=TRY&symbols=USD,EUR,GBP";

    /// <returns>Bir birimin lira karşılığı ve kurun günü. Okunamazsa null.</returns>
    public static (IReadOnlyList<(string Kod, double Lira)> Kurlar, DateOnly Gun)? Oku(string json)
    {
        try
        {
            using var b = JsonDocument.Parse(json);
            var liste = b.RootElement.GetProperty("rates").EnumerateObject().Where(x => x.Value.GetDouble() > 0).Select(x => (x.Name, 1 / x.Value.GetDouble())).ToList();
            return liste.Count == 0 ? null : (liste, DateOnly.ParseExact(b.RootElement.GetProperty("date").GetString()!, "yyyy-MM-dd"));
        }
        catch (Exception h) when (h is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or ArgumentNullException) { return null; }
    }
}
