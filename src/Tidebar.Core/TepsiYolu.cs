namespace Tidebar.Core;

/// <summary>Windows'un bildirim alanı kaydındaki dosya yolları.</summary>
public static class TepsiYolu
{
    /// <summary>"{klasör kimliği}\program.exe" biçimindeki yolu gerçek yola çevirir. Klasör bilinmiyorsa null.</summary>
    public static string? Coz(string? kayit, Func<Guid, string?> klasor)
    {
        if (string.IsNullOrWhiteSpace(kayit)) return null;
        if (kayit[0] != '{') return Path.IsPathFullyQualified(kayit) ? kayit : null;
        var son = kayit.IndexOf('}');
        if (son < 0 || !Guid.TryParse(kayit.AsSpan(0, son + 1), out var kimlik) || klasor(kimlik) is not { Length: > 0 } k) return null;
        return Path.Combine(k, kayit[(son + 1)..].TrimStart('\\'));
    }

    /// <summary>Windows'un kendi parçaları ve Tidebar listede yer almaz: kapatılmaları sistemi veya Tidebar'ı bozar.</summary>
    public static bool Gosterilir(string yol, string windows, string tidebar) => !Icinde(yol, windows) && !Icinde(yol, tidebar);

    private static bool Icinde(string yol, string klasor) =>
        klasor.Length > 0 && yol.StartsWith(klasor.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
}
