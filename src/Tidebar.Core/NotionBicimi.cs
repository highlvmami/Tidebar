using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tidebar.Core;

/// <summary>Not defterindeki notu Notion sayfasına çevirir.</summary>
public static partial class NotionBicimi
{
    public const string Surum = "2025-09-03", SayfaAdresi = "https://api.notion.com/v1/pages";
    public const int EnFazlaBlok = 100;
    private const int EnUzunParca = 2000, EnFazlaParca = 100;

    public static string EkAdresi(string sayfa) => $"https://api.notion.com/v1/blocks/{sayfa}/children";

    /// <returns>Sayfa bağlantısındaki 32 haneli kimlik; yoksa null.</returns>
    public static string? SayfaKimligi(string baglanti)
    {
        baglanti = baglanti.Trim();
        if (Uri.TryCreate(baglanti, UriKind.Absolute, out var u)) baglanti = u.AbsolutePath;
        return Kimlik().Matches(baglanti.Replace("-", "")) is { Count: > 0 } m ? m[^1].Value.ToLowerInvariant() : null;
    }

    /// <returns>İlk istek sayfayı açar, sonrakiler kalan blokları yüzer yüzer ekler.</returns>
    public static IReadOnlyList<string> Istekler(string ustSayfa, string metin, string baslik)
    {
        var bloklar = NotBicimi.Coz(metin).ToList();
        // Notun ilk başlığı sayfanın adı olur, sayfada bir daha yazmaz.
        if (bloklar.Count > 0 && bloklar[0].Tur is BlokTuru.Baslik or BlokTuru.AltBaslik && bloklar[0].Metin.Trim() == baslik.Trim()) bloklar.RemoveAt(0);
        var parcalar = bloklar.Select(Blok).Chunk(EnFazlaBlok).ToList();
        var l = new List<string>
        {
            new JsonObject
            {
                ["parent"] = new JsonObject { ["type"] = "page_id", ["page_id"] = ustSayfa },
                ["properties"] = new JsonObject { ["title"] = new JsonObject { ["title"] = new JsonArray(Yazi(baslik, ParcaTuru.Duz)) } },
                ["children"] = new JsonArray([.. parcalar.FirstOrDefault() ?? []]),
            }.ToJsonString(),
        };
        l.AddRange(parcalar.Skip(1).Select(p => new JsonObject { ["children"] = new JsonArray([.. p]) }.ToJsonString()));
        return l;
    }

    private static JsonNode Blok(NotBlogu b)
    {
        var tur = b.Tur switch
        {
            BlokTuru.Baslik => "heading_1", BlokTuru.AltBaslik => "heading_2", BlokTuru.Madde => "bulleted_list_item", BlokTuru.Is or BlokTuru.BitenIs => "to_do",
            BlokTuru.Alinti => "quote", BlokTuru.Kod => "code", _ => "paragraph",
        };
        var parcalar = b.Tur == BlokTuru.Kod ? [(ParcaTuru.Duz, b.Metin)] : NotBicimi.Parcala(b.Metin);
        var ic = new JsonObject { ["rich_text"] = new JsonArray([.. parcalar.SelectMany(p => Bol(p.Item2).Select(m => Yazi(m, p.Item1))).Take(EnFazlaParca)]) };
        if (tur == "to_do") ic["checked"] = b.Tur == BlokTuru.BitenIs;
        if (tur == "code") ic["language"] = "plain text";
        return new JsonObject { ["object"] = "block", ["type"] = tur, [tur] = ic };
    }

    private static IEnumerable<string> Bol(string m)
    {
        for (var i = 0; i < m.Length;)
        {
            var n = Math.Min(EnUzunParca, m.Length - i);
            // Emoji gibi iki parçalı karakter ortadan bölünmesin.
            if (i + n < m.Length && char.IsHighSurrogate(m[i + n - 1])) n--;
            yield return m.Substring(i, n);
            i += n;
        }
    }

    private static JsonNode Yazi(string m, ParcaTuru t)
    {
        var o = new JsonObject { ["type"] = "text", ["text"] = new JsonObject { ["content"] = m } };
        if (t != ParcaTuru.Duz) o["annotations"] = new JsonObject { [t switch { ParcaTuru.Kalin => "bold", ParcaTuru.Egik => "italic", _ => "code" }] = true };
        return o;
    }

    /// <returns>Açılan sayfanın kimliği ve adresi.</returns>
    public static (string Kimlik, string Adres)? Yanit(string json)
    {
        try
        {
            return JsonNode.Parse(json) is JsonObject o && (string?)o["id"] is { } id && SayfaKimligi(id) is { } k
                ? (k, (string?)o["url"] is { } u && Uri.TryCreate(u, UriKind.Absolute, out var a) && a.Scheme == "https" && (a.Host.EndsWith(".notion.so", StringComparison.Ordinal) || a.Host == "notion.so" || a.Host.EndsWith(".notion.com", StringComparison.Ordinal)) ? u : "") : null;
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException) { return null; }
    }

    [GeneratedRegex("[0-9a-fA-F]{32}")] private static partial Regex Kimlik();
}
