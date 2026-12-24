using Tidebar.Core;

namespace Tidebar.App.Ortam;

/// <summary>Yerleşimi okuma ve kurma; yönetim ekranı ile yerleşim kuralları aynı yolu kullanır.</summary>
internal static class YerlesimIsleri
{
    public static readonly string[] Bolgeler = ["ada", "dock", "sol-panel", "sag-panel", "hizli-ayarlar", "kose", "ada-grup"];

    public static IEnumerable<string> Izlenen(Baglam b)
    {
        var var_ = b.Moduller!.Tanimlar.Select(t => t.Kimlik).ToHashSet();
        return Bolgeler.Concat(SekmeGruplari.Hepsi.SelectMany(g => g.Sekmeler)).Concat(Yerlesim.VarsayilanSol).Concat(Yerlesim.VarsayilanSag)
            .Concat(Yerlesim.VarsayilanDockBas).Concat(Yerlesim.VarsayilanDockSon).Where(var_.Contains);
    }

    public static YerlesimDurumu Durum(Baglam b) =>
        Yerlesim.Al(b.Ayarlar.Simdiki, Izlenen(b), k => b.Moduller!.Tanimlar.FirstOrDefault(t => t.Kimlik == k) is { } t && b.Moduller.AcikMi(t));

    public static void AdayiYenile(Baglam b, YerlesimDurumu once, YerlesimDurumu sonra)
    {
        if (!once.Ada.SequenceEqual(sonra.Ada) || !once.AdaGizli.SequenceEqual(sonra.AdaGizli)) b.SekmeleriYenile();
    }

    /// <summary>Hazır ve kayıtlı yerleşimler, kurallarda saklanan kimlikleriyle.</summary>
    public static IReadOnlyList<(string Kimlik, string Ad)> Secenekler(Baglam b) =>
        [.. Yerlesim.Hazirlar.Select(h => ("hazir:" + h.Ad, Dil.C(h.Ad))), .. b.Ayarlar.Simdiki.Yerlesimler.Select(y => ("kayit:" + y.Ad, y.Ad))];

    /// <summary>Kimliğin yerleşimi. Silinmişse null.</summary>
    public static YerlesimDurumu? Bul(Baglam b, string kimlik, YerlesimDurumu simdiki)
    {
        if (kimlik.StartsWith("hazir:", StringComparison.Ordinal))
            return Yerlesim.Hazirlar.FirstOrDefault(h => h.Ad == kimlik[6..]).Acik is { } acik ? Yerlesim.HazirKur(acik, Bolgeler, simdiki) : null;
        return kimlik.StartsWith("kayit:", StringComparison.Ordinal) ? b.Ayarlar.Simdiki.Yerlesimler.Find(y => y.Ad == kimlik[6..])?.Durum : null;
    }
}
