namespace Tidebar.Core;

public static class Siralama
{
    /// <summary>Öğeleri kayıtlı sıraya dizer. Kayıtta olmayanlar kendi sıralarıyla sona gelir.</summary>
    public static List<T> Uygula<T>(IEnumerable<T> ogeler, IReadOnlyList<string> sira, Func<T, string> kimlik) =>
        [.. ogeler.OrderBy(o => sira.IndexOf(kimlik(o)) is var i && i < 0 ? int.MaxValue : i)];

    private static int IndexOf(this IReadOnlyList<string> liste, string aranan)
    {
        for (var i = 0; i < liste.Count; i++) if (liste[i] == aranan) return i;
        return -1;
    }
}
