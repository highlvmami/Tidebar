using System.Collections;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Tidebar.Core.Ayar;

namespace Tidebar.Core;

/// <summary>Eşitlenen tek değer. Değer null ise öğe silinmiştir.</summary>
/// <param name="V">JSON metni.</param>
/// <param name="T">Değiştiği an, Unix milisaniye.</param>
/// <param name="M">Değiştiren bilgisayar.</param>
/// <param name="P">Bu değişiklik yapılırken görülmüş olan, başka bilgisayardan gelen son hâlin anı. Çakışmayı sıradan güncellemeden ayırır.</param>
public sealed record EsitKaydi(string? V, long T, string M, long P = 0);

/// <summary>Bir bilgisayarın eşitleme dosyası. Her bilgisayar yalnızca kendi dosyasını yazar; bulut klasöründe dosya çakışması olmaz.</summary>
public sealed class EsitDurumu
{
    public int Surum { get; set; } = 1;
    public string Makine { get; set; } = "";
    public string Ad { get; set; } = "";
    public long Zaman { get; set; }
    public Dictionary<string, EsitKaydi> Kayitlar { get; set; } = [];
}

/// <summary>Eşitlenen verilerin tamamı.</summary>
public sealed record EsitVerisi(Ayarlar Ayarlar, Notlar Notlar, YanVeri Yan, DefterVerisi Defter);

