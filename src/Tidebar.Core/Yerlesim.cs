using System.Text.Json;
using Tidebar.Core.Ayar;

namespace Tidebar.Core;

/// <summary>Kullanıcının adını verip sakladığı yerleşim.</summary>
public sealed class KayitliYerlesim
{
    public string Ad { get; set; } = "";
    public YerlesimDurumu Durum { get; set; } = new();
}

/// <summary>Neyin nerede, hangi sırada durduğu ve açık olup olmadığı.</summary>
public sealed class YerlesimDurumu
{
    public List<string> Ada { get; set; } = [];
    public List<string> AdaGizli { get; set; } = [];
    public List<string> PanelSol { get; set; } = [];
    public List<string> PanelSag { get; set; } = [];
    public List<string> DockBas { get; set; } = [];
    public List<string> DockSon { get; set; } = [];
    /// <summary>Eski kayıtlarda yoktur.</summary>
    public List<string>? DockKose { get; set; }
    public List<string> Hizli { get; set; } = [];
    public List<string> HizliGizli { get; set; } = [];
    public List<string> Koseler { get; set; } = [];
    public DockKenar DockKenar { get; set; }
    public string HapEki { get; set; } = "";
    /// <summary>Yerleşimdeki modüllerin açık olup olmadığı.</summary>
    public Dictionary<string, bool> Moduller { get; set; } = [];

    public bool Ayni(YerlesimDurumu d) => JsonSerializer.Serialize(this) == JsonSerializer.Serialize(d);
}

public static class Yerlesim
{
    public static readonly IReadOnlyList<string>
        VarsayilanSol = ["sol-uygulama", "sol-dosya", "sol-alan", "sol-proje", "sol-ders", "sol-kod", "sol-github", "sol-liste"],
        VarsayilanSag = ["sag-widget", "sag-sohbet", "sag-not", "sag-aliskanlik", "sag-kelime", "sag-ses", "sag-ekran"],
        VarsayilanDockBas = [],
        VarsayilanDockSon = ["dock-w-akilli", "dock-w-sarki", "dock-w-hava", "dock-w-pil", "dock-w-saat", "dock-w-durum"],
        VarsayilanDockKose = ["dock-ayarlar", "dock-cop", "dock-indirilen", "dock-muzik"],
        VarsayilanHizli = ["baglanti", "hafif", "ses", "kisayol", "pil"],
        VarsayilanBaslat = ["sabit", "liste", "kisayol", "guc"];

    public static (List<string> Sol, List<string> Sag) Paneller(Ayarlar a) => Dagit(VarsayilanSol, VarsayilanSag, a.PanelSol, a.PanelSag);
    /// <summary>Dock'un ekleri: uygulamalardan önce, sonra ve sol alt köşede. Köşe hiç kaydedilmediyse varsayılan grup öteki listelerden alınır.</summary>
    public static (List<string> Bas, List<string> Son, List<string> Kose) Dock(Ayarlar a)
    {
        var kose = (a.DockEkKose ?? VarsayilanDockKose).Distinct().Where(k => VarsayilanDockBas.Concat(VarsayilanDockSon).Concat(VarsayilanDockKose).Contains(k)).ToList();
        var kayitli = a.DockEkBas.Concat(a.DockEkSon).ToHashSet();
        // Kayıtların hiçbirinde olmayan öğe kendi yerinin sonuna gelir.
        kose.AddRange(VarsayilanDockKose.Where(k => !kose.Contains(k) && !kayitli.Contains(k)));
        var (bas, son) = Dagit([.. VarsayilanDockBas.Except(kose)], [.. VarsayilanDockSon.Concat(VarsayilanDockKose).Except(kose)], a.DockEkBas, a.DockEkSon);
        return (bas, son, kose);
    }
    public static List<string> Baslat(Ayarlar a) => Siralama.Uygula(VarsayilanBaslat, a.BaslatSirasi, k => k);
    public static List<string> Hizli(Ayarlar a) => Siralama.Uygula(VarsayilanHizli, a.HizliSirasi, k => k);

    /// <summary>
    /// İki yere bölünen öğeleri kayda göre dağıtır. Kayıtta olmayan öğe kendi yerinin sonundadır,
    /// artık var olmayan öğe ve ikinci kez yazılan öğe atlanır.
    /// </summary>
    public static (List<string> Bir, List<string> Iki) Dagit(IReadOnlyList<string> varsayilanBir, IReadOnlyList<string> varsayilanIki, IReadOnlyList<string> bir, IReadOnlyList<string> iki)
    {
        var bilinen = varsayilanBir.Concat(varsayilanIki).ToHashSet();
        var b = bir.Where(bilinen.Remove).ToList();
        var i = iki.Where(bilinen.Remove).ToList();
        b.AddRange(varsayilanBir.Where(bilinen.Contains));
        i.AddRange(varsayilanIki.Where(bilinen.Contains));
        return (b, i);
    }

    /// <summary>Öğeyi listeye, verilen öğenin önüne koyar. Önüne konacak öğe yoksa sona gider.</summary>
    public static List<string> Koy(IEnumerable<string> liste, string kimlik, string? onune)
    {
        if (kimlik == onune) return [.. liste];
        var l = liste.Where(k => k != kimlik).ToList();
        var yer = onune is null ? -1 : l.IndexOf(onune);
        l.Insert(yer < 0 ? l.Count : yer, kimlik);
        return l;
    }

