using System.Security.Cryptography;

namespace Tidebar.Core;

public enum TemizlikTuru { Gecici, Ayni, Kurulum, Buyuk }

/// <param name="Esi">Aynı dosyanın yerinde kalacak kopyası.</param>
public sealed record TemizlikOgesi(TemizlikTuru Tur, string Yol, long Boy, DateTime Tarih, string? Esi = null);

/// <summary>Yer kaplayan dosyaları bulur. Hiçbir şeyi silmez, yalnızca listeler; buluttaki dosyaları da indirmez.</summary>
/// <param name="gecici">Geçici klasör. null ise bakılmaz.</param>
/// <param name="klasorler">Büyük ve aynı dosyaların arandığı klasörler.</param>
public sealed class DiskTemizligi(string? gecici, string? indirilenler, IReadOnlyList<string> klasorler, DateTime simdi)
{
    public const long BuyukSiniri = 200L << 20, AyniSiniri = 1L << 20;
    public const int GeciciGunu = 7, KurulumGunu = 30, EnCokBuyuk = 40, EnCokAyni = 100;
    // Offline, RecallOnOpen, RecallOnDataAccess: içeriği bu bilgisayarda değil.
    private const FileAttributes Bulutta = FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;
    private static readonly HashSet<string> Atlanan = new(StringComparer.OrdinalIgnoreCase) { "node_modules", "__pycache__", "venv" };
    private static readonly EnumerationOptions Tek = new() { AttributesToSkip = 0, IgnoreInaccessible = true };

