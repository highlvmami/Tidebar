namespace Tidebar.Core;

/// <summary>Takvime sürüklenip saat ayrılmış iş.</summary>
public sealed class PlanBlogu
{
    public Guid Kimlik { get; set; } = Guid.NewGuid();
    public string Ad { get; set; } = "";
    public DateTime Bas { get; set; }
    public int Dakika { get; set; } = 60;
}

public enum OlayTuru { Ders, Gun, Plan, Takvim }

/// <param name="Plan">Yalnızca kullanıcının ayırdığı saatlerde dolu.</param>
public sealed record TakvimOlayi(string Ad, DateTime Bas, DateTime Bit, bool TumGun, OlayTuru Tur, string Yer = "", Guid? Plan = null);

/// <summary>Dersleri, sınav günlerini, ayrılan saatleri ve bağlanan takvimi tek listede toplar.</summary>
public static class Ajanda
{
    public const int Adim = 15, EnAz = 15, EnCok = 8 * 60, EnFazlaPlan = 500;
    private static readonly TimeSpan GunBasi = TimeSpan.FromHours(9), GunSonu = TimeSpan.FromHours(23);

    /// <summary>Verilen gün aralığındaki olaylar, son gün dahil değil.</summary>
    public static List<TakvimOlayi> Olaylar(DateOnly bas, DateOnly bit, IEnumerable<Ders> dersler, IEnumerable<OnemliGun> gunler, IEnumerable<PlanBlogu> planlar, IEnumerable<TakvimOlayi> takvim)
    {
        var (b, s) = (bas.ToDateTime(default), bit.ToDateTime(default));
        var l = new List<TakvimOlayi>();
        for (var g = bas; g < bit; g = g.AddDays(1))
            foreach (var d in dersler.Where(d => d.Gun == g.DayOfWeek)) l.Add(new(d.Ad, g.ToDateTime(d.Bas), g.ToDateTime(d.Bit), false, OlayTuru.Ders, d.Yer));
        l.AddRange(gunler.Where(g => g.Tarih >= bas && g.Tarih < bit).Select(g => new TakvimOlayi(g.Ad, g.Tarih.ToDateTime(default), g.Tarih.AddDays(1).ToDateTime(default), true, OlayTuru.Gun)));
        l.AddRange(planlar.Select(p => new TakvimOlayi(p.Ad, p.Bas, p.Bas.AddMinutes(p.Dakika), false, OlayTuru.Plan, Plan: p.Kimlik)).Where(o => o.Bas < s && o.Bit > b));
        l.AddRange(takvim.Where(o => o.Bas < s && o.Bit > b));
        l.Sort((x, y) => x.TumGun != y.TumGun ? (x.TumGun ? -1 : 1) : x.Bas.CompareTo(y.Bas));
        return l;
    }

    public static DateTime Yuvarla(DateTime t) => t.Date.AddMinutes(Math.Round(t.TimeOfDay.TotalMinutes / Adim) * Adim);

    /// <summary>O gün dokuzdan sonra başka bir şeyle çakışmayan ilk saat. Yer yoksa null.</summary>
    public static DateTime? BosSaat(DateOnly gun, IReadOnlyList<TakvimOlayi> olaylar, int dakika, DateTime simdi)
    {
        var g = gun.ToDateTime(default);
        var bas = g + GunBasi;
        if (simdi > bas) bas = simdi.Date.AddMinutes(Math.Ceiling(simdi.TimeOfDay.TotalMinutes / Adim) * Adim);
        for (; bas.AddMinutes(dakika) <= g + GunSonu; bas = bas.AddMinutes(Adim))
            if (!olaylar.Any(o => !o.TumGun && o.Bas < bas.AddMinutes(dakika) && o.Bit > bas)) return bas;
        return null;
    }

    /// <summary>Çakışan olaylar yan yana dursun diye her birinin sütunu ve grubundaki sütun sayısı.</summary>
    public static IReadOnlyList<(TakvimOlayi Olay, int Sutun, int Toplam)> Yerlestir(IEnumerable<TakvimOlayi> olaylar)
    {
        var sonuc = new List<(TakvimOlayi, int, int)>();
        var grup = new List<(TakvimOlayi O, int S)>();
        var bitis = DateTime.MinValue;
        foreach (var o in olaylar.Where(o => !o.TumGun).OrderBy(o => o.Bas).ThenByDescending(o => o.Bit))
        {
            if (o.Bas >= bitis) Bitir();
            var s = 0;
            while (grup.Any(x => x.S == s && x.O.Bit > o.Bas)) s++;
            grup.Add((o, s));
            if (o.Bit > bitis) bitis = o.Bit;
        }
        Bitir();
        return sonuc;

        void Bitir()
        {
            var n = grup.Count == 0 ? 0 : grup.Max(x => x.S) + 1;
            sonuc.AddRange(grup.Select(x => (x.O, x.S, n)));
            grup.Clear();
        }
    }

    /// <summary>Son bakıştan beri başlayan, ayrılmış saatler.</summary>
    public static IEnumerable<PlanBlogu> Baslayanlar(IEnumerable<PlanBlogu> planlar, DateTime once, DateTime simdi) => planlar.Where(p => p.Bas > once && p.Bas <= simdi && simdi - p.Bas < TimeSpan.FromMinutes(5));
}
