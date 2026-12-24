using System.Text.Json;
using Tidebar.Core.YapayZeka;

namespace Tidebar.Core.Tests;

public sealed class YapayZekaTestleri : IDisposable
{
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-yz").FullName;
    private static readonly DateTime Simdi = new(2026, 12, 22, 15, 0, 0, DateTimeKind.Local);

    public void Dispose() => Directory.Delete(_kok, recursive: true);

    private string Yol(string ad) => Path.Combine(_kok, ad);

    [Fact]
    public void Gemini_istegi_saklamayi_kapatir_ve_yonergeyi_ayri_gonderir()
    {
        using var b = JsonDocument.Parse(GeminiProtokolu.Istek(GeminiProtokolu.Isler[1], "uzun \"metin\""));
        Assert.False(b.RootElement.GetProperty("store").GetBoolean());
        Assert.Equal("uzun \"metin\"", b.RootElement.GetProperty("input").GetString());
        Assert.True(b.RootElement.TryGetProperty("system_instruction", out _));
        Assert.DoesNotContain("system_instruction", GeminiProtokolu.Istek(GeminiProtokolu.Sor, "x"));
    }

    [Fact]
    public void Gemini_yaniti_metin_ve_token_verir()
    {
        const string yanit = """
            {"status":"completed","steps":[{"type":"thought","content":[{"type":"text","text":"gizli"}]},
             {"type":"model_output","content":[{"type":"text","text":"Mer"},{"type":"text","text":"haba"}]}],
             "usage":{"total_input_tokens":7,"total_output_tokens":23,"total_thought_tokens":49}}
            """;
        Assert.Equal(new GeminiSonucu("Merhaba", 7, 72), GeminiProtokolu.Oku(yanit));
        Assert.Null(GeminiProtokolu.Oku("{\"steps\":[]}"));
        Assert.Null(GeminiProtokolu.Oku("<html>"));
    }

    [Fact]
    public void Is_gunlugu_saklanir_ve_gunu_toplar()
    {
        var g = new IsGunlugu(Yol("g.json"));
        g.Ekle(new(Simdi.AddDays(-1), "Sor", "panel", 5, 5));
        g.Ekle(new(Simdi, "Özetle", "komut", 10, 20));
        g.Ekle(new(Simdi, "Özetle", "panel", 0, 0, "Kota doldu"));
        Assert.Equal((2, 30L), new IsGunlugu(Yol("g.json")).Gun(Simdi));
    }

    private static string Yanit(string kimlik, DateTime zaman, int girdi, int cikti, int onbellek = 0) =>
        $$$"""{"type":"assistant","timestamp":"{{{zaman.ToUniversalTime():O}}}","message":{"id":"{{{kimlik}}}","usage":{"input_tokens":{{{girdi}}},"cache_creation_input_tokens":100,"cache_read_input_tokens":{{{onbellek}}},"output_tokens":{{{cikti}}} } } }""" + "\n";

    [Fact]
    public void Claude_ayni_yaniti_bir_kez_sayar_ve_kaldigi_yerden_okur()
    {
        Directory.CreateDirectory(Yol("p/alt"));
        var dosya = Yol("p/alt/o.jsonl");
        File.WriteAllText(dosya, Yanit("dun", Simdi.AddDays(-1), 999, 999) + "{bozuk \"usage\"\n"
            + "{\"type\":\"ai-title\",\"aiTitle\":\"Başlık\"}\n" + Yanit("a", Simdi, 1, 10) + Yanit("a", Simdi, 1, 50, 7));
        File.SetLastWriteTime(dosya, Simdi);
        var k = new ClaudeKullanimi(_kok);
        Assert.Equal(new AracOturumu("Başlık", Simdi, 151, 7), Assert.Single(k.Bugun(Simdi)));

        var yeni = Yanit("b", Simdi.AddMinutes(1), 2, 8);
        File.AppendAllText(dosya, yeni[..40]);
        File.SetLastWriteTime(dosya, Simdi);
        Assert.Equal(151, k.Bugun(Simdi)[0].Token);
        File.AppendAllText(dosya, yeni[40..]);
        File.SetLastWriteTime(dosya, Simdi);
        Assert.Equal(261, k.Bugun(Simdi)[0].Token);
    }

