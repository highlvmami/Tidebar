using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Tidebar.Core.Ayar;

/// <summary>Ayarları okur, eski şemaları taşır ve güvenli biçimde yazar.</summary>
public sealed class AyarDeposu
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>n. öğe, n+1 numaralı şemayı n+2'ye taşır.</summary>
    private static readonly Action<JsonObject>[] Tasimalar =
    [
        // 1: bir deneme sürümü dock'un gizlenmesini değiştirmişti. Geri alındı, seçilen davranış olduğu gibi kalır.
        _ => { },
        // 2: dock'un yeni görünümü ayrı kapsüller. Eskisinden kalan "Cam" yalnızca bir kez buna döner, sonra yine seçilebilir.
        k => { if (k[nameof(Ayarlar.DockZemini)]?.ToString() == nameof(DockZemini.Cam)) k[nameof(Ayarlar.DockZemini)] = nameof(DockZemini.Adacik); },
        // 3: sabitlenen müziğin yeri ve boyu bütün yüzen kutuların ortak listesine geçti.
        k =>
        {
            var (bicim, boy) = (k["MuzikBicimi"]?.DeepClone(), k["MuzikBoyu"]?.DeepClone());
            if (bicim is null && boy is null) return;
            var yer = new JsonObject { ["Yatay"] = k["MuzikYatay"]?.DeepClone(), ["Dikey"] = k["MuzikDikey"]?.DeepClone() ?? 0, ["Bicim"] = bicim ?? nameof(KutuBicimi.Serbest) };
            k[nameof(Ayarlar.Kutular)] = new JsonObject { ["muzik"] = new JsonObject { ["Yer"] = yer, ["Boy"] = boy ?? 1 } };
        },
    ];

    private const int EnFazlaGecmis = 20;
    private const string GecmisBicimi = "yyyyMMdd-HHmmss-fff";

    private readonly string _yol;
    private readonly string _gecmis;

    public AyarDeposu(string yol, string? gecmis = null)
    {
        _yol = yol;
        _gecmis = gecmis ?? Path.Combine(Path.GetDirectoryName(yol)!, "gecmis");
        Simdiki = Yukle();
    }

    public Ayarlar Simdiki { get; private set; }

    /// <summary>Okunamayan bir ayar dosyası bulunduysa yedeğinin yolu.</summary>
    public string? BozukYedek { get; private set; }

    public event Action? Degisti;

    public void Degistir(Action<Ayarlar> degisiklik)
    {
        var eski = Metin();
        degisiklik(Simdiki);
        var yeni = Metin();
        if (yeni != eski && File.Exists(_yol)) GecmiseEkle(eski);
        Dosya.AtomikYaz(_yol, yeni);
        Degisti?.Invoke();
    }

    /// <summary>Eski ayar hâlleri, yeniden eskiye.</summary>
    public IReadOnlyList<DateTime> Gecmis() =>
        !Directory.Exists(_gecmis) ? [] :
        [.. Directory.EnumerateFiles(_gecmis, "*.json")
            .Select(d => DateTime.TryParseExact(Path.GetFileNameWithoutExtension(d), GecmisBicimi, null, default, out var z) ? z : default)
            .Where(z => z != default).OrderDescending()];

    /// <summary>Eski bir hâle döner. Şimdiki hâl de geçmişe eklenir, yani bu işlem de geri alınabilir.</summary>
    public bool GeriDon(DateTime zaman)
    {
        Ayarlar? eski;
        try { eski = Coz(File.ReadAllText(GecmisDosyasi(zaman))); }
        catch (Exception h) when (CozmeHatasi(h) || h is IOException) { return false; }
        GecmiseEkle(Metin());
        Simdiki = eski;
        Dosya.AtomikYaz(_yol, Metin());
        Degisti?.Invoke();
        return true;
    }

    public string DisaAktar() => Metin();

    /// <summary>Yedekteki ayarları kurar. Şimdiki hâl geçmişe eklenir.</summary>
    public bool IceAktar(string metin)
    {
        Ayarlar yeni;
        try { yeni = Coz(metin); }
        catch (Exception h) when (CozmeHatasi(h)) { return false; }
        GecmiseEkle(Metin());
        Simdiki = yeni;
        Dosya.AtomikYaz(_yol, Metin());
        Degisti?.Invoke();
        return true;
    }

    private string Metin() => JsonSerializer.Serialize(Simdiki, Secenekler);

    private string GecmisDosyasi(DateTime zaman) => Path.Combine(_gecmis, zaman.ToString(GecmisBicimi) + ".json");

    private void GecmiseEkle(string metin)
    {
        var zaman = DateTime.Now;
        while (File.Exists(GecmisDosyasi(zaman))) zaman = zaman.AddMilliseconds(1);
        Dosya.AtomikYaz(GecmisDosyasi(zaman), metin);
        foreach (var fazla in Gecmis().Skip(EnFazlaGecmis)) File.Delete(GecmisDosyasi(fazla));
    }

    private Ayarlar Yukle()
    {
        if (!File.Exists(_yol)) return new Ayarlar();
        try
        {
            return Coz(File.ReadAllText(_yol));
        }
        catch (Exception h) when (CozmeHatasi(h))
        {
            BozukYedek = $"{_yol}.bozuk-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(_yol, BozukYedek, overwrite: true);
            return new Ayarlar();
        }
    }

    private static bool CozmeHatasi(Exception h) => h is JsonException or InvalidOperationException or FormatException;

    private static Ayarlar Coz(string metin)
    {
        var kok = JsonNode.Parse(metin) as JsonObject ?? throw new JsonException(Dil.C("Ayar dosyası bir nesne değil."));
        var sema = kok[nameof(Ayarlar.SemaSurumu)]?.GetValue<int>() ?? 1;
        for (; sema < Ayarlar.GuncelSema; sema++)
        {
            Tasimalar[sema - 1](kok);
            kok[nameof(Ayarlar.SemaSurumu)] = sema + 1;
        }
        return kok.Deserialize<Ayarlar>(Secenekler) ?? new Ayarlar();
    }
}
