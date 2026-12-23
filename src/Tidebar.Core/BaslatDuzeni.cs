using Tidebar.Core.Ayar;

namespace Tidebar.Core;

public enum BaslatGorunumu { Liste, Izgara, TamEkran }

/// <summary>Başlat menüsünde sabitlenenlerin sırası ve grupları. Grup, sabitler arasında "*grup:Ad" yoluyla durur.</summary>
public static class BaslatDuzeni
{
    public const string GrupOneki = "*grup:";
    private static bool Ayni(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
    public static bool Grup(string yol) => yol.StartsWith(GrupOneki, StringComparison.Ordinal);
    public static DockKlasoru? GrupBul(Ayarlar a, string yol) => Grup(yol) ? a.BaslatGruplari.Find(g => g.Ad == yol[GrupOneki.Length..]) : null;

    /// <summary>Taşınanı hedefin önüne veya arkasına koyar.</summary>
    public static void Tasi(Ayarlar a, string tasinan, string hedef, bool arkasina)
    {
        var l = a.BaslatSabitleri;
        if (Ayni(tasinan, hedef) || l.Find(s => Ayni(s.Yol, tasinan)) is not { } t || !l.Exists(s => Ayni(s.Yol, hedef))) return;
        l.Remove(t);
        l.Insert(l.FindIndex(s => Ayni(s.Yol, hedef)) + (arkasina ? 1 : 0), t);
    }

    /// <summary>Taşınanı hedefin üstüne bırakır: hedef grupsa içine girer, değilse ikisi yeni grup olur. Grup grubun içine girmez.</summary>
    public static bool Birlestir(Ayarlar a, string tasinan, string hedef)
    {
        var l = a.BaslatSabitleri;
        if (Ayni(tasinan, hedef) || Grup(tasinan) || l.Find(s => Ayni(s.Yol, tasinan)) is not { } t || l.FindIndex(s => Ayni(s.Yol, hedef)) is var yer && yer < 0) return false;
        if (GrupBul(a, hedef) is { } g) { if (!g.Uygulamalar.Exists(u => Ayni(u.Yol, t.Yol))) g.Uygulamalar.Add(t); l.Remove(t); return true; }
        if (Grup(hedef)) return false;
        var n = 1;
        while (a.BaslatGruplari.Exists(x => x.Ad == Dil.B($"Grup {n}"))) n++;
        a.BaslatGruplari.Add(new DockKlasoru(Dil.B($"Grup {n}"), [l[yer], t]));
        l[yer] = new SabitUygulama(Dil.B($"Grup {n}"), GrupOneki + Dil.B($"Grup {n}"));
        l.Remove(t);
        return true;
    }

    /// <returns>Ad boşsa veya başka bir grupta varsa false.</returns>
    public static bool AdDegistir(Ayarlar a, string eski, string yeni)
    {
        yeni = yeni.Trim();
        if (yeni.Length == 0 || yeni == eski || a.BaslatGruplari.Exists(g => g.Ad == yeni)) return false;
        var (i, s) = (a.BaslatGruplari.FindIndex(g => g.Ad == eski), a.BaslatSabitleri.FindIndex(x => x.Yol == GrupOneki + eski));
        if (i < 0 || s < 0) return false;
        a.BaslatGruplari[i] = a.BaslatGruplari[i] with { Ad = yeni };
        a.BaslatSabitleri[s] = new SabitUygulama(yeni, GrupOneki + yeni);
        return true;
    }

    /// <summary>Uygulamayı gruptan çıkarıp grubun yanına koyar. Tek uygulama kalan grup dağılır.</summary>
    public static void Cikar(Ayarlar a, string grup, string yol)
    {
        if (a.BaslatGruplari.Find(g => g.Ad == grup) is not { } g || g.Uygulamalar.Find(u => Ayni(u.Yol, yol)) is not { } u) return;
        g.Uygulamalar.Remove(u);
        var yer = a.BaslatSabitleri.FindIndex(s => s.Yol == GrupOneki + grup);
        a.BaslatSabitleri.Insert(yer < 0 ? a.BaslatSabitleri.Count : yer + 1, u);
        if (g.Uygulamalar.Count < 2) Dagit(a, grup);
    }

    public static void Dagit(Ayarlar a, string grup)
    {
        if (a.BaslatGruplari.Find(g => g.Ad == grup) is not { } g) return;
        var yer = a.BaslatSabitleri.FindIndex(s => s.Yol == GrupOneki + grup);
        if (yer >= 0) a.BaslatSabitleri.RemoveAt(yer); else yer = a.BaslatSabitleri.Count;
        a.BaslatSabitleri.InsertRange(yer, g.Uygulamalar.Where(u => !a.BaslatSabitleri.Exists(s => Ayni(s.Yol, u.Yol))));
        a.BaslatGruplari.Remove(g);
    }
}
