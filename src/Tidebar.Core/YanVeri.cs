using System.Globalization;
using Tidebar.Core.Ayar;

namespace Tidebar.Core;

public sealed record CalismaAlani(string Ad, List<SabitUygulama> Uygulamalar);
public sealed record Ders(string Ad, DayOfWeek Gun, TimeOnly Bas, TimeOnly Bit, string Yer = "", string Klasor = "");
public sealed record PencereYeri(string Yol, string Baslik, int Sol, int Ust, int Sag, int Alt, bool Kapli);
public sealed record PencereKaydi(string Ad, List<PencereYeri> Pencereler);
public sealed record KodParcacigi(string Ad, string Kod);

public sealed class Aliskanlik
{
    public string Ad { get; set; } = "";
    public List<DateOnly> Gunler { get; set; } = [];

    public void Cevir(DateOnly g) { if (!Gunler.Remove(g)) Gunler.Add(g); }

    /// <summary>Bugün henüz yapılmadıysa seri dünden sayılır, gün bitmeden bozulmaz.</summary>
    public int Seri(DateOnly bugun)
    {
        var g = Gunler.Contains(bugun) ? bugun : bugun.AddDays(-1);
        var n = 0;
        for (; Gunler.Contains(g); g = g.AddDays(-1)) n++;
        return n;
    }
}

public sealed class YapiskanNot
{
    public Guid Kimlik { get; set; } = Guid.NewGuid();
    public string Metin { get; set; } = "";
    public double X { get; set; } = 200;
    public double Y { get; set; } = 160;
    public double En { get; set; } = 220;
    public double Boy { get; set; } = 190;
    public int Renk { get; set; }
}

public sealed class WidgetYeri
{
    public string Tur { get; set; } = "";
    /// <summary>Sütun (1-2) ve satır (1-3) sayısı.</summary>
    public int En { get; set; } = 1;
    public int Boy { get; set; } = 1;
}

/// <summary>Sol ve sağ panelde kullanıcının girdikleri.</summary>
public sealed class YanVeri
{
    public List<string> FavoriKlasorler { get; set; } = [];
    public List<string> ProjeKokleri { get; set; } = [];
    public List<CalismaAlani> Alanlar { get; set; } = [new(Dil.C("Ders"), []), new(Dil.C("Kod"), []), new(Dil.C("Oyun"), [])];
    public List<Ders> Dersler { get; set; } = [];
    public List<Kural> Kurallar { get; set; } = [];
    public List<Profil> Profiller { get; set; } = [];
    public List<Sahne> Sahneler { get; set; } = [];
    public List<PencereKaydi> Duzenler { get; set; } = [];
    public List<KodParcacigi> Parcaciklar { get; set; } = [];
    public List<Aliskanlik> Aliskanliklar { get; set; } = [];
    public List<YapiskanNot> YapiskanNotlar { get; set; } = [];
    public List<KanbanKarti> Kanban { get; set; } = [];
    public List<PencereCifti> Ciftler { get; set; } = [];
    /// <summary>Sanal masaüstünün kimliği → adı ve rengi.</summary>
    public Dictionary<string, MasaustuKaydi> MasaustuAdlari { get; set; } = [];
    public List<PlanBlogu> Planlar { get; set; } = [];
    /// <summary>Etiket → eklenen dosyaların yolu. Dosyaların kendisi yerinde kalır.</summary>
    public Dictionary<string, List<string>> EtiketDosyalari { get; set; } = [];
    public List<ListeOgesi> Listem { get; set; } = [];
    public List<SesKarisimi> Karisimlar { get; set; } = [];
    public List<MasaustuWidget> MasaustuWidgetlari { get; set; } = [];
    public string GithubKullanicisi { get; set; } = "";
    public List<WidgetYeri> Widgetlar { get; set; } =
        [new() { Tur = "saat", En = 2 }, new() { Tur = "sistem" }, new() { Tur = "gun" }, new() { Tur = "is", En = 2, Boy = 2 }, new() { Tur = "kelime", En = 2 }];
}

public static class DersProgrami
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>"Matematik pazartesi 09:00-10:30 B204" gibi tek satır. Yer yazılmayabilir.</summary>
    public static Ders? Oku(string satir)
    {
        var p = satir.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var g = Array.FindLastIndex(p, x => GunBul(x) is not null);
        if (g < 1 || g + 1 >= p.Length || p[g + 1].Split('-') is not [var a, var b]) return null;
        if (!Saat(a, out var bas) || !Saat(b, out var bit) || bit <= bas) return null;
        return new Ders(string.Join(' ', p[..g]), GunBul(p[g])!.Value, bas, bit, string.Join(' ', p[(g + 2)..]));

        static bool Saat(string s, out TimeOnly t) => TimeOnly.TryParseExact(s.Replace('.', ':'), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
    }

    private static DayOfWeek? GunBul(string s)
    {
        for (var i = 0; i < 7; i++)
            if (string.Equals(((DayOfWeek)i).ToString(), s, StringComparison.OrdinalIgnoreCase) || string.Equals(Tr.DateTimeFormat.DayNames[i], s, StringComparison.CurrentCultureIgnoreCase) || Tr.TextInfo.ToLower(Tr.DateTimeFormat.DayNames[i]) == Tr.TextInfo.ToLower(s) || (s.Length == 3 && Tr.TextInfo.ToLower(Tr.DateTimeFormat.AbbreviatedDayNames[i]) == Tr.TextInfo.ToLower(s)))
                return (DayOfWeek)i;
        return null;
    }

    /// <summary>Şu an süren veya sıradaki ders. Bir hafta ileriye kadar bakar.</summary>
    public static (Ders Ders, bool Suruyor, DateTime Bas)? Siradaki(IReadOnlyList<Ders> dersler, DateTime simdi)
    {
        (Ders, bool, DateTime)? en = null;
        foreach (var d in dersler)
        {
            var gun = simdi.Date.AddDays(((int)d.Gun - (int)simdi.DayOfWeek + 7) % 7);
            var (bas, bit) = (gun + d.Bas.ToTimeSpan(), gun + d.Bit.ToTimeSpan());
            if (bit <= simdi) bas = bas.AddDays(7);
            if (en is null || bas < en.Value.Item3) en = (d, bas <= simdi, bas);
        }
        return en;
    }
}
