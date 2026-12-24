using System.IO;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;

namespace Tidebar.App.YapayZeka;

/// <summary>Claude Code'un kendi "/usage" komutundan limitleri okur. Komut modele gitmez, token harcamaz.</summary>
internal static class ClaudeSorgu
{
    private static readonly TimeSpan EnSik = TimeSpan.FromMinutes(2), EnUzun = TimeSpan.FromSeconds(25);
    private static DateTime s_son;
    private static bool s_suruyor, s_olmaz;

    public static bool Var => Bul() is not null;

    /// <summary>Yeni bilgi yazıldıysa true. Sık çağrılırsa bekler, aynı anda tek komut çalışır.</summary>
    public static async Task<bool> Oku()
    {
        if (s_suruyor || s_olmaz || DateTime.Now - s_son < EnSik || Bul() is not { } arac) return false;
        (s_suruyor, s_son) = (true, DateTime.Now);
        try
        {
            // Ayar kaynağı boş: kancalar ve eklentiler bu kısa komut için çalışmasın.
            if (await AracCiktisi.Al(arac, EnUzun, "-p", "/usage", "--no-session-persistence", "--setting-sources", "", "--output-format", "json") is not { } cikti) return false;
            var (yerel, l) = ClaudeLimitleri.KullanimdanOku(cikti, DateTime.Now);
            // Eski bir sürüm komutu tanımayıp modele sorduysa bir daha çağrılmaz, yoksa token harcardı.
            if (yerel == false) s_olmaz = true;
            if (l is null) return false;
            await Task.Run(() => l.Yaz(Yollar.Varsayilan.ClaudeLimitleri));
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return false; }
        finally { s_suruyor = false; }
    }

    private static string? Bul()
    {
        var ev = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin");
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Append(ev).Where(Path.IsPathFullyQualified)
            .SelectMany(k => (string[])[Path.Combine(k, "claude.exe"), Path.Combine(k, "claude.cmd")]).FirstOrDefault(File.Exists);
    }
}
