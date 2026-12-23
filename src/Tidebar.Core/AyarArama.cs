namespace Tidebar.Core;

/// <summary>Ayarlarda arama: yazılan her sözcük ayarın adında veya açıklamasında geçmelidir.</summary>
public static class AyarArama
{
    public static bool Uyar(string aranan, params string[] metinler)
    {
        var hepsi = UygulamaArama.Sadelestir(string.Join(' ', metinler));
        return UygulamaArama.Sadelestir(aranan).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(k => hepsi.Contains(k, StringComparison.Ordinal));
    }
}