    [Fact]
    public void Claude_gun_donunce_sifirdan_sayar()
    {
        var dosya = Yol("o.jsonl");
        File.WriteAllText(dosya, Yanit("a", Simdi, 1, 10));
        File.SetLastWriteTime(dosya, Simdi);
        var k = new ClaudeKullanimi(_kok);
        Assert.Equal(111, k.Bugun(Simdi)[0].Token);
        var yarin = Simdi.AddDays(1);
        File.AppendAllText(dosya, Yanit("b", yarin, 1, 1));
        File.SetLastWriteTime(dosya, yarin);
        Assert.Equal(102, k.Bugun(yarin)[0].Token);
    }

    [Fact]
    public void Son_gunler_gun_gun_toplanir_bos_gun_sifirdir()
    {
        var dosya = Yol("g.jsonl");
        File.WriteAllText(dosya, Yanit("a", Simdi.AddDays(-2), 1, 10) + Yanit("b", Simdi, 1, 20) + Yanit("b", Simdi, 1, 30, 4));
        File.SetLastWriteTime(dosya, Simdi);
        var k = new ClaudeKullanimi(_kok);
        var g = k.Gunler(Simdi, 7);
        Assert.Equal(1, k.OturumSayisi(Simdi, 7));
        Assert.Equal(7, g.Count);
        Assert.Equal(new GunKullanimi(DateOnly.FromDateTime(Simdi), 131, 4, 1), g[6]);
        Assert.Equal(0, g[5].Token);
        Assert.Equal(111, g[4].Token);
    }

    [Fact]
    public void Codex_artan_token_ve_genel_limit_okunur()
    {
        static string Say(DateTime z, int girdi, int onbellek, int cikti, string limit) =>
            $$$"""{"timestamp":"{{{z.ToUniversalTime():yyyy-MM-ddTHH:mm:ss.fffZ}}}","type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":{{{girdi}}},"cached_input_tokens":{{{onbellek}}},"output_tokens":{{{cikti}}} } },"rate_limits":{{{limit}}} } }""" + "\n";
        static string Limit(string kimlik, int bes, int hafta, DateTime z)
        {
            var s = new DateTimeOffset(z).ToUnixTimeSeconds();
            return $$$"""{"limit_id":"{{{kimlik}}}","primary":{"used_percent":{{{bes}}}.0,"window_minutes":300,"resets_at":{{{s}}}},"secondary":{"used_percent":{{{hafta}}}.0,"window_minutes":10080,"resets_at":{{{s}}}} }""";
        }
        Directory.CreateDirectory(Yol("2026"));
        var dosya = Yol("2026/rollout.jsonl");
        File.WriteAllText(dosya, """{"timestamp":"2026-01-01T00:00:00Z","type":"session_meta","payload":{"cwd":"C:\\Is\\Proje"}}""" + "\n"
            + Say(Simdi, 100, 60, 10, Limit("codex", 15, 50, Simdi.AddHours(2))) + Say(Simdi, 100, 60, 10, "null")
            + Say(Simdi.AddMinutes(1), 300, 200, 30, Limit("baska-model", 99, 99, Simdi.AddHours(2))) + "bozuk token_count\n");
        File.SetLastWriteTime(dosya, Simdi);
        var k = new CodexKullanimi(_kok);
        // İlk yanıt 40 yeni girdi + 10 çıktı, ikincisi 60 + 20; yinelenen satır sayılmaz.
        Assert.Equal(new AracOturumu("Proje", Simdi.AddMinutes(1), 130, 200), Assert.Single(k.Bugun(Simdi)));
        Assert.Equal((85d, 50d), (k.Limitler!.BesSaat!.Kalan, k.Limitler.Hafta!.Kalan));
        Assert.Equal("2 sa 0 dk", k.Limitler.BesSaat.KalanSure(Simdi));
    }

