using System.Text.Json;

namespace Tidebar.Core.YapayZeka;

/// <summary>Claude Code'un oturum kayıtları. Kayıt biçimi belgeli değildir, tanınmayan satır atlanır.</summary>
public sealed class ClaudeKullanimi(string projeler) : OturumKayitlari(projeler)
{
    protected override void Satir(ReadOnlyMemory<byte> satir, Dosya d)
    {
        var baslik = satir.Span.IndexOf("\"aiTitle\""u8) >= 0;
        if (!baslik && satir.Span.IndexOf("\"usage\""u8) < 0) return;
        try
        {
            using var belge = JsonDocument.Parse(satir);
            var k = belge.RootElement;
            if (k.ValueKind != JsonValueKind.Object || !k.TryGetProperty("type", out var tur)) return;
            if (baslik && tur.ValueEquals("ai-title")) { d.Ad = k.GetProperty("aiTitle").GetString() ?? ""; return; }
            if (!tur.ValueEquals("assistant")) return;
            if (!k.TryGetProperty("message", out var ileti) || !ileti.TryGetProperty("usage", out var u) || !ileti.TryGetProperty("id", out var kimlik)) return;
            if (!k.TryGetProperty("timestamp", out var z) || !z.TryGetDateTime(out var zaman)) return;
            var yeni = (Zaman: zaman.ToLocalTime(),
                Token: GeminiProtokolu.Sayi(u, "input_tokens") + GeminiProtokolu.Sayi(u, "cache_creation_input_tokens") + GeminiProtokolu.Sayi(u, "output_tokens"),
                Onbellek: GeminiProtokolu.Sayi(u, "cache_read_input_tokens"));
            var ad = kimlik.GetString() ?? "";
            // Aynı yanıtın sonraki satırı daha güncel sayıyı taşır; öncekinin yerine geçer.
            if (ad == d.SonKimlik) d.Ekle(d.SonYanit.Zaman, -d.SonYanit.Token, -d.SonYanit.Onbellek);
            d.Ekle(yeni.Zaman, yeni.Token, yeni.Onbellek);
            (d.SonKimlik, d.SonYanit) = (ad, yeni);
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or KeyNotFoundException) { }
    }
}
