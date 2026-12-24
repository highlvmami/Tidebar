namespace Tidebar.Core;

/// <summary>Tek düğmeyle süsleri kapatır, geri açınca yalnızca kendi kapattıklarını açar. İş gören modüllere dokunmaz.</summary>
public static class HafifMod
{
    private const string Dusuk = "dusuk-kaynak";
    public static readonly IReadOnlyList<string> Susler =
    [
        "tema-dalga", "gorsel-leke", "gorsel-kirilma", "gorsel-dalga", "gorsel-golge", "gorsel-gren", "gorsel-crt", "isik-donus", "cam-okunur", "tema-pencere",
        "dock-golge", "dock-toz", "dock-hale", "dock-su", "dock-onizleme", "dock-sirali", "ada-hareket", "dalga", "imlec-iz",
    ];

    public static bool Acik(Ayar.Ayarlar a) => a.HafifModKaydi is not null;

    /// <param name="acikMi">Modül şu an açık mı; ayarda yazmayan modülün varsayılanını da bilir.</param>
    public static void Ac(Ayar.Ayarlar a, Func<string, bool> acikMi)
    {
        if (Acik(a)) return;
        var kayit = Susler.Where(acikMi).ToList();
        foreach (var k in kayit) a.Moduller[k] = false;
        if (!acikMi(Dusuk)) { a.Moduller[Dusuk] = true; kayit.Add(Dusuk); }
        a.HafifModKaydi = kayit;
    }

    public static void Kapat(Ayar.Ayarlar a)
    {
        foreach (var k in a.HafifModKaydi ?? [])
            // Hafif moddayken kullanıcının kendi değiştirdiği modül onun seçtiği gibi kalır.
            if (a.Moduller.GetValueOrDefault(k) == (k == Dusuk)) a.Moduller[k] = k != Dusuk;
        a.HafifModKaydi = null;
    }
}
