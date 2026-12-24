using System.IO;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;

namespace Tidebar.App.YapayZeka;

/// <summary>Gemini üyeliğinin kalan limitini Google'ın Antigravity aracından okur. Komut modele gitmez.</summary>
internal static class GeminiSorgu
{
    private static readonly TimeSpan EnSik = TimeSpan.FromMinutes(5), EnUzun = TimeSpan.FromSeconds(30);
    private static readonly string Arac = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "agy", "bin", "agy.exe");
    private static DateTime s_son;
    private static bool s_suruyor;

    public static bool Var => File.Exists(Arac);

    public static ClaudeLimitleri? Kayit() => ClaudeLimitleri.Oku(Yollar.Varsayilan.GeminiLimitleri);

    /// <summary>Yeni bilgi yazıldıysa true. Sık çağrılırsa bekler, aynı anda tek komut çalışır.</summary>
    public static async Task<bool> Oku()
    {
        if (s_suruyor || DateTime.Now - s_son < EnSik || !Var) return false;
        (s_suruyor, s_son) = (true, DateTime.Now);
        try
        {
            if (await AracCiktisi.Al(Arac, EnUzun, "usage", "--json") is not { } cikti || ClaudeLimitleri.AntigravitydenOku(cikti, DateTime.Now) is not { } l) return false;
            await Task.Run(() => l.Yaz(Yollar.Varsayilan.GeminiLimitleri));
            return true;
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return false; }
        finally { s_suruyor = false; }
    }
}
