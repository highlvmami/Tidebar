using System.Globalization;

namespace Tidebar.Core;

public sealed record GunlukKaydi(DateTime An, string Metin);

/// <summary>Günlüğün son kayıtlarını okur. Hatanın alt satırları (yığın izi) atlanır.</summary>
public static class GunlukOkuyucu
{
    private const string Bicim = "yyyy-MM-dd HH:mm:ss";

    /// <returns>En yeni kayıt başta.</returns>
    public static IReadOnlyList<GunlukKaydi> Son(IEnumerable<string> satirlar, int enCok, string? evKlasoru = null)
    {
        var l = new Queue<GunlukKaydi>();
        foreach (var s in satirlar)
        {
            if (s.Length <= Bicim.Length + 1 || !DateTime.TryParseExact(s[..Bicim.Length], Bicim, CultureInfo.InvariantCulture, DateTimeStyles.None, out var an)) continue;
            var m = s[(Bicim.Length + 1)..];
            // Rapor paylaşılabilir; klasör yolunda kullanıcının adı geçer.
            if (!string.IsNullOrEmpty(evKlasoru)) m = m.Replace(evKlasoru, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
            l.Enqueue(new(an, m));
            if (l.Count > enCok) l.Dequeue();
        }
        return [.. l.Reverse()];
    }

    public static IReadOnlyList<GunlukKaydi> Oku(string yol, int enCok, string? evKlasoru = null)
    {
        try
        {
            using var a = new StreamReader(new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            return Son(Satirlar(a), enCok, evKlasoru);
        }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }

        static IEnumerable<string> Satirlar(StreamReader r) { while (r.ReadLine() is { } s) yield return s; }
    }
}
