using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tidebar.Core.YapayZeka;

/// <param name="Yuzde">Limitin dolan kısmı, 0-100.</param>
public sealed record LimitPenceresi(double Yuzde, DateTime Sifirlanma);

/// <summary>Claude Code'un durum satırına verdiği üyelik limitleri. Bir pencere bilinmiyorsa null.</summary>
public sealed record ClaudeLimitleri(DateTime Okundu, LimitPenceresi? BesSaat, LimitPenceresi? Hafta)
{
    /// <summary>Durum satırı komutuna gelen JSON'dan limitleri alır. Limit yoksa null.</summary>
    public static ClaudeLimitleri? DurumSatirindan(string json, DateTime simdi)
    {
        try
        {
            var l = JsonNode.Parse(json)?["rate_limits"];
            var sonuc = new ClaudeLimitleri(simdi, Al(l?["five_hour"]), Al(l?["seven_day"]));
            return sonuc is { BesSaat: null, Hafta: null } ? null : sonuc;
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException) { return null; }

        static LimitPenceresi? Al(JsonNode? n) =>
            n?["used_percentage"] is { } y && n["resets_at"] is { } s
                ? new(y.GetValue<double>(), DateTimeOffset.FromUnixTimeSeconds((long)s.GetValue<double>()).LocalDateTime) : null;
    }

    /// <summary>Süresi geçen pencere sıfırlanmıştır, eski yüzde gösterilmez.</summary>
    public ClaudeLimitleri Guncel(DateTime simdi) =>
        this with { BesSaat = BesSaat?.Sifirlanma > simdi ? BesSaat : null, Hafta = Hafta?.Sifirlanma > simdi ? Hafta : null };

    public string Ozet()
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        string?[] p = [BesSaat is { } b ? string.Create(tr, $"5 saat %{b.Yuzde:0}") : null, Hafta is { } h ? string.Create(tr, $"hafta %{h.Yuzde:0}") : null];
        return string.Join(" · ", p.OfType<string>());
    }

    public static ClaudeLimitleri? Oku(string dosya)
    {
        try { return File.Exists(dosya) ? JsonSerializer.Deserialize<ClaudeLimitleri>(File.ReadAllText(dosya)) : null; }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException) { return null; }
    }

    public void Yaz(string dosya) => Dosya.AtomikYaz(dosya, JsonSerializer.Serialize(this));
}

public enum ClaudeBagDurumu { Yok, Bagli, BaskaSatirVar, Okunamadi }

/// <summary>Claude Code'un ayar dosyasındaki durum satırı kaydı. Yalnızca kullanıcı düğmeye basınca yazılır, var olan satır ezilmez.</summary>
public sealed class ClaudeBagi(string ayarDosyasi, string aracYolu)
{
    public const string Komut = "claude-durum";
    private static readonly JsonSerializerOptions Bicim = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public ClaudeBagDurumu Durum()
    {
        try
        {
            var satir = Oku()["statusLine"];
            if (satir is null) return ClaudeBagDurumu.Yok;
            return Bizim(satir) ? ClaudeBagDurumu.Bagli : ClaudeBagDurumu.BaskaSatirVar;
        }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException) { return ClaudeBagDurumu.Okunamadi; }
    }

    /// <returns>Yazıldıysa true. Başka bir durum satırı varsa dokunmaz.</returns>
    public bool Bagla()
    {
        if (Durum() != ClaudeBagDurumu.Yok) return false;
        if (File.Exists(ayarDosyasi)) File.Copy(ayarDosyasi, ayarDosyasi + ".tidebar-yedek", overwrite: true);
        var ayar = Oku();
        // Claude Code komutu Git Bash veya PowerShell'de çalıştırır; düz eğik çizgi ikisinde de geçer.
        var yol = aracYolu.Replace('\\', '/');
        ayar["statusLine"] = new JsonObject { ["type"] = "command", ["command"] = $"{(yol.Contains(' ') ? $"\"{yol}\"" : yol)} {Komut}" };
        Dosya.AtomikYaz(ayarDosyasi, ayar.ToJsonString(Bicim));
        return true;
    }

    public void Kaldir()
    {
        if (Durum() != ClaudeBagDurumu.Bagli) return;
        var ayar = Oku();
        ayar.Remove("statusLine");
        Dosya.AtomikYaz(ayarDosyasi, ayar.ToJsonString(Bicim));
    }

    private JsonObject Oku() => File.Exists(ayarDosyasi) ? JsonNode.Parse(File.ReadAllText(ayarDosyasi))!.AsObject() : [];

    private static bool Bizim(JsonNode satir) =>
        satir is JsonObject o && o["command"]?.GetValue<string>() is { } k && k.Contains("tidebar", StringComparison.OrdinalIgnoreCase) && k.EndsWith(" " + Komut, StringComparison.Ordinal);
}