    public IReadOnlyList<TemizlikOgesi> Tara(CancellationToken iptal = default)
    {
        var dosyalar = new Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in klasorler) Topla(new DirectoryInfo(k), dosyalar, iptal);
        var ayni = Aynilar(dosyalar.Values, iptal);
        // Bir dosya tek yerde listelenir. Kalacak kopya hiç listelenmez: listelenseydi iki kopya birden silinebilirdi.
        var gorulen = new HashSet<string>(ayni.SelectMany(a => (string[])[a.Yol, a.Esi!]), StringComparer.OrdinalIgnoreCase);
        var kurulum = Kurulumlar().Where(k => gorulen.Add(k.Yol)).ToList();
        var buyuk = dosyalar.Values.Where(d => d.Length >= BuyukSiniri && !gorulen.Contains(d.FullName)).OrderByDescending(d => d.Length).Take(EnCokBuyuk)
            .Select(d => new TemizlikOgesi(TemizlikTuru.Buyuk, d.FullName, d.Length, d.LastWriteTime));
        return [.. Geciciler(iptal), .. ayni.Take(EnCokAyni), .. kurulum, .. buyuk];
    }

    /// <summary>Listelendiğinden beri değişmediyse ve aynı dosyanın kalacak kopyası duruyorsa silinebilir.</summary>
    public static bool Silinebilir(TemizlikOgesi o)
    {
        try
        {
            if (o.Tur == TemizlikTuru.Gecici) return Olc(o.Yol, default) is { } g && g.Boy == o.Boy && g.Tarih == o.Tarih && !Kullaniliyor(o.Yol);
            var d = new FileInfo(o.Yol);
            return d.Exists && d.Length == o.Boy && d.LastWriteTime == o.Tarih && (o.Esi is null || new FileInfo(o.Esi) is { Exists: true } e && e.Length == o.Boy);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return false; }
    }

    private IEnumerable<TemizlikOgesi> Geciciler(CancellationToken iptal)
    {
        if (gecici is null || !Directory.Exists(gecici)) yield break;
        foreach (var y in Directory.EnumerateFileSystemEntries(gecici, "*", Tek))
        {
            iptal.ThrowIfCancellationRequested();
            if (Olc(y, iptal) is { } o && (simdi - o.Tarih).TotalDays >= GeciciGunu) yield return new(TemizlikTuru.Gecici, y, o.Boy, o.Tarih);
        }
    }

    /// <summary>Toplam boy ve en yeni tarih. Okunamayan veya başka yere bağlanan öğe için null: içinde ne olduğu bilinmeden silinmez.</summary>
    private static (long Boy, DateTime Tarih)? Olc(string yol, CancellationToken iptal)
    {
        try
        {
            iptal.ThrowIfCancellationRequested();
            FileSystemInfo b = Directory.Exists(yol) ? new DirectoryInfo(yol) : new FileInfo(yol);
            if (!b.Exists || b.Attributes.HasFlag(FileAttributes.ReparsePoint)) return null;
            // Arşivden çıkan dosyanın değişme tarihi eskidir; oluşma tarihi yeniyse hâlâ kullanılıyor olabilir.
            var tarih = b.LastWriteTime > b.CreationTime ? b.LastWriteTime : b.CreationTime;
            if (b is FileInfo f) return (f.Length, tarih);
            var boy = 0L;
            foreach (var ic in Directory.EnumerateFileSystemEntries(yol, "*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
            {
                if (Olc(ic, iptal) is not { } i) return null;
                boy += i.Boy;
                if (i.Tarih > tarih) tarih = i.Tarih;
            }
            return (boy, tarih);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return null; }
    }

    private static bool Kullaniliyor(string yol)
    {
        try
        {
            foreach (var d in Directory.Exists(yol) ? Directory.EnumerateFiles(yol, "*", SearchOption.AllDirectories) : [yol])
                using (new FileStream(d, FileMode.Open, FileAccess.Read, FileShare.None, 1)) { }
            return false;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return true; }
    }

    private IEnumerable<TemizlikOgesi> Kurulumlar()
    {
        if (indirilenler is null || !Directory.Exists(indirilenler)) return [];
        return new DirectoryInfo(indirilenler).EnumerateFiles("*", Tek)
            .Where(d => d.Extension.ToLowerInvariant() is ".exe" or ".msi" or ".msix" or ".msixbundle" && (d.Attributes & Bulutta) == 0 && (simdi - d.CreationTime).TotalDays >= KurulumGunu)
            .OrderByDescending(d => d.Length).Select(d => new TemizlikOgesi(TemizlikTuru.Kurulum, d.FullName, d.Length, d.LastWriteTime));
    }

    private static void Topla(DirectoryInfo k, Dictionary<string, FileInfo> l, CancellationToken iptal)
    {
        iptal.ThrowIfCancellationRequested();
        try
        {
            // Yazılım projelerinde aynı dosyanın iki yerde durması olağandır.
            if (!k.Exists || k.LinkTarget is not null || Directory.Exists(Path.Combine(k.FullName, ".git"))) return;
            foreach (var d in k.EnumerateFiles("*", Tek))
                if ((d.Attributes & (Bulutta | FileAttributes.Hidden | FileAttributes.System)) == 0 && d.Length >= AyniSiniri && d.LinkTarget is null) l[d.FullName] = d;
            foreach (var a in k.EnumerateDirectories("*", Tek))
                if ((a.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0 && !a.Name.StartsWith('.') && !Atlanan.Contains(a.Name)) Topla(a, l, iptal);
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Önce boyu, sonra başı ve sonu, en son bütün içeriği karşılaştırılır. En eski kopya kalır.</summary>
    private static List<TemizlikOgesi> Aynilar(IEnumerable<FileInfo> dosyalar, CancellationToken iptal) =>
        [.. dosyalar.GroupBy(d => d.Length).Where(g => g.Count() > 1)
            .SelectMany(g => g.GroupBy(d => Ozet(d, 64 * 1024, iptal))).Where(g => g.Key is not null && g.Count() > 1)
            .SelectMany(g => g.GroupBy(d => Ozet(d, null, iptal))).Where(g => g.Key is not null && g.Count() > 1)
            .SelectMany(g =>
            {
                var sirali = g.OrderBy(d => d.CreationTime).ThenBy(d => d.FullName.Length).ToList();
                return sirali.Skip(1).Select(d => new TemizlikOgesi(TemizlikTuru.Ayni, d.FullName, d.Length, d.LastWriteTime, sirali[0].FullName));
            }).OrderByDescending(o => o.Boy)];

    /// <param name="uc">Verilirse yalnızca bu kadar bayt baştan ve sondan okunur.</param>
    private static string? Ozet(FileInfo d, int? uc, CancellationToken iptal)
    {
        try
        {
            using var s = new FileStream(d.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
            using var o = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var t = new byte[uc ?? 1 << 20];
            void Kat() { var n = s.ReadAtLeast(t, t.Length, throwOnEndOfStream: false); o.AppendData(t, 0, n); }
            if (uc is { } u)
            {
                Kat();
                s.Seek(Math.Max(0, s.Length - u), SeekOrigin.Begin);
                Kat();
            }
            else while (s.Position < s.Length) { iptal.ThrowIfCancellationRequested(); Kat(); }
            return Convert.ToHexString(o.GetHashAndReset());
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return null; }
    }
}
