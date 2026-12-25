using Tidebar.Core.Ayar;

namespace Tidebar.Core;

public enum DockKenar { Alt, Sol, Sag }
public enum DockZemini { Cam, TekHap, Baloncuk, Yok, Adacik }
public enum DockGosterge { Nokta, Cizgi, Isilti, HerPencere }
public enum DockAcilim { Liste, Izgara, Yelpaze }

/// <summary>Bir durum için ayrı dock: ders, kod veya oyun.</summary>
public sealed record DockProfili(string Ad, List<SabitUygulama> Sabitler, List<DockKlasoru> Klasorler);

/// <summary>Dock'taki öğelerin sırası, ayraçları, klasörleri ve profilleri.</summary>
public static class DockDuzeni
{
    public const string AyracOneki = "*ayrac:", Genel = "Genel";
    public static readonly IReadOnlyList<string> HazirProfiller = [Genel, "Ders", "Kod", "Oyun"];

    public static bool Ayrac(string yol) => yol.StartsWith(AyracOneki, StringComparison.Ordinal);
    private static bool Ayni(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Verilen uygulamanın sağına ayraç koyar.</summary>
    public static void AyracEkle(Ayarlar a, string yol)
    {
        var l = a.DockSabitleri ??= [];
        var yer = l.FindIndex(s => Ayni(s.Yol, yol));
        if (yer < 0) return;
        var n = 1;
        while (l.Exists(s => s.Yol == AyracOneki + n)) n++;
        l.Insert(yer + 1, new SabitUygulama("Ayraç", AyracOneki + n));
    }

    /// <summary>Sürüklemeden sonraki sıra. Listede adı geçmeyen sabit sona kalır, hiçbiri kaybolmaz.</summary>
    public static void Sirala(Ayarlar a, IReadOnlyList<string> sira)
    {
        if (a.DockSabitleri is { } l) a.DockSabitleri = Siralama.Uygula(l, [.. sira.Select(s => s.ToLowerInvariant())], s => s.Yol.ToLowerInvariant());
    }

    /// <summary>Bir ikon ötekinin üstüne bırakıldı: ikisi yeni klasör olur.</summary>
    /// <returns>Klasörün adı; öğelerden biri sabit değilse null.</returns>
    public static string? KlasorYap(Ayarlar a, string tasinan, string hedef)
    {
        if (a.DockSabitleri is not { } l || Ayni(tasinan, hedef) || Ayrac(tasinan) || Ayrac(hedef)) return null;
        if (l.Find(s => Ayni(s.Yol, tasinan)) is not { } t || l.Find(s => Ayni(s.Yol, hedef)) is not { } h) return null;
        var n = 1;
        while (a.DockKlasorleri.Exists(k => k.Ad == Dil.B($"Klasör {n}"))) n++;
        a.DockKlasorleri.Add(new DockKlasoru(Dil.B($"Klasör {n}"), [h, t]));
        l.RemoveAll(s => s == t || s == h);
        return Dil.B($"Klasör {n}");
    }

    public static bool KlasoreKoy(Ayarlar a, string tasinan, string klasor)
    {
        if (a.DockSabitleri?.Find(s => Ayni(s.Yol, tasinan)) is not { } t || Ayrac(tasinan) || a.DockKlasorleri.Find(k => k.Ad == klasor) is not { } k) return false;
        if (!k.Uygulamalar.Exists(u => Ayni(u.Yol, t.Yol))) k.Uygulamalar.Add(t);
        a.DockSabitleri.Remove(t);
        return true;
    }

    /// <summary>Şu anki dock'u kendi profiline yazar, istenen profili yükler. İlk kez açılan profil şimdiki dock'un kopyasıyla başlar.</summary>
    public static void ProfilSec(Ayarlar a, string ad)
    {
        var simdiki = a.DockProfili.Length == 0 ? Genel : a.DockProfili;
        if (simdiki == ad || a.DockSabitleri is null) return;
        a.DockProfilleri.RemoveAll(p => p.Ad == simdiki);
        a.DockProfilleri.Add(new DockProfili(simdiki, a.DockSabitleri, a.DockKlasorleri));
        a.DockProfili = ad;
        var yeni = a.DockProfilleri.Find(p => p.Ad == ad);
        // Listeler paylaşılmaz, yoksa bir profildeki değişiklik ötekine de geçerdi.
        a.DockSabitleri = [.. yeni?.Sabitler ?? a.DockSabitleri];
        a.DockKlasorleri = [.. (yeni?.Klasorler ?? a.DockKlasorleri).Select(k => new DockKlasoru(k.Ad, [.. k.Uygulamalar]))];
    }

    /// <summary>Tekerlekle gezerken sıradaki pencere. Sıra tutamaca göre sabittir, öne gelen pencere sırayı bozmaz.</summary>
    public static nint SonrakiPencere(IEnumerable<nint> pencereler, nint onde, int yon)
    {
        var l = pencereler.Order().ToList();
        if (l.Count == 0) return 0;
        var i = l.IndexOf(onde);
        return i < 0 ? l[yon > 0 ? 0 : ^1] : l[((i + yon) % l.Count + l.Count) % l.Count];
    }

    /// <summary>Sürüklenen ikonun yeni sırası ve altındaki ikon. Orta kısım klasör yapar, orta geçilince yer değişir.</summary>
    /// <param name="ortalar">Öteki ikonların ortaları, sürüklenen dahil.</param>
    /// <returns>Yer: taşınacağı sıra. Hedef: üstüne bırakılırsa klasör olacak ikon, yoksa -1.</returns>
    public static (int Yer, int Hedef) Surukle(IReadOnlyList<double> ortalar, int tutulan, double imlec, double klasorPayi)
    {
        var yer = tutulan;
        while (yer + 1 < ortalar.Count && imlec > ortalar[yer + 1] + klasorPayi) yer++;
        while (yer > 0 && imlec < ortalar[yer - 1] - klasorPayi) yer--;
        for (var i = 0; i < ortalar.Count; i++) if (i != tutulan && Math.Abs(imlec - ortalar[i]) <= klasorPayi) return (tutulan, i);
        return (yer, -1);
    }
}
