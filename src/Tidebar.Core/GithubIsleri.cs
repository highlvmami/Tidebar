using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tidebar.Core;

/// <param name="Sonuc">Çalışma bitmediyse null.</param>
public sealed record GithubIsi(long Kimlik, string Ad, bool Suruyor, bool? Sonuc, string Adres);

/// <summary>Herkese açık bir deponun son GitHub Actions çalışmaları. Oturum veya anahtar istemez.</summary>
public static partial class GithubIsleri
{
    /// <returns>"sahip/depo". Yazılan metin depo adı veya GitHub adresi değilse null.</returns>
    public static string? DepoAdi(string metin) =>
        DepoDeseni().Match(metin.Trim()) is { Success: true } m && m.Groups[2].Value is not ("." or "..") ? $"{m.Groups[1].Value}/{m.Groups[2].Value}" : null;

    public static string Adres(string depo) => $"https://api.github.com/repos/{depo}/actions/runs?per_page=5";

    /// <summary>Bir gönderim birden çok iş akışını başlatabilir; en yeniden eskiye son birkaç çalışma döner. Okunamazsa null.</summary>
    public static IReadOnlyList<GithubIsi>? Coz(string json)
    {
        try { return JsonNode.Parse(json)?["workflow_runs"] is JsonArray a ? [.. a.OfType<JsonNode>().Select(Al)] : null; }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException or ArgumentNullException) { return null; }

        static GithubIsi Al(JsonNode i)
        {
            var adres = (string?)i["html_url"] ?? "";
            var bitti = (string?)i["status"] == "completed";
            bool? sonuc = !bitti ? null : (string?)i["conclusion"] switch
            {
                "success" => true,
                "failure" or "timed_out" or "startup_failure" => false,
                _ => null, // İptal edilen veya atlanan çalışma başarı da hata da değildir.
            };
            return new((long)i["id"]!, (string?)i["name"] ?? Dil.C("Çalışma"), !bitti, sonuc, adres.StartsWith("https://github.com/", StringComparison.Ordinal) ? adres : "");
        }
    }

    /// <summary>Önceki bakıştan sonra biten çalışmalar. İlk bakışta boştur: Tidebar açılmadan önce biten çalışma haber değildir.</summary>
    public static IReadOnlyList<GithubIsi> Bitenler(IReadOnlyList<GithubIsi>? onceki, IReadOnlyList<GithubIsi> simdi)
    {
        if (onceki is null) return [];
        var enYeni = onceki.Count == 0 ? 0 : onceki.Max(o => o.Kimlik);
        return [.. simdi.Where(i => !i.Suruyor && (i.Kimlik > enYeni || onceki.Any(o => o.Kimlik == i.Kimlik && o.Suruyor)))];
    }

    [GeneratedRegex(@"^(?:https://github\.com/)?([A-Za-z0-9-]{1,39})/([A-Za-z0-9._-]{1,100}?)(?:\.git)?/?$")]
    private static partial Regex DepoDeseni();
}
