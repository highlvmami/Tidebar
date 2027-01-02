using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.Core;
using Tidebar.Native;
using Oturum = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Tidebar.App.Ortam;

/// <param name="Kimlik">Windows'un verdiği uygulama kimliği.</param>
internal sealed record MedyaUygulamasi(string Kimlik, string Ad, ImageSource? Ikon);

/// <summary>Birden çok uygulama çalarken hangisinin yönetileceği. Seçim yoksa Windows'un öne koyduğu kullanılır.</summary>
internal static class MedyaKaynagi
{
    private static readonly Dictionary<string, MedyaUygulamasi> s_taninan = [];

    public static string? Secili { get; private set; }
    public static event Action? Degisti;

    public static void Sec(string? kimlik)
    {
        if (Secili == kimlik) return;
        Secili = kimlik;
        Degisti?.Invoke();
    }

    /// <summary>Seçilen uygulama kapandıysa yenisi seçilene veya geri gelene kadar Windows'unki döner.</summary>
    public static Oturum? Bul(Yonetici? y)
    {
        try { return Secili is { } s && y?.GetSessions().FirstOrDefault(o => o.SourceAppUserModelId == s) is { } o ? o : y?.GetCurrentSession(); }
        catch (COMException) { return null; }
    }

    public static List<string> Hepsi(Yonetici? y)
    {
        try { return y is null ? [] : [.. y.GetSessions().Select(o => o.SourceAppUserModelId).Where(k => !string.IsNullOrEmpty(k)).Distinct()]; }
        catch (COMException) { return []; }
    }

    /// <summary>Kaynak seçiliyse komut ona gider, değilse klavyedeki medya tuşu gibi davranır.</summary>
    public static async void Calistir(byte tus, Action<Oturum> yap)
    {
        if (Secili is null) { Kabuk.MedyaTusu(tus); return; }
        try { if (Bul(await Yonetici.RequestAsync()) is { } o) yap(o); }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { Kabuk.MedyaTusu(tus); }
    }

    public static void CalDuraklat() => Calistir(0xB3, o => _ = o.TryTogglePlayPauseAsync());
    public static void Sonraki() => Calistir(0xB0, o => _ = o.TrySkipNextAsync());
    public static void Onceki() => Calistir(0xB1, o => _ = o.TrySkipPreviousAsync());

    public static async Task<MedyaUygulamasi> Tani(Baglam b, string kimlik)
    {
        if (s_taninan.TryGetValue(kimlik, out var u)) return u;
        // Kurulu uygulamalar listesinde olmayanın adı ve ikonu dosyasından gelir.
        var pencere = Pencere(b, kimlik, "")?.Yol;
        var (ad, ikon) = await IkonDeposu.KabukIsi(() =>
        {
            var yol = Kabuk.UygulamaOneki + kimlik;
            return Kabuk.GorunenAd(yol) is { Length: > 0 } a ? (a, IkonDeposu.Kucuk(yol)) : (null, pencere is null ? null : IkonDeposu.Kucuk(pencere));
        });
        ad ??= Path.GetFileNameWithoutExtension(pencere ?? (kimlik.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? kimlik : kimlik.Split('!')[0]));
        u = new(kimlik, ad.Length > 0 ? char.ToUpper(ad[0]) + ad[1..] : kimlik, ikon);
        // İkonu alınamayan uygulama sonra yeniden denenir.
        if (ikon is not null) s_taninan[kimlik] = u;
        return u;
    }

    private static AcikPencere? Pencere(Baglam b, string kimlik, string sarki)
    {
        using var l = new AcikPencereler(() => Oyunlar.Liste(b.Ayarlar.Simdiki.EkOyunlar), dinle: false);
        var uygun = l.Listele().Where(p => MedyaUygulama.Ayni(kimlik, p.Yol, Kabuk.PencereKimligi(p.Tutamac))).ToList();
        // Tarayıcının birkaç penceresi varsa adında şarkı yazan açılır.
        return (sarki.Length > 2 ? uygun.Find(p => p.Baslik.Contains(sarki, StringComparison.CurrentCultureIgnoreCase)) : null) ?? uygun.FirstOrDefault();
    }

    /// <summary>Çalan uygulamayı öne getirir; penceresi kapalıysa uygulamayı açar.</summary>
    public static async void OneGetir(Baglam b, string kimlik, string sarki)
    {
        if (Pencere(b, kimlik, sarki) is { } p) { AcikPencereler.OneGetir(p.Tutamac); return; }
        var yol = Kabuk.UygulamaOneki + kimlik;
        if (await IkonDeposu.KabukIsi(() => Kabuk.GorunenAd(yol)) is null || !BaslatMenusu.UygulamaDeposu.Ac(yol)) b.AdadaGoster(Dil.C("Çalan uygulamanın penceresi bulunamadı"));
    }

    /// <summary>Yalnızca çalan uygulamanın sesini değiştirir.</summary>
    /// <returns>Yeni düzey; uygulamanın sesi ayrı ayarlanamıyorsa null.</returns>
    public static async Task<double?> SesDegistir(Baglam b, string kimlik, double fark)
    {
        var pencere = Pencere(b, kimlik, "")?.Yol;
        return await Task.Run<double?>(() =>
        {
            var l = Ses.Uygulamalar();
            var ad = pencere is null ? null : Path.GetFileNameWithoutExtension(pencere);
            var s = l.Find(o => ad is not null && o.Surec.Equals(ad, StringComparison.OrdinalIgnoreCase));
            if (s is null && MedyaUygulama.Surec(kimlik, l.Select(o => o.Surec)) is { } bulunan) s = l.Find(o => o.Surec == bulunan);
            if (s is null) return null;
            var d = Math.Clamp(s.Duzey + fark, 0, 1);
            Ses.UygulamaDuzeyi(s.Surec, d);
            if (s.Sessiz && fark > 0) Ses.UygulamaSessiz(s.Surec, false);
            return d;
        });
    }
}