    [Theory]
    [InlineData(0.2, "1 dk")]
    [InlineData(15, "15 dk")]
    [InlineData(204, "3 sa 24 dk")]
    [InlineData(3780, "2 gün 15 sa")]
    public void Kalan_sure_kisa_yazilir(double dakika, string beklenen) => Assert.Equal(beklenen, new LimitPenceresi(0, Simdi.AddMinutes(dakika)).KalanSure(Simdi));

    [Fact]
    public void Claude_limitleri_okunur_suresi_gecen_gosterilmez()
    {
        var sonra = new DateTimeOffset(Simdi.AddHours(1)).ToUnixTimeSeconds();
        var once = new DateTimeOffset(Simdi.AddHours(-1)).ToUnixTimeSeconds();
        var l = ClaudeLimitleri.DurumSatirindan($$$"""{"model":{},"rate_limits":{"five_hour":{"used_percentage":23.5,"resets_at":{{{once}}}},"seven_day":{"used_percentage":41,"resets_at":{{{sonra}}} } } }""", Simdi)!;
        l.Yaz(Yol("l.json"));
        var g = ClaudeLimitleri.Oku(Yol("l.json"))!.Guncel(Simdi);
        Assert.Null(g.BesSaat);
        Assert.Equal("hafta %41", g.Ozet());
        Assert.Null(ClaudeLimitleri.DurumSatirindan("{}", Simdi));
        Assert.Null(ClaudeLimitleri.DurumSatirindan("bozuk", Simdi));
    }

    [Fact]
    public void Antigravity_ciktisindan_yalnizca_Gemini_limitleri_okunur()
    {
        const string Kova = """{"command":{"data":{"groups":[{"buckets":[{"id":"claude-weekly","window":"weekly","remaining_fraction":0.1,"reset_time":"2026-12-31T22:00:00Z"}]},{"buckets":[{"id":"gemini-weekly","window":"weekly","remaining_fraction":0.75,"reset_time":"2026-12-31T22:15:36Z"}EK]}]}}}""";
        var l = ClaudeLimitleri.AntigravitydenOku(Kova.Replace("EK", ""), Simdi)!;
        Assert.Null(l.BesSaat);
        Assert.Equal(75, l.Hafta!.Kalan);
        Assert.Equal(new DateTime(2026, 12, 31, 22, 15, 36, DateTimeKind.Utc).ToLocalTime(), l.Hafta.Sifirlanma);
        l = ClaudeLimitleri.AntigravitydenOku(Kova.Replace("EK", """,{"id":"gemini-5h","window":"5h","remaining_fraction":0.4,"reset_time":"2026-12-25T03:00:00Z"}"""), Simdi)!;
        Assert.Equal(40, l.BesSaat!.Kalan, 6);
        Assert.Null(ClaudeLimitleri.AntigravitydenOku("""{"status":"ERROR"}""", Simdi));
        Assert.Null(ClaudeLimitleri.AntigravitydenOku("bozuk", Simdi));
    }

    [Fact]
    public void Kullanim_komutunun_ciktisi_okunur_modele_giden_yanit_ayirt_edilir()
    {
        var simdi = new DateTime(2026, 12, 31, 12, 0, 0);
        var dilim = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        var (yerel, l) = ClaudeLimitleri.KullanimdanOku("""{"num_turns":0,"local_command":"usage","result":"x\n\nCurrent session: 90% used · 4h 9m of 5h · resets Dec 31, 11:10pm (Europe/Istanbul)\nCurrent week (all models): 55.5% used · day 5 of 7 · resets Jan 2, 8pm (Europe/Istanbul)\n"}""", simdi);
        Assert.True(yerel);
        Assert.Equal(90, l!.BesSaat!.Yuzde);
        Assert.Equal(TimeZoneInfo.ConvertTime(new DateTime(2026, 12, 31, 23, 10, 0), dilim, TimeZoneInfo.Local), l.BesSaat.Sifirlanma);
        Assert.Equal(55.5, l.Hafta!.Yuzde);
        Assert.Equal(TimeZoneInfo.ConvertTime(new DateTime(2027, 1, 2, 20, 0, 0), dilim, TimeZoneInfo.Local), l.Hafta.Sifirlanma);
        Assert.Equal((false, null), ClaudeLimitleri.KullanimdanOku("""{"num_turns":1,"result":"merhaba"}""", simdi));
        Assert.Equal((null, null), ClaudeLimitleri.KullanimdanOku("bozuk", simdi));
    }

