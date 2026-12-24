namespace Tidebar.Core;

/// <summary>Bir parçanın (ada, dock, paneller, menüler) temadan ayrılan rengi ve doluluğu.</summary>
public sealed class ParcaBicimi
{
    public static readonly IReadOnlyList<string> Parcalar = ["ada", "dock", "panel", "menu"];
    public const double EnAzCam = 0.3;

    /// <summary>"#RRGGBB". Boşsa temanın rengi.</summary>
    public string Renk { get; set; } = "";
    /// <summary>0,3 saydam, 1 dolu. null: temanınki.</summary>
    public double? Cam { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] public bool Bos => Tema.Renk(Renk) is null && Cam is null;

    /// <summary>
    /// Parçanın zemin rengi. Yazılar temanın renginde kaldığı için seçilen renk, ikinci yazı da okunana kadar temanın zeminine yaklaştırılır.
    /// </summary>
    public (byte R, byte G, byte B) Zemin(Tema t)
    {
        var tema = t.CamRengi;
        if (Tema.Renk(Renk) is not { } r) return tema;
        for (var k = 0.0; k < 1; k += 0.05)
        {
            var c = (K(r.R, tema.R, k), K(r.G, tema.G, k), K(r.B, tema.B, k));
            var hex = Tema.Hex(c.Item1, c.Item2, c.Item3);
            if (Tema.Karsitlik(hex, t.Soluk) >= 4.5 && Tema.Karsitlik(hex, t.Metin) >= 4.5 && Tema.Karsitlik(hex, t.Vurgu) >= 3) return c;
        }
        return tema;
        static byte K(byte a, byte b, double k) => (byte)Math.Round(a + (b - a) * k);
    }

    public double Doluluk(Tema t) => Cam is { } c ? Math.Clamp(c, EnAzCam, 1) : t.Cam;
}
