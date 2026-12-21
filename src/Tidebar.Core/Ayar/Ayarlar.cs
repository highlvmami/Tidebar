namespace Tidebar.Core.Ayar;

public sealed class Ayarlar
{
    public const int GuncelSema = 1;

    public int SemaSurumu { get; set; } = GuncelSema;

    /// <summary>Modül kimliği → açık mı. Listede olmayan modül kendi varsayılanını kullanır.</summary>
    public Dictionary<string, bool> Moduller { get; set; } = [];
}
