using System.Globalization;

namespace Tidebar.Core;

/// <summary>Tarayıcıların inerken kullandığı geçici dosya adları.</summary>
public static class Indirme
{
    private static readonly string[] Uzantilar = [".crdownload", ".part", ".partial", ".opdownload", ".download"];

    public static bool Gecici(string yol) => Uzantilar.Contains(Path.GetExtension(yol), StringComparer.OrdinalIgnoreCase);

    public static string Boyut(long bayt) => bayt switch
    {
        < 1_000_000 => $"{bayt / 1000} KB",
        < 1_000_000_000 => $"{bayt / 1_000_000} MB",
        _ => (bayt / 1e9).ToString("0.0", CultureInfo.GetCultureInfo("tr-TR")) + " GB",
    };

    public static string Sure(TimeSpan s) => s.TotalHours >= 1 ? $"{(int)s.TotalHours}:{s:mm\\:ss}" : $"{(int)s.TotalMinutes}:{s:ss}";
}
