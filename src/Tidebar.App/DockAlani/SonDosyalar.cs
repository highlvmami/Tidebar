using System.IO;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

/// <summary>Windows'un tuttuğu son dosyalar listesi. Tidebar ayrıca kayıt tutmaz.</summary>
internal static class SonDosyalar
{
    private const int Bakilacak = 120;

    /// <param name="programYolu">Verilirse yalnızca o programın açtığı türdeki dosyalar.</param>
    public static IReadOnlyList<string> Al(int enFazla, string? programYolu = null, bool klasor = false)
    {
        var dizin = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent));
        if (!dizin.Exists) return [];
        var sonuc = new List<string>();
        var programlar = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var l in dizin.EnumerateFiles("*.lnk").OrderByDescending(f => f.LastWriteTimeUtc).Take(Bakilacak))
            {
                if (Kabuk.KisayolCoz(l.FullName) is not { } k || sonuc.Contains(k.Hedef, StringComparer.OrdinalIgnoreCase)) continue;
                // Ağ yolu uzun süre bekletebilir.
                if (k.Hedef.StartsWith(@"\\", StringComparison.Ordinal) || !(klasor ? Directory.Exists(k.Hedef) : File.Exists(k.Hedef))) continue;
                if (programYolu is not null && !Acar(Path.GetExtension(k.Hedef))) continue;
                sonuc.Add(k.Hedef);
                if (sonuc.Count == enFazla) break;
            }
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        return sonuc;

        bool Acar(string uzanti)
        {
            if (uzanti.Length == 0) return false;
            if (!programlar.TryGetValue(uzanti, out var b))
                programlar[uzanti] = b = Iliskilendirme.Program(uzanti)?.Equals(programYolu, StringComparison.OrdinalIgnoreCase) == true;
            return b;
        }
    }
}
