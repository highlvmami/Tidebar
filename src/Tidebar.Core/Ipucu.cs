namespace Tidebar.Core;

/// <summary>Ekrandaki öğelere verilen kısa harf adları. Hiçbir ad bir başkasının başlangıcı değildir.</summary>
public static class Ipucu
{
    private const string Harfler = "asdfghjklqwertyuiopzxcvbnm";
    public const int EnFazla = 26 * 26;

    public static IReadOnlyList<string> Uret(int n) =>
        n <= Harfler.Length ? [.. Harfler.Take(n).Select(h => h.ToString())] : [.. Harfler.SelectMany(a => Harfler, (a, b) => $"{b}{a}").Take(Math.Min(n, EnFazla))];
}
