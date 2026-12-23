using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>Kısa arayüz sesleri ve arkada dönen, birbirine karışabilen ortam sesleri. Sesler hesaplanır, dosyadan okunmaz.</summary>
internal static class Sesler
{
    private static readonly Dictionary<(SesTuru, int, int, SesPaketi), byte[]> Bellek = [];
    private static readonly List<SesCikisi> Calanlar = [];
    /// <summary>Hazırlanan sesin çıkışı henüz null'dır.</summary>
    private static readonly Dictionary<OrtamSesi, SesCikisi?> s_ortam = [];
    private static readonly Dictionary<OrtamSesi, double> s_duzeyler = [];

    public static void Cal(SesTuru tur, double siddet = 0.5, double yon = 0, SesPaketi paket = SesPaketi.Su)
    {
        Calanlar.RemoveAll(c => { if (!c.Bitti) return false; c.Dispose(); return true; });
        if (Calanlar.Count > 6) return;
        var k = (tur, (int)(siddet * 10), (int)Math.Round(yon * 4), paket);
        if (!Bellek.TryGetValue(k, out var wav)) Bellek[k] = wav = Sentez.Uret(tur, k.Item2 / 10.0, k.Item3 / 4.0, paket);
        if (SesCikisi.Cal(wav) is { } s) Calanlar.Add(s);
    }

    /// <summary>Açık ortam sesleri ve düzeyleri.</summary>
    public static Dictionary<OrtamSesi, double> OrtamDuzeyleri => s_duzeyler.Where(x => x.Value > 0.01).ToDictionary(x => x.Key, x => Math.Round(x.Value, 2));
    public static double OrtamDuzeyi(OrtamSesi t) => s_duzeyler.GetValueOrDefault(t);

    /// <summary>Sesi verilen düzeyde çalar; sıfır susturur. Ses ilk açılışta arka planda hesaplanır.</summary>
    public static async void OrtamAyarla(OrtamSesi t, double duzey)
    {
        s_duzeyler[t] = duzey;
        if (duzey <= 0.01)
        {
            if (s_ortam.Remove(t, out var c)) c?.Dispose();
            return;
        }
        if (s_ortam.TryGetValue(t, out var calan)) { calan?.Duzey(duzey); return; }
        // Hazırlanırken gelen yeni düzeyler ikinci kez başlatmasın.
        s_ortam[t] = null;
        var wav = await Task.Run(() => Sentez.Ortam(t));
        if (!s_ortam.TryGetValue(t, out var yer) || yer is not null) return;
        if (SesCikisi.Cal(wav, dongu: true) is not { } s) { s_ortam.Remove(t); return; }
        s_ortam[t] = s;
        s.Duzey(s_duzeyler[t]);
    }

    public static void OrtamKur(IReadOnlyDictionary<OrtamSesi, double> duzeyler)
    {
        foreach (var t in Enum.GetValues<OrtamSesi>()) OrtamAyarla(t, duzeyler.GetValueOrDefault(t));
    }

    public static void OrtamSustur() { foreach (var t in Enum.GetValues<OrtamSesi>()) OrtamAyarla(t, 0); }
}
