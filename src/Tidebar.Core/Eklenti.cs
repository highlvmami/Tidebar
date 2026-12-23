using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tidebar.Core;

/// <summary>Eklentinin bir komutu. Ya Tidebar komutlarını çalıştırır ya bir program veya adres açar.</summary>
public sealed class EklentiKomutu
{
    public string Ad { get; set; } = "";
    public string Simge { get; set; } = "\uEA86";
    /// <summary>Tidebar komutları: "ses:20", "profil:Ders" gibi.</summary>
    public List<string> Komutlar { get; set; } = [];
    /// <summary>Program, eklenti klasöründeki dosya veya https adresi.</summary>
    public string Program { get; set; } = "";
    public List<string> Argumanlar { get; set; } = [];
    /// <summary>Programın yazdığı ilk satır adada gösterilsin.</summary>
    public bool Adada { get; set; }
    /// <summary>0'dan büyükse program bu kadar dakikada bir kendiliğinden çalışır ve yazısı adada durur.</summary>
    public int Dakika { get; set; }
}

public sealed class Eklenti
{
    public string Ad { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string Yazar { get; set; } = "";
    public List<EklentiKomutu> Komutlar { get; set; } = [];
}

/// <summary>Klasördeki eklenti.json dosyasını okur. Dosyalardan biri değişirse özet değişir ve yeniden izin gerekir.</summary>
public static class EklentiOkuyucu
{
    public const string DosyaAdi = "eklenti.json";
    private const long EnBuyuk = 20 << 20;
    private static readonly JsonSerializerOptions Secenek = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <returns>Eklenti veya neden okunamadığı.</returns>
    public static (Eklenti? Eklenti, string Hata) Oku(string klasor)
    {
        Eklenti? e;
        try { e = JsonSerializer.Deserialize<Eklenti>(File.ReadAllText(Path.Combine(klasor, DosyaAdi)), Secenek); }
        catch (JsonException h) { return (null, Dil.B($"{DosyaAdi} okunamadı, satır {h.LineNumber + 1}.")); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return (null, Dil.B($"{DosyaAdi} açılamadı.")); }
        if (e is null || string.IsNullOrWhiteSpace(e.Ad)) return (null, Dil.C("Eklentinin adı yok."));
        if (e.Komutlar is not { Count: > 0 and <= 30 }) return (null, Dil.C("En az bir, en çok otuz komut olmalı."));
        foreach (var k in e.Komutlar)
        {
            if (string.IsNullOrWhiteSpace(k?.Ad)) return (null, Dil.C("Adı olmayan komut var."));
            if (k.Program.Length > 0 == k.Komutlar.Count > 0) return (null, Dil.B($"{k.Ad}: ya program ya komut listesi yazılmalı."));
            if (AdresMi(k.Program) ? !k.Program.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || k.Adada || k.Dakika > 0 : k.Program.Contains("://")) return (null, Dil.B($"{k.Ad}: yalnızca https adresi açılabilir."));
            if (k.Dakika < 0 || k.Dakika > 0 && k.Program.Length == 0) return (null, Dil.B($"{k.Ad}: dakika yalnızca programla kullanılır."));
        }
        return (e, "");
    }

    public static bool AdresMi(string p) => p.StartsWith("http", StringComparison.OrdinalIgnoreCase) && p.Contains("://");

    /// <summary>Klasördeki dosya varsa onun yolu, yoksa olduğu gibi. Klasörün dışına çıkan yol kabul edilmez.</summary>
    public static string ProgramYolu(string klasor, string program)
    {
        if (Path.IsPathRooted(program)) return program;
        var kok = Path.GetFullPath(klasor) + Path.DirectorySeparatorChar;
        var tam = Path.GetFullPath(Path.Combine(klasor, program));
        return tam.StartsWith(kok, StringComparison.OrdinalIgnoreCase) && File.Exists(tam) ? tam : Path.GetFileName(program);
    }

    /// <summary>Bütün dosyaların özeti. Klasör çok büyükse null, izin verilemez.</summary>
    public static string? Ozet(string klasor)
    {
        try
        {
            var dosyalar = new DirectoryInfo(klasor).GetFiles("*", SearchOption.AllDirectories).OrderBy(f => f.FullName, StringComparer.Ordinal).ToList();
            if (dosyalar.Sum(f => f.Length) > EnBuyuk) return null;
            using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var f in dosyalar)
            {
                h.AppendData(Encoding.UTF8.GetBytes($"{Path.GetRelativePath(klasor, f.FullName)}\0{f.Length}\0"));
                h.AppendData(File.ReadAllBytes(f.FullName));
            }
            return Convert.ToHexString(h.GetHashAndReset());
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>İzin penceresinde gösterilen, komutun tam olarak ne yaptığı.</summary>
    public static string Anlat(EklentiKomutu k) =>
        k.Komutlar.Count > 0 ? Dil.C("Tidebar komutu: ") + string.Join(", ", k.Komutlar)
        : (AdresMi(k.Program) ? Dil.C("Adres açar: ") : Dil.C("Program çalıştırır: ")) + string.Join(' ', [k.Program, .. k.Argumanlar]) + (k.Dakika > 0 ? Dil.B($" ({k.Dakika} dakikada bir)") : "");
}
