using System.Text.Json;

namespace Tidebar.Core;

public sealed record TasimaPlani(string Kaynak, string Hedef);

/// <summary>İndirilenler klasöründeki dosyaları türüne göre alt klasörlere taşır. Hiçbir dosyanın üstüne yazmaz, silmez; son taşıma geri alınabilir.</summary>
public sealed class IndirilenDuzenleyici(string klasor, string kayit, Func<string, bool>? atla = null)
{
    /// <summary>Alt klasörlere, gizli ve inmekte olan dosyalara dokunmaz.</summary>
    public IReadOnlyList<TasimaPlani> Planla()
    {
        if (!Directory.Exists(klasor)) return [];
        var alinan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return [.. new DirectoryInfo(klasor).EnumerateFiles("*", new EnumerationOptions { AttributesToSkip = FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true })
            .Where(d => !Indirme.Gecici(d.FullName) && atla?.Invoke(d.FullName) != true).OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new TasimaPlani(d.FullName, Bos(Path.Combine(klasor, DosyaTuru.Ad(DosyaTuru.Bul(d.Name) is var t && t == Tur.Uygulama ? Tur.Kurulum : t)), d.Name, alinan)))];
    }

    /// <returns>Taşınan ve taşınamayan sayısı.</returns>
    public (int Tasinan, int Kalan) Uygula(IEnumerable<TasimaPlani> plan)
    {
        var olan = new List<TasimaPlani>();
        var kalan = 0;
        foreach (var p in plan)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(p.Hedef)!);
                File.Move(p.Kaynak, p.Hedef, overwrite: false);
                olan.Add(p);
                // Her dosyadan sonra yazılır; yarıda kesilse de taşınanlar geri alınabilir.
                Dosya.AtomikYaz(kayit, JsonSerializer.Serialize(olan));
            }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { kalan++; }
        }
        return (olan.Count, kalan);
    }

    public int GeriAlinabilir => Oku().Count;

    public (int Donen, int Kalan) GeriAl()
    {
        var (donen, kalan) = (0, new List<TasimaPlani>());
        foreach (var p in Oku())
        {
            try
            {
                if (File.Exists(p.Kaynak)) { kalan.Add(p); continue; }
                File.Move(p.Hedef, p.Kaynak, overwrite: false);
                donen++;
                // Yalnızca boş kalan klasör silinir.
                if (Path.GetDirectoryName(p.Hedef) is { } k && !Directory.EnumerateFileSystemEntries(k).Any()) Directory.Delete(k);
            }
            catch (FileNotFoundException) { }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException) { kalan.Add(p); }
        }
        if (kalan.Count == 0) File.Delete(kayit); else Dosya.AtomikYaz(kayit, JsonSerializer.Serialize(kalan));
        return (donen, kalan.Count);
    }

    private List<TasimaPlani> Oku()
    {
        try { return File.Exists(kayit) ? JsonSerializer.Deserialize<List<TasimaPlani>>(File.ReadAllText(kayit)) ?? [] : []; }
        catch (Exception h) when (h is IOException or JsonException or UnauthorizedAccessException) { return []; }
    }

    private static string Bos(string hedefKlasor, string ad, HashSet<string> alinan)
    {
        for (var i = 1; ; i++)
        {
            var y = Path.Combine(hedefKlasor, i == 1 ? ad : $"{Path.GetFileNameWithoutExtension(ad)} ({i}){Path.GetExtension(ad)}");
            if (!File.Exists(y) && alinan.Add(y)) return y;
        }
    }
}
