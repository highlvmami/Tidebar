namespace Tidebar.Core.Arama;

/// <summary>Kullanıcının adını verdiği komut: bir uygulamayı, klasörü, dosyayı veya adresi açar.</summary>
/// <param name="Hedef">Adreste {} varsa komut adından sonra yazılan metin oraya gelir.</param>
public sealed record KendiKomutu(string Ad, string Hedef, string Arguman = "")
{
    /// <summary>Kaydedilebilir mi. Yalnızca web adresi veya tam dosya yolu kabul edilir.</summary>
    /// <returns>Sorun yoksa null.</returns>
    public static string? Denetle(string ad, string hedef, Func<string, bool> varMi)
    {
        if (ad.Trim().Length == 0) return Dil.C("Komuta bir ad ver");
        var h = hedef.Trim().Trim('"');
        if (h.Length == 0) return Dil.C("Açılacak uygulamayı, klasörü veya adresi yaz");
        if (Web(h)) return Uri.TryCreate(h.Replace("{}", "x"), UriKind.Absolute, out _) ? null : Dil.C("Bu adres geçerli değil");
        if (!Path.IsPathFullyQualified(h)) return Dil.C("Tam yol veya https:// ile başlayan adres yaz");
        return varMi(h) ? null : Dil.C("Bu dosya veya klasör yok");
    }

    public static bool Web(string hedef) => hedef.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || hedef.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    /// <summary>"proje tidebar" yazılınca {} yerine "tidebar" gelir.</summary>
    /// <returns>Yazılan bu komut değilse veya beklenen metin eksikse null.</returns>
    public (string Hedef, string Ad)? Coz(string metin)
    {
        if (!Web(Hedef) || !Hedef.Contains("{}")) return null;
        var m = metin.Trim();
        if (!m.StartsWith(Ad + " ", StringComparison.CurrentCultureIgnoreCase)) return null;
        var aranan = m[(Ad.Length + 1)..].Trim();
        return aranan.Length == 0 ? null : (WebKisayolu.Doldur(Hedef, aranan), $"{Ad}: {aranan}");
    }
}
