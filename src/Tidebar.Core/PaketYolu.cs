using System.Text.RegularExpressions;

namespace Tidebar.Core;

/// <summary>
/// Mağaza biçimindeki uygulamaların klasör adında sürüm numarası vardır: WindowsApps\Ad_1.2.3.4_x64__yayıncı.
/// Uygulama güncellenince klasör değişir ve kayıtlı yol boşa düşer.
/// </summary>
public static partial class PaketYolu
{
    // Ayar dosyasının metninde ters bölü çifttir.
    [GeneratedRegex(@"(?<=\\WindowsApps\\{1,2})(?<ad>[A-Za-z0-9.\-]+)_[0-9.]+_[A-Za-z0-9]*_[^_\\""/]*_(?<yayinci>[a-z0-9]{13})(?=[\\""]|$)", RegexOptions.IgnoreCase)]
    private static partial Regex Klasor();

    private static string Aile(Match m) => $"{m.Groups["ad"].Value}_{m.Groups["yayinci"].Value}";

    /// <summary>Metinde geçen paketler, sürümsüz adlarıyla.</summary>
    public static IReadOnlyList<string> Aileler(string metin) => [.. Klasor().Matches(metin).Select(Aile).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <param name="kurulu">Sürümsüz addan kurulu klasörün adına. Burada olmayan, yani kaldırılmış uygulamanın yolu değişmez.</param>
    public static string Yenile(string metin, IReadOnlyDictionary<string, string> kurulu) =>
        Klasor().Replace(metin, m => kurulu.GetValueOrDefault(Aile(m), m.Value));
}
