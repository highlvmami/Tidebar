namespace Tidebar.Core;

public static class Oyunlar
{
    /// <summary>Hile koruması kullanan yaygın oyunların süreç adları. Kullanıcı ayarlardan ekleyebilir.</summary>
    public static readonly string[] Bilinenler =
    [
        "VALORANT", "VALORANT-Win64-Shipping", "League of Legends", "cs2", "FortniteClient-Win64-Shipping",
        "r5apex", "r5apex_dx12", "TslGame", "RainbowSix", "RainbowSix_Vulkan", "EscapeFromTarkov", "destiny2",
        "Overwatch", "cod", "RustClient", "DeadByDaylight-Win64-Shipping", "FC26", "FC25",
    ];

    public static IReadOnlySet<string> Liste(IEnumerable<string> ekler) =>
        Bilinenler.Concat(ekler.Select(e => e.Trim()).Where(e => e.Length > 0)
                .Select(e => e.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? e[..^4] : e))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
}
