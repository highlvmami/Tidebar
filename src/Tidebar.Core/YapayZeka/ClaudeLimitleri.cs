using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Tidebar.Core.YapayZeka;

/// <param name="Yuzde">Limitin dolan kısmı, 0-100.</param>
public sealed record LimitPenceresi(double Yuzde, DateTime Sifirlanma)
{
    public double Kalan => Math.Clamp(100 - Yuzde, 0, 100);

    /// <summary>Sıfırlanmaya kalan süre: "3 sa 24 dk", "2 gün 15 sa", "1 dk".</summary>
    public string KalanSure(DateTime simdi)
    {
        var dk = Math.Max(1, (int)Math.Ceiling((Sifirlanma - simdi).TotalMinutes));
        return dk >= 24 * 60 ? Dil.B($"{dk / (24 * 60)} gün {dk % (24 * 60) / 60} sa") : dk >= 60 ? Dil.B($"{dk / 60} sa {dk % 60} dk") : Dil.B($"{dk} dk");
    }
}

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

    /// <summary>"claude -p /usage" çıktısından limitleri alır.</summary>
    /// <returns>Yerel: komut modele gitmeden yanıtlandıysa true, modele gittiyse false, anlaşılmadıysa null.</returns>
    public static (bool? Yerel, ClaudeLimitleri? Limit) KullanimdanOku(string json, DateTime simdi)
    {
        try
        {
            var n = JsonNode.Parse(json);
            if ((string?)n?["local_command"] != "usage") return (n?["num_turns"]?.GetValue<int>() > 0 ? false : null, null);
            var metin = (string?)n["result"] ?? "";
            var l = new ClaudeLimitleri(simdi, Al("Current session"), Al("Current week (all models)"));
            return (true, l is { BesSaat: null, Hafta: null } ? null : l);

            LimitPenceresi? Al(string ad)
            {
                var m = Regex.Match(metin, $@"^{Regex.Escape(ad)}: (\d+(?:\.\d+)?)% used.*?resets (.+?) \((.+?)\)", RegexOptions.Multiline);
                return m.Success && Zaman(m.Groups[2].Value, m.Groups[3].Value, simdi) is { } z ? new(double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), z) : null;
            }
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException) { return (null, null); }
    }

    /// <summary>"agy usage --json" çıktısından Gemini modellerinin limitlerini alır. Ücretsiz planda yalnızca haftalık limit vardır.</summary>
    public static ClaudeLimitleri? AntigravitydenOku(string json, DateTime simdi)
    {
        try
        {
            var kovalar = (JsonNode.Parse(json)?["command"]?["data"]?["groups"] as JsonArray ?? [])
                .SelectMany(g => g?["buckets"] as JsonArray ?? []).Where(k => ((string?)k?["id"])?.StartsWith("gemini", StringComparison.OrdinalIgnoreCase) == true).ToList();
            var l = new ClaudeLimitleri(simdi, Al(kovalar.Find(k => !Haftalik(k) && Regex.IsMatch((string?)k!["window"] ?? "", "5|five|hour", RegexOptions.IgnoreCase))), Al(kovalar.Find(Haftalik)));
            return l is { BesSaat: null, Hafta: null } ? null : l;
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or FormatException) { return null; }

        static bool Haftalik(JsonNode? k) => (string?)k!["window"] == "weekly";
        static LimitPenceresi? Al(JsonNode? n) =>
            n?["remaining_fraction"] is { } y && (string?)n["reset_time"] is { } s
                ? new(100 - y.GetValue<double>() * 100, DateTimeOffset.Parse(s, CultureInfo.InvariantCulture).LocalDateTime) : null;
    }

    /// <summary>"Dec 23, 2:10pm" veya "2:10pm" yazısını bu bilgisayarın saatine çevirir. Yıl yazmaz, en yakın gelecek alınır.</summary>
    private static DateTime? Zaman(string yazi, string dilim, DateTime simdi)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(dilim, out var d)) return null;
        var orada = TimeZoneInfo.ConvertTime(simdi, TimeZoneInfo.Local, d);
        var gunlu = yazi.Contains(',');
        foreach (var yil in (int[])[orada.Year, orada.Year + 1])
        {
            var tam = gunlu ? $"{yil} {yazi}" : $"{orada.ToString("yyyy MMM d", CultureInfo.InvariantCulture)}, {yazi}";
            if (!DateTime.TryParseExact(tam, ["yyyy MMM d, h:mmtt", "yyyy MMM d, htt"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var z)) return null;
            if (!gunlu && z < orada) z = z.AddDays(1);
            if (z > orada.AddDays(-1)) return TimeZoneInfo.ConvertTime(z, d, TimeZoneInfo.Local);
        }
        return null;
    }

    /// <summary>Süresi geçen pencere sıfırlanmıştır, eski yüzde gösterilmez.</summary>
    public ClaudeLimitleri Guncel(DateTime simdi) =>
        this with { BesSaat = BesSaat?.Sifirlanma > simdi ? BesSaat : null, Hafta = Hafta?.Sifirlanma > simdi ? Hafta : null };

    public string Ozet()
    {
        var tr = Dil.Kultur;
        string?[] p = [BesSaat is { } b ? Dil.B($"5 saat %{b.Yuzde:0}") : null, Hafta is { } h ? Dil.B($"hafta %{h.Yuzde:0}") : null];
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
        ayar["statusLine"] = new JsonObject { ["type"] = "command", ["command"] = KomutSatiri(Komut) };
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

    /// <summary>Claude Code bu komutu işini bitirince ve onay beklerken çalıştırır.</summary>
    public const string HaberKomutu = "claude-haber";
    private static readonly (string Olay, string? Suzgec)[] Haberler = [("Stop", null), ("Notification", "permission_prompt")];

    /// <returns>Ayar dosyası okunamadıysa null.</returns>
    public bool? HaberVar()
    {
        try { return Haberler.All(h => Oku()["hooks"]?[h.Olay] is JsonArray a && a.Any(BizimHaber)); }
        catch (Exception h) when (h is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException) { return null; }
    }

    /// <summary>Var olan kancaların yanına ekler, hiçbirine dokunmaz.</summary>
    public bool HaberKur()
    {
        if (HaberVar() != false) return false;
        if (File.Exists(ayarDosyasi)) File.Copy(ayarDosyasi, ayarDosyasi + ".tidebar-yedek", overwrite: true);
        var ayar = Oku();
        if (ayar["hooks"] is null) ayar["hooks"] = new JsonObject();
        var kancalar = ayar["hooks"]!.AsObject();
        foreach (var (olay, suzgec) in Haberler)
        {
            if (kancalar[olay] is null) kancalar[olay] = new JsonArray();
            var liste = kancalar[olay]!.AsArray();
            if (liste.Any(BizimHaber)) continue;
            var kanca = new JsonObject { ["hooks"] = new JsonArray(new JsonObject { ["type"] = "command", ["command"] = KomutSatiri(HaberKomutu), ["timeout"] = 10 }) };
            if (suzgec is not null) kanca["matcher"] = suzgec;
            liste.Add((JsonNode)kanca);
        }
        Dosya.AtomikYaz(ayarDosyasi, ayar.ToJsonString(Bicim));
        return true;
    }

    public void HaberKaldir()
    {
        if (HaberVar() is null) return;
        var ayar = Oku();
        if (ayar["hooks"] is not JsonObject kancalar) return;
        foreach (var (olay, _) in Haberler)
        {
            if (kancalar[olay] is not JsonArray liste) continue;
            foreach (var k in liste.Where(BizimHaber).ToList()) liste.Remove(k);
            if (liste.Count == 0) kancalar.Remove(olay);
        }
        if (kancalar.Count == 0) ayar.Remove("hooks");
        Dosya.AtomikYaz(ayarDosyasi, ayar.ToJsonString(Bicim));
    }

    /// <summary>Kancanın gönderdiği JSON'dan adada gösterilecek yazı. Konuşmanın içeriği alınmaz.</summary>
    public static string? HaberMetni(string json)
    {
        try
        {
            var n = JsonNode.Parse(json.TrimStart('\uFEFF')); // PowerShell başa bayt sırası işareti koyabilir.
            var klasor = Path.GetFileName(((string?)n?["cwd"] ?? "").TrimEnd('/', '\\'));
            var ek = klasor.Length == 0 ? "" : $" ({klasor})";
            return ((string?)n?["hook_event_name"], (string?)n?["notification_type"]) switch
            {
                ("Stop", _) => Dil.C("Claude Code bitirdi") + ek,
                ("Notification", "permission_prompt") => Dil.C("Claude Code onay bekliyor") + ek,
                _ => null,
            };
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException) { return null; }
    }

    // Claude Code komutu Git Bash veya PowerShell'de çalıştırır; düz eğik çizgi ikisinde de geçer.
    private string KomutSatiri(string komut) => $"{(aracYolu.Contains(' ') ? $"\"{aracYolu.Replace('\\', '/')}\"" : aracYolu.Replace('\\', '/'))} {komut}";

    private static bool BizimHaber(JsonNode? kanca) => kanca is JsonObject o && o["hooks"] is JsonArray a
        && a.Any(k => k is JsonObject ko && (string?)ko["command"] is { } c && c.Contains("tidebar", StringComparison.OrdinalIgnoreCase) && c.EndsWith(" " + HaberKomutu, StringComparison.Ordinal));

    private JsonObject Oku() => File.Exists(ayarDosyasi) ? JsonNode.Parse(File.ReadAllText(ayarDosyasi))!.AsObject() : [];

    private static bool Bizim(JsonNode satir) =>
        satir is JsonObject o && o["command"]?.GetValue<string>() is { } k && k.Contains("tidebar", StringComparison.OrdinalIgnoreCase) && k.EndsWith(" " + Komut, StringComparison.Ordinal);
}
