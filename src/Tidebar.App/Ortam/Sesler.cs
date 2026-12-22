using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Kısa arayüz sesleri ve arkada dönen ortam sesi. Sesler hesaplanır, dosyadan okunmaz.</summary>
internal static class Sesler
{
    private static readonly Dictionary<(SesTuru, int, int, SesPaketi), byte[]> Bellek = [];
    private static readonly List<SesCikisi> Calanlar = [];
    private static SesCikisi? s_ortam;

    public static OrtamSesi? Ortam { get; private set; }

    public static void Cal(SesTuru tur, double siddet = 0.5, double yon = 0, SesPaketi paket = SesPaketi.Su)
    {
        Calanlar.RemoveAll(c => { if (!c.Bitti) return false; c.Dispose(); return true; });
        if (Calanlar.Count > 6) return;
        var k = (tur, (int)(siddet * 10), (int)Math.Round(yon * 4), paket);
        if (!Bellek.TryGetValue(k, out var wav)) Bellek[k] = wav = Sentez.Uret(tur, k.Item2 / 10.0, k.Item3 / 4.0, paket);
        if (SesCikisi.Cal(wav) is { } s) Calanlar.Add(s);
    }

    public static async Task OrtamCal(OrtamSesi? tur, double duzey)
    {
        s_ortam?.Dispose();
        (s_ortam, Ortam) = (null, tur);
        if (tur is not { } t) return;
        var wav = await Task.Run(() => Sentez.Ortam(t));
        if (Ortam != tur || s_ortam is not null) return;
        s_ortam = SesCikisi.Cal(wav, dongu: true);
        s_ortam?.Duzey(duzey);
    }

    public static void OrtamDuzeyi(double d) => s_ortam?.Duzey(d);
}