    /// <summary>Yalnızca görünen öğelerin sırası değişince gizli olanların yeri bozulmaz.</summary>
    public static List<string> SirayiKoru(IReadOnlyList<string> eski, IReadOnlyList<string> yeni)
    {
        var sira = new Queue<string>(yeni);
        var l = eski.Select(k => yeni.Contains(k) ? sira.Dequeue() : k).ToList();
        l.AddRange(sira);
        return l;
    }

    /// <param name="moduller">Yerleşimle birlikte saklanacak modüller.</param>
    public static YerlesimDurumu Al(Ayarlar a, IEnumerable<string> moduller, Func<string, bool> acikMi)
    {
        var (sol, sag) = Paneller(a);
        var (bas, son, kose) = Dock(a);
        return new()
        {
            Ada = [.. a.AdaSekmeSirasi], AdaGizli = [.. a.AdaGizli], PanelSol = sol, PanelSag = sag, DockBas = bas, DockSon = son, DockKose = kose, Hizli = Hizli(a), HizliGizli = [.. a.HizliGizli],
            Koseler = [.. a.Koseler], DockKenar = a.DockKenar, HapEki = a.HapEki, Moduller = moduller.ToDictionary(m => m, acikMi),
        };
    }

    public static void Uygula(Ayarlar a, YerlesimDurumu d)
    {
        (a.AdaSekmeSirasi, a.AdaGizli, a.PanelSol, a.PanelSag) = ([.. d.Ada], [.. d.AdaGizli], [.. d.PanelSol], [.. d.PanelSag]);
        (a.DockEkBas, a.DockEkSon, a.DockEkKose, a.HizliSirasi, a.HizliGizli) = ([.. d.DockBas], [.. d.DockSon], d.DockKose is null ? null : [.. d.DockKose], [.. d.Hizli], [.. d.HizliGizli]);
        (a.Koseler, a.DockKenar, a.HapEki) = ([.. d.Koseler], d.DockKenar, d.HapEki);
        foreach (var (k, acik) in d.Moduller) a.Moduller[k] = acik;
    }

    /// <summary>Hazır yerleşimler. Açılacakları yazar; listede olmayan sekme ve dock eki kapanır, ada ve paneller yerinde kalır.</summary>
    public static readonly IReadOnlyList<(string Ad, string Aciklama, string[] Acik)> Hazirlar =
    [
        ("Sade", "Yalnızca en gerekli sekmeler.", ["ozet", "muzik", "takvim", "sol-uygulama", "sag-widget", "sag-not", "dock-cop", "dock-ayarlar"]),
        ("Öğrenci", "Dersler, notlar, sayaç ve kelimeler önde.",
            ["ozet", "sayac", "notlar", "takvim", "muzik", "hesap", "ceviri", "sol-ders", "sol-dosya", "sol-uygulama", "sol-liste", "sag-not", "sag-kelime", "sag-aliskanlik", "sag-widget", "sag-ses", "dock-muzik", "dock-indirilen", "dock-cop", "dock-ayarlar"]),
        ("Oyuncu", "Sistem, oyunlar, müzik ve ses önde.",
            ["ozet", "sistem", "muzik", "oyunlar", "ses", "pil", "sol-uygulama", "sol-alan", "sol-liste", "sag-widget", "sag-ekran", "sag-ses", "dock-muzik", "dock-indirilen", "dock-cop", "dock-ayarlar"]),
        ("Yazılımcı", "Projeler, kod parçacıkları, GitHub ve sistem önde.",
            ["ozet", "sistem", "pano", "muzik", "notlar", "sayac", "sol-proje", "sol-kod", "sol-github", "sol-alan", "sol-dosya", "sag-sohbet", "sag-not", "sag-ekran", "sag-widget", "dock-muzik", "dock-indirilen", "dock-cop", "dock-ayarlar"]),
    ];

    /// <summary>Hazır yerleşimi şimdiki durumdan üretir. Sıra, hazır listedeki sıradır.</summary>
    /// <param name="dokunma">Olduğu gibi kalacak modüller: adanın, dock'un ve panellerin kendisi.</param>
    public static YerlesimDurumu HazirKur(string[] acik, IReadOnlyList<string> dokunma, YerlesimDurumu simdiki)
    {
        List<string> Diz(IEnumerable<string> l) => Siralama.Uygula(l, acik, k => k);
        return new()
        {
            Ada = [.. acik.Where(k => !k.Contains('-')).Take(1), "saat", .. acik.Where(k => !k.Contains('-')).Skip(1)], PanelSol = Diz(VarsayilanSol), PanelSag = Diz(VarsayilanSag),
            DockBas = [.. VarsayilanDockBas], DockSon = [.. VarsayilanDockSon], DockKose = [.. VarsayilanDockKose], Hizli = [.. VarsayilanHizli], Koseler = [.. simdiki.Koseler], DockKenar = simdiki.DockKenar, HapEki = simdiki.HapEki,
            Moduller = simdiki.Moduller.ToDictionary(m => m.Key, m => dokunma.Contains(m.Key) ? m.Value : acik.Contains(m.Key)),
        };
    }
}
