using System.Globalization;

namespace Tidebar.Core;

public enum YerlesimGunu { HerGun, HaftaIci, HaftaSonu }

/// <summary>Bir uygulama açıkken veya bir saat aralığında kurulacak yerleşim.</summary>
/// <param name="Yerlesim">"hazir:Öğrenci" veya "kayit:Akşam".</param>
/// <param name="Uygulama">Program adı, örneğin "code.exe". Boşsa saat aralığı geçerlidir.</param>
/// <param name="Bas">Aralığın başı, "HH:mm". Gece yarısını aşabilir.</param>
public sealed record YerlesimKurali(string Yerlesim, string Uygulama = "", string Bas = "", string Bit = "", YerlesimGunu Gun = YerlesimGunu.HerGun, bool Acik = true)
{
    public bool Uyar(DateTime an, IReadOnlySet<string> uygulamalar)
    {
        if (Uygulama.Length > 0) return uygulamalar.Contains(Uygulama);
        if (Saat(Bas) is not { } b || Saat(Bit) is not { } s || b == s) return false;
        var simdi = TimeOnly.FromDateTime(an);
        if (!simdi.IsBetween(b, s)) return false;
        // Gece yarısını aşan aralık, başladığı günün sayılır.
        var gun = (b > s && simdi < s ? an.AddDays(-1) : an).DayOfWeek;
        var sonu = gun is DayOfWeek.Saturday or DayOfWeek.Sunday;
        return Gun == YerlesimGunu.HerGun || sonu == (Gun == YerlesimGunu.HaftaSonu);
    }

    public static TimeOnly? Saat(string s) =>
        TimeOnly.TryParseExact(s.Trim().Replace('.', ':'), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    /// <summary>"Code", "code.exe" ve tam yol aynı programdır. Geçersizse boş.</summary>
    public static string ProgramAdi(string s)
    {
        var ad = s.Trim().Trim('"');
        ad = ad[(ad.LastIndexOfAny(['\\', '/']) + 1)..].ToLowerInvariant();
        return ad.Length == 0 ? "" : ad.EndsWith(".exe", StringComparison.Ordinal) ? ad : ad + ".exe";
    }

    /// <summary>Şu an geçerli kural. Açık uygulama saatten önce gelir, eşitlikte listede önce olan kazanır.</summary>
    public static YerlesimKurali? Sec(IReadOnlyList<YerlesimKurali> kurallar, DateTime an, IReadOnlySet<string> uygulamalar) =>
        kurallar.Where(k => k.Acik && k.Uyar(an, uygulamalar)).OrderBy(k => k.Uygulama.Length > 0 ? 0 : 1).FirstOrDefault();
}

/// <summary>Bir kuralın kurduğu yerleşim ve geri dönülecek hâl.</summary>
public sealed class AktifYerlesim
{
    public string Yerlesim { get; set; } = "";
    public YerlesimDurumu Onceki { get; set; } = new();
    public YerlesimDurumu Uygulanan { get; set; } = new();

    /// <summary>
    /// İstenen yerleşime geçişi hesaplar. Kural sürerken kullanıcı yerleşimi elle değiştirdiyse onun hâli korunur, eskisine dönülmez.
    /// </summary>
    /// <returns>Kurulacak durum (gerekmiyorsa null) ve kurulduktan sonra saklanacak kayıt.</returns>
    public static (YerlesimDurumu? Kur, AktifYerlesim? Kayit) Gec(AktifYerlesim? aktif, string? istenen, YerlesimDurumu simdiki, Func<string, YerlesimDurumu?> bul)
    {
        if (aktif?.Yerlesim == istenen) return (null, aktif);
        var elle = aktif is not null && !aktif.Uygulanan.Ayni(simdiki);
        if (istenen is not null && bul(istenen) is { } d)
            return (d, new AktifYerlesim { Yerlesim = istenen, Onceki = aktif is null || elle ? simdiki : aktif.Onceki, Uygulanan = d });
        return (aktif is null || elle ? null : aktif.Onceki, null);
    }
}