    [Fact]
    public void Claude_bagi_diger_ayarlari_korur_baska_satiri_ezmez()
    {
        var ayar = Yol("settings.json");
        File.WriteAllText(ayar, "{\"theme\":\"koyu\",\"hooks\":{\"a\":[1]}}");
        var bag = new ClaudeBagi(ayar, @"C:\Uygulama\tidebar.exe");
        Assert.Equal(ClaudeBagDurumu.Yok, bag.Durum());
        Assert.True(bag.Bagla());
        Assert.Equal(ClaudeBagDurumu.Bagli, bag.Durum());
        Assert.Contains("C:/Uygulama/tidebar.exe claude-durum", File.ReadAllText(ayar));
        bag.Kaldir();
        using (var b = JsonDocument.Parse(File.ReadAllText(ayar)))
        {
            Assert.Equal("koyu", b.RootElement.GetProperty("theme").GetString());
            Assert.Equal(1, b.RootElement.GetProperty("hooks").GetProperty("a")[0].GetInt32());
            Assert.False(b.RootElement.TryGetProperty("statusLine", out _));
        }

        const string onceki = "{\"hooks\":{\"Stop\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"benim.sh\"}]}]}}";
        File.WriteAllText(ayar, onceki);
        Assert.False(bag.HaberVar());
        Assert.True(bag.HaberKur());
        Assert.False(bag.HaberKur());
        Assert.True(bag.HaberVar());
        using (var b = JsonDocument.Parse(File.ReadAllText(ayar)))
        {
            var k = b.RootElement.GetProperty("hooks");
            Assert.Equal(2, k.GetProperty("Stop").GetArrayLength());
            Assert.Equal("permission_prompt", k.GetProperty("Notification")[0].GetProperty("matcher").GetString());
            Assert.Equal("C:/Uygulama/tidebar.exe claude-haber", k.GetProperty("Stop")[1].GetProperty("hooks")[0].GetProperty("command").GetString());
        }
        bag.HaberKaldir();
        using (var b = JsonDocument.Parse(File.ReadAllText(ayar))) Assert.Equal(onceki, JsonSerializer.Serialize(b.RootElement));
        Assert.Equal("Claude Code bitirdi (x)", ClaudeBagi.HaberMetni("""{"hook_event_name":"Stop","cwd":"C:\\a\\x","last_assistant_message":"gizli"}"""));
        Assert.Equal("Claude Code onay bekliyor", ClaudeBagi.HaberMetni("""{"hook_event_name":"Notification","notification_type":"permission_prompt"}"""));
        Assert.Equal("Claude Code bitirdi", ClaudeBagi.HaberMetni("\uFEFF{\"hook_event_name\":\"Stop\"}"));
        Assert.Null(ClaudeBagi.HaberMetni("[]"));

        File.WriteAllText(ayar, "{\"statusLine\":{\"type\":\"command\",\"command\":\"benim.sh\"}}");
        Assert.False(bag.Bagla());
        bag.Kaldir();
        Assert.Contains("benim.sh", File.ReadAllText(ayar));
        File.WriteAllText(ayar, "bozuk");
        Assert.False(bag.Bagla());
        Assert.Equal("bozuk", File.ReadAllText(ayar));
    }
}
