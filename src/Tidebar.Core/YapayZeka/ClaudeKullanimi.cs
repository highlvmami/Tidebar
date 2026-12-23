using System.Text;
using System.Text.Json;

namespace Tidebar.Core.YapayZeka;

/// <param name="Token">Yeni işlenen girdi ve yazılan çıktı. Önbellekten okunan ayrı tutulur, çünkü çok büyük ve ucuzdur.</param>
public sealed record ClaudeOturumu(string Ad, DateTime Son, long Token, long Onbellek);

/// <summary>
/// Claude Code'un bu bilgisayardaki oturum kayıtlarından bugünkü token sayısını okur. Yalnızca sayıları, zamanı ve
/// oturum başlığını alır; konuşma metnine bakmaz. Kayıt biçimi belgeli değildir, tanınmayan satır atlanır.
/// </summary>
public sealed class ClaudeKullanimi(string projeler)
{
    private sealed class Durum
    {
        public long Konum;
        public string Ad = "";
        /// <summary>Aynı yanıt birden çok satıra bölünür; sayılar tekrar toplanmasın diye ileti kimliğiyle tutulur.</summary>
        public readonly Dictionary<string, (DateTime Zaman, long Token, long Onbellek)> Yanitlar = [];
    }

    private DateTime _gun;
    private readonly Dictionary<string, Durum> _dosyalar = new(StringComparer.OrdinalIgnoreCase);

    public bool Var => Directory.Exists(projeler);

    /// <summary>Bugün çalışan oturumlar, yeniden eskiye. Dosyaların yalnızca yeni eklenen kısmı okunur.</summary>
    public IReadOnlyList<ClaudeOturumu> Bugun(DateTime simdi)
    {
        if (!Var) return [];
        // Tidebar günlerce açık kalabilir; dünün yanıtları bellekte birikmesin.
        if (_gun != simdi.Date)
        {
            _gun = simdi.Date;
            foreach (var d in _dosyalar.Values) d.Yanitlar.Clear();
        }
        var sonuc = new List<ClaudeOturumu>();
        foreach (var yol in Directory.EnumerateFiles(projeler, "*.jsonl", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
        {
            if (File.GetLastWriteTime(yol) < simdi.Date) continue;
            if (!_dosyalar.TryGetValue(yol, out var d)) _dosyalar[yol] = d = new Durum();
            try { Ilerle(yol, d, simdi.Date); }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { continue; }
            var gun = d.Yanitlar.Values.Where(y => y.Zaman.Date == simdi.Date).ToList();
            if (gun.Count > 0)
                sonuc.Add(new ClaudeOturumu(d.Ad.Length > 0 ? d.Ad : Dil.C("Adsız oturum"), gun.Max(y => y.Zaman), gun.Sum(y => y.Token), gun.Sum(y => y.Onbellek)));
        }
        return [.. sonuc.OrderByDescending(o => o.Son)];
    }

    private static void Ilerle(string yol, Durum d, DateTime gun)
    {
        using var akis = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (akis.Length < d.Konum) { d.Konum = 0; d.Yanitlar.Clear(); }
        akis.Position = d.Konum;
        var satir = new MemoryStream();
        var tampon = new byte[1 << 16];
        int okunan;
        while ((okunan = akis.Read(tampon)) > 0)
        {
            var bas = 0;
            for (var son = Array.IndexOf(tampon, (byte)'\n', 0, okunan); son >= 0; son = Array.IndexOf(tampon, (byte)'\n', bas, okunan - bas))
            {
                satir.Write(tampon, bas, son - bas);
                // Yarım kalan son satır sonraki okumada baştan alınır.
                d.Konum += satir.Length + 1;
                Satir(satir.GetBuffer().AsMemory(0, (int)satir.Length), d, gun);
                satir.SetLength(0);
                bas = son + 1;
            }
            satir.Write(tampon, bas, okunan - bas);
        }
    }

    private static void Satir(ReadOnlyMemory<byte> satir, Durum d, DateTime gun)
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
            if (!k.TryGetProperty("timestamp", out var z) || !z.TryGetDateTime(out var zaman) || (zaman = zaman.ToLocalTime()) < gun) return;
            d.Yanitlar[kimlik.GetString() ?? ""] = (zaman,
                GeminiProtokolu.Sayi(u, "input_tokens") + GeminiProtokolu.Sayi(u, "cache_creation_input_tokens") + GeminiProtokolu.Sayi(u, "output_tokens"),
                GeminiProtokolu.Sayi(u, "cache_read_input_tokens"));
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException or KeyNotFoundException) { }
    }
}