/// <summary>Ayar, not ve görevleri öğe öğe birleştirir: her öğede son değişen kazanır, silinen silinir. İki tarafta birden değişen metnin eskisi kopya not olur.</summary>
public static class Esitleme
{
    public const string Onek = "tidebar-esitleme-", Uzanti = ".json";
    public const int EnBuyuk = 20_000_000;
    private const long SilinenOmru = 180L * 24 * 3600 * 1000;
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, Converters = { new JsonStringEnumConverter(allowIntegerValues: false) } };

    /// <summary>Bilgisayara bağlı olmayan ayarlar. Yollar, izinler, kısayollar ve sabit uygulamalar burada olmaz.</summary>
    private static readonly PropertyInfo[] AyarAlanlari = [.. ((string[])[
        nameof(Ayarlar.OzelTemalar), nameof(Ayarlar.Tema), nameof(Ayarlar.YaziTipi), nameof(Ayarlar.YaziBoyu), nameof(Ayarlar.Yogunluk), nameof(Ayarlar.HareketHizi), nameof(Ayarlar.HareketAzalt),
        nameof(Ayarlar.PanelEni), nameof(Ayarlar.PanelBoyu), nameof(Ayarlar.GeceBas), nameof(Ayarlar.GeceBit), nameof(Ayarlar.Koseler), nameof(Ayarlar.ImlecPaketi), nameof(Ayarlar.SesPaketi),
        nameof(Ayarlar.DockGizlenme), nameof(Ayarlar.DockZemini), nameof(Ayarlar.DockGosterge), nameof(Ayarlar.DockAcilim), nameof(Ayarlar.DockBoyu), nameof(Ayarlar.DockEnBuyuk),
        nameof(Ayarlar.BaslatGorunumu), nameof(Ayarlar.BaslatSirasi), nameof(Ayarlar.BaslatGizli), nameof(Ayarlar.HapEki), nameof(Ayarlar.SaatYuzu), nameof(Ayarlar.DunyaSehirleri),
        nameof(Ayarlar.AdaSekmeSirasi), nameof(Ayarlar.AdaGizli), nameof(Ayarlar.PanelSol), nameof(Ayarlar.PanelSag), nameof(Ayarlar.HizliSirasi), nameof(Ayarlar.HizliGizli), nameof(Ayarlar.EskiGorunum), nameof(Ayarlar.PanelYaklasinca),
        nameof(Ayarlar.AdaHapEni), nameof(Ayarlar.AdaHapBoyu), nameof(Ayarlar.AdaKartEni), nameof(Ayarlar.AdaKose), nameof(Ayarlar.ParcaBicimleri)]).Select(a => typeof(Ayarlar).GetProperty(a)!)];

    private static readonly PropertyInfo[] YanAlanlari = [.. ((string[])[nameof(YanVeri.Dersler), nameof(YanVeri.Parcaciklar), nameof(YanVeri.Karisimlar)]).Select(a => typeof(YanVeri).GetProperty(a)!)];

    /// <param name="Yerel">Bilgisayara özel, dosyaya girmeyen alanlar.</param>
    private sealed record Grup(string Onek, Type Tur, Func<EsitVerisi, IList> Liste, Func<object, string> Anahtar, string[] Yerel);

    private static readonly Grup[] Gruplar =
    [
        new("defter/", typeof(DefterNotu), v => v.Defter.Notlar, o => ((DefterNotu)o).Kimlik.ToString("N"), []),
        new("kanban/", typeof(KanbanKarti), v => v.Yan.Kanban, o => ((KanbanKarti)o).Kimlik.ToString("N"), []),
        new("yapiskan/", typeof(YapiskanNot), v => v.Yan.YapiskanNotlar, o => ((YapiskanNot)o).Kimlik.ToString("N"), ["X", "Y", "En", "Boy"]),
        new("plan/", typeof(PlanBlogu), v => v.Yan.Planlar, o => ((PlanBlogu)o).Kimlik.ToString("N"), []),
        new("aliskanlik/", typeof(Aliskanlik), v => v.Yan.Aliskanliklar, o => ((Aliskanlik)o).Ad, []),
        new("liste/", typeof(ListeOgesi), v => v.Yan.Listem, o => ((ListeOgesi)o).Ad + "|" + ((ListeOgesi)o).Adres, []),
        new("is/", typeof(YapilacakIs), v => (IList)v.Notlar.Isler, o => ((YapilacakIs)o).Metin, []),
        new("gun/", typeof(OnemliGun), v => (IList)v.Notlar.Gunler, o => $"{((OnemliGun)o).Tarih:yyyyMMdd}|{((OnemliGun)o).Ad}", []),
    ];

    private static bool OgeMi(string k) => Gruplar.Any(g => k.StartsWith(g.Onek, StringComparison.Ordinal));

    /// <param name="moduller">Açık veya kapalı olduğu eşitlenecek modüller.</param>
    public static Dictionary<string, string> Topla(EsitVerisi v, IReadOnlySet<string> moduller)
    {
        var l = new Dictionary<string, string>();
        foreach (var a in AyarAlanlari) if (a.GetValue(v.Ayarlar) is { } d) l["ayar/" + a.Name] = JsonSerializer.Serialize(d, a.PropertyType, Json);
        foreach (var a in YanAlanlari) if (a.GetValue(v.Yan) is { } d) l["yan/" + a.Name] = JsonSerializer.Serialize(d, a.PropertyType, Json);
        foreach (var (k, acik) in v.Ayarlar.Moduller) if (moduller.Contains(k)) l["modul/" + k] = acik ? "true" : "false";
        l["not"] = JsonSerializer.Serialize(v.Notlar.Not, Json);
        foreach (var g in Gruplar)
        {
            var sira = new List<string>();
            foreach (var o in g.Liste(v))
            {
                var k = g.Anahtar(o);
                // Boş defter notu yazılmaya yeni başlanmıştır.
                if (o is DefterNotu d && d.Metin.Trim().Length == 0 || !l.TryAdd(g.Onek + k, OgeYaz(g, o))) continue;
                sira.Add(k);
            }
            l["sira/" + g.Onek] = JsonSerializer.Serialize(sira, Json);
        }
        return l;
    }

    private static string OgeYaz(Grup g, object o)
    {
        var n = JsonSerializer.SerializeToNode(o, g.Tur, Json)!.AsObject();
        foreach (var y in g.Yerel) n.Remove(y);
        return n.ToJsonString(Json);
    }

    /// <summary>Bu bilgisayarda değişenleri işaretler.</summary>
    /// <param name="katil">Başka bilgisayarı olan bir klasöre ilk katılış: buradaki değerler eski sayılır, klasördekiler kazanır.</param>
    /// <returns>Veriler topluca kaybolmuşsa geri konması gereken kayıtlar; silme sayılmazlar.</returns>
    public static IReadOnlyList<string> Isaretle(EsitDurumu d, IReadOnlyDictionary<string, string> simdiki, long an, bool katil = false)
    {
        foreach (var (k, v) in simdiki)
        {
            var eski = d.Kayitlar.GetValueOrDefault(k);
            if (eski?.V == v) continue;
            d.Kayitlar[k] = katil ? new(v, 1, d.Makine) : new(v, Math.Max(an, (eski?.T ?? 0) + 1), d.Makine, eski is null ? 0 : eski.M == d.Makine ? eski.P : eski.T);
        }
        var yok = d.Kayitlar.Where(k => k.Value.V is not null && OgeMi(k.Key) && !simdiki.ContainsKey(k.Key)).Select(k => k.Key).ToList();
        // Bozulan veri dosyası boş açılır; bu, bütün notların her yerde silinmesi demek değildir.
        if (yok.Count >= 3 && !simdiki.Keys.Any(OgeMi)) return yok;
        foreach (var k in yok) { var e = d.Kayitlar[k]; d.Kayitlar[k] = new(null, Math.Max(an, e.T + 1), d.Makine, e.M == d.Makine ? e.P : e.T); }
        foreach (var k in d.Kayitlar.Where(k => k.Value.V is null && k.Value.T < an - SilinenOmru).Select(k => k.Key).ToList()) d.Kayitlar.Remove(k);
        return [];
    }

    /// <summary>Başka bilgisayarın daha yeni kayıtlarını alır.</summary>
    /// <param name="kopyalar">İki tarafta birden değişmiş metinlerin burada kaybeden hâlleri.</param>
    /// <returns>Değişen kayıtların adları.</returns>
    public static IReadOnlyList<string> Birlestir(EsitDurumu d, EsitDurumu oteki, List<string> kopyalar)
    {
        var l = new List<string>();
        foreach (var (k, o) in oteki.Kayitlar)
        {
            var b = d.Kayitlar.GetValueOrDefault(k);
            if (b is not null && (o.T < b.T || o.T == b.T && string.CompareOrdinal(o.V, b.V) <= 0)) continue;
            d.Kayitlar[k] = o;
            if (b?.V == o.V) continue;
            l.Add(k);
            if (b?.V is { } benim && b.M == d.Makine && o.P < b.T && Metin(k, benim) is { } m && m.Trim().Length > 0 && m != (o.V is null ? null : Metin(k, o.V))) kopyalar.Add(m);
        }
        return l;
    }

    private static string? Metin(string k, string v)
    {
        try
        {
            if (k == "not") return JsonSerializer.Deserialize<string>(v);
            return k.StartsWith("defter/", StringComparison.Ordinal) || k.StartsWith("yapiskan/", StringComparison.Ordinal) ? (string?)JsonNode.Parse(v)?["Metin"] : null;
        }
        catch (Exception h) when (h is JsonException or InvalidOperationException) { return null; }
    }

    /// <summary>Verilen kayıtları verilere işler. Okunamayan kayıt atlanır, diğerleri işlenir.</summary>
    public static void Uygula(EsitVerisi v, EsitDurumu d, IEnumerable<string> degisen, IReadOnlySet<string> moduller)
    {
        var liste = degisen.ToList();
        foreach (var k in liste)
        {
            if (d.Kayitlar.GetValueOrDefault(k) is not { } e) continue;
            try
            {
                if (Gruplar.FirstOrDefault(g => k.StartsWith(g.Onek, StringComparison.Ordinal)) is { } g) OgeIsle(g, g.Liste(v), k[g.Onek.Length..], e.V);
                else if (e.V is null) continue;
                else if (k == "not") { if (JsonSerializer.Deserialize<string>(e.V) is { } m) v.Notlar.NotYaz(m); }
                else if (k.StartsWith("modul/", StringComparison.Ordinal)) { if (moduller.Contains(k[6..])) v.Ayarlar.Moduller[k[6..]] = e.V == "true"; }
                else if (k.StartsWith("ayar/", StringComparison.Ordinal)) AlanIsle(AyarAlanlari, v.Ayarlar, k[5..], e.V);
                else if (k.StartsWith("yan/", StringComparison.Ordinal)) AlanIsle(YanAlanlari, v.Yan, k[4..], e.V);
            }
            catch (Exception h) when (h is JsonException or InvalidOperationException or NotSupportedException or FormatException) { }
        }
        foreach (var g in Gruplar)
            if (d.Kayitlar.GetValueOrDefault("sira/" + g.Onek)?.V is { } s && liste.Exists(k => k == "sira/" + g.Onek || k.StartsWith(g.Onek, StringComparison.Ordinal))) Sirala(g, g.Liste(v), s);
    }

    private static void AlanIsle(PropertyInfo[] alanlar, object hedef, string ad, string v)
    {
        if (alanlar.FirstOrDefault(a => a.Name == ad) is { } a && JsonSerializer.Deserialize(v, a.PropertyType, Json) is { } d && !(d is IList l && l.Contains(null))) a.SetValue(hedef, d);
    }

    private static void OgeIsle(Grup g, IList l, string anahtar, string? v)
    {
        var var_ = l.Cast<object>().FirstOrDefault(o => g.Anahtar(o) == anahtar);
        if (v is null) { if (var_ is not null) l.Remove(var_); return; }
        if (JsonNode.Parse(v) is not JsonObject n || JsonSerializer.Deserialize(v, g.Tur, Json) is not { } yeni || g.Anahtar(yeni) != anahtar) return;
        // Açık pencereler aynı nesneyi tutar; nesne değişmez, alanları değişir.
        if (var_ is null) l.Add(yeni);
        else foreach (var a in g.Tur.GetProperties()) if (a.CanWrite && n.ContainsKey(a.Name)) a.SetValue(var_, a.GetValue(yeni));
    }

    private static void Sirala(Grup g, IList l, string sira)
    {
        List<string>? s;
        try { s = JsonSerializer.Deserialize<List<string>>(sira); } catch (JsonException) { return; }
        if (s is null) return;
        var yer = new Dictionary<string, int>();
        foreach (var k in s) if (k is not null) yer.TryAdd(k, yer.Count);
        var yeni = l.Cast<object>().OrderBy(o => yer.GetValueOrDefault(g.Anahtar(o), int.MaxValue)).ToList();
        for (var i = 0; i < yeni.Count; i++) l[i] = yeni[i];
    }

    public static string Yaz(EsitDurumu d) => JsonSerializer.Serialize(d, Json);

    public static EsitDurumu? Oku(string json)
    {
        try { return json.Length <= EnBuyuk && JsonSerializer.Deserialize<EsitDurumu>(json, Json) is { Surum: 1, Makine.Length: > 0, Ad: not null, Kayitlar: not null } d && d.Kayitlar.Values.All(k => k is { M: not null }) ? d : null; }
        catch (JsonException) { return null; }
    }
}
