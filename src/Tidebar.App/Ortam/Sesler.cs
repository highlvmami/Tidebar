using System.IO;
using System.Media;
using Tidebar.Core;

namespace Tidebar.App.Ortam;

/// <summary>Kısa arayüz sesleri. Aynı anda tek ses çalar, yenisi eskisini keser.</summary>
internal static class Sesler
{
    private static readonly Dictionary<(SesTuru, int, int), SoundPlayer> Bellek = [];

    public static void Cal(SesTuru tur, double siddet = 0.5, double yon = 0)
    {
        var anahtar = (tur, (int)(siddet * 10), (int)Math.Round(yon * 4));
        if (!Bellek.TryGetValue(anahtar, out var c)) Bellek[anahtar] = c = new SoundPlayer(new MemoryStream(Sentez.Uret(tur, anahtar.Item2 / 10.0, anahtar.Item3 / 4.0)));
        try { c.Play(); }
        catch (InvalidOperationException) { } // Ses aygıtı yok.
    }
}
