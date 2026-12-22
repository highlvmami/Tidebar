namespace Tidebar.Core;

/// <summary>Kopyalanan son metinler. Yalnızca bellekte durur, diske yazılmaz.</summary>
public sealed class PanoGecmisi
{
    public const int EnFazla = 25, EnUzun = 100_000;
    private readonly List<string> _ogeler = [];

    public IReadOnlyList<string> Ogeler => _ogeler;
    public event Action? Degisti;

    public void Ekle(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin) || metin.Length > EnUzun || _ogeler.Count > 0 && _ogeler[0] == metin) return;
        _ogeler.Remove(metin);
        _ogeler.Insert(0, metin);
        if (_ogeler.Count > EnFazla) _ogeler.RemoveAt(EnFazla);
        Degisti?.Invoke();
    }

    public void Sil(string metin) { if (_ogeler.Remove(metin)) Degisti?.Invoke(); }
    public void Temizle() { _ogeler.Clear(); Degisti?.Invoke(); }

    /// <summary>Boşluksuz, karışık türde karakterli kısa metin parola olabilir. Adres, yol ve e-posta sayılmaz.</summary>
    public static bool ParolayaBenzer(string metin)
    {
        var m = metin.Trim();
        if (m.Length is < 8 or > 64 || m.Any(char.IsWhiteSpace) || m.Contains("://") || m.Contains('\\') || m.Contains('/')) return false;
        if (System.Text.RegularExpressions.Regex.IsMatch(m, @"^[\w.+-]+@[\w-]+(\.[\w-]+)+$") || Guid.TryParse(m, out _)) return false;
        var tur = (m.Any(char.IsLower) ? 1 : 0) + (m.Any(char.IsUpper) ? 1 : 0) + (m.Any(char.IsDigit) ? 1 : 0) + (m.Any(c => !char.IsLetterOrDigit(c)) ? 1 : 0);
        return tur == 4 || tur == 3 && m.Any(char.IsDigit) && !System.Text.RegularExpressions.Regex.IsMatch(m, @"^[\p{L}_][\p{L}\d_.()-]*$");
    }

    /// <summary>Listede tek satırda görünecek kısaltma.</summary>
    public static string Ozet(string metin)
    {
        var bas = metin.TrimStart();
        return string.Join(' ', (bas.Length > 200 ? bas[..200] : bas).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
