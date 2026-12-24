using System.Text.Json;

namespace Tidebar.Core.YapayZeka;

/// <summary>Codex'in oturum kayıtları (~/.codex/sessions). Token sayısını ve aracın kendi yazdığı üyelik limitlerini okur.</summary>
public sealed class CodexKullanimi(string oturumlar) : OturumKayitlari(oturumlar)
{
    /// <summary>Kayıtlarda görülen en yeni limit bilgisi.</summary>
    public ClaudeLimitleri? Limitler { get; private set; }

    public static string VarsayilanKlasor => Path.Combine(
        Environment.GetEnvironmentVariable("CODEX_HOME") is { Length: > 0 } k && Path.IsPathFullyQualified(k) ? k : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex"), "sessions");

    protected override void Satir(ReadOnlyMemory<byte> satir, Dosya d)
    {
        var ust = satir.Span.IndexOf("\"session_meta\""u8) >= 0;
        if (!ust && satir.Span.IndexOf("\"token_count\""u8) < 0) return;
        try
        {
            using var belge = JsonDocument.Parse(satir);
            var k = belge.RootElement;
            if (!k.TryGetProperty("type", out var tur) || !k.TryGetProperty("payload", out var y)) return;
            if (tur.ValueEquals("session_meta"))
            {
                if (y.TryGetProperty("cwd", out var c)) d.Ad = Path.GetFileName((c.GetString() ?? "").TrimEnd('\\', '/'));
                return;
            }
            if (!y.TryGetProperty("type", out var alt) || !alt.ValueEquals("token_count") || !k.TryGetProperty("timestamp", out var z) || !z.TryGetDateTime(out var zaman)) return;
            zaman = zaman.ToLocalTime();
            if (y.TryGetProperty("info", out var bilgi) && bilgi.ValueKind == JsonValueKind.Object && bilgi.TryGetProperty("total_token_usage", out var t))
            {
                // Aynı toplam üst üste yazılabilir; yalnızca artan kısım sayılır.
                var yeni = (Girdi: GeminiProtokolu.Sayi(t, "input_tokens"), Onbellek: GeminiProtokolu.Sayi(t, "cached_input_tokens"), Cikti: GeminiProtokolu.Sayi(t, "output_tokens"));
                var once = yeni.Girdi + yeni.Cikti < d.Birikmis.Girdi + d.Birikmis.Cikti ? default : d.Birikmis;
                var onbellek = Math.Max(0, yeni.Onbellek - once.Onbellek);
                var token = Math.Max(0, yeni.Girdi - once.Girdi - onbellek) + Math.Max(0, yeni.Cikti - once.Cikti);
                if (token + onbellek > 0) d.Ekle(zaman, token, onbellek);
                d.Birikmis = yeni;
            }
            if (y.TryGetProperty("rate_limits", out var l) && l.ValueKind == JsonValueKind.Object && !(zaman < Limitler?.Okundu)) LimitAl(l, zaman);
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { }
    }

    private void LimitAl(JsonElement l, DateTime zaman)
    {
        // Tek bir modele ait ek limitler genel limitin yerine geçmesin.
        if (l.TryGetProperty("limit_id", out var kimlik) && kimlik.ValueKind == JsonValueKind.String && !kimlik.ValueEquals("codex")) return;
        var (bes, hafta) = ((LimitPenceresi?)null, (LimitPenceresi?)null);
        foreach (var ad in (string[])["primary", "secondary"])
        {
            if (!l.TryGetProperty(ad, out var p) || p.ValueKind != JsonValueKind.Object || !p.TryGetProperty("used_percent", out var yuzde)) continue;
            var (dakika, sifirlanma) = (GeminiProtokolu.Sayi(p, "window_minutes"), GeminiProtokolu.Sayi(p, "resets_at"));
            if (sifirlanma <= 0) continue;
            var pencere = new LimitPenceresi(yuzde.GetDouble(), DateTimeOffset.FromUnixTimeSeconds(sifirlanma).LocalDateTime);
            if (dakika is > 0 and <= 24 * 60) bes = pencere;
            else if (dakika is >= 6 * 24 * 60 and <= 8 * 24 * 60) hafta = pencere;
        }
        if (bes is not null || hafta is not null) Limitler = new(zaman, bes, hafta);
    }
}
