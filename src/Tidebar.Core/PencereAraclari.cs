namespace Tidebar.Core;

/// <summary>Kullanıcının çizdiği ızgara alanı, çalışma alanına oranla.</summary>
public sealed record IzgaraAlani(double Sol, double Ust, double Sag, double Alt);

/// <summary>Fareyle ızgara çizme. Alanlar 12'ye 8 kareye oturur, üst üste binmez.</summary>
public static class IzgaraCizimi
{
    public const int Sutun = 12, Satir = 8, EnCok = 16;

    /// <summary>İki noktanın kapladığı kareler, 0-1 oranlarıyla.</summary>
    public static IzgaraAlani Kareler(double x1, double y1, double x2, double y2)
    {
        var (s, ss) = Aralik(x1, x2, Sutun);
        var (u, uu) = Aralik(y1, y2, Satir);
        return new(s, u, ss, uu);
        static (double, double) Aralik(double a, double b, int n)
        {
            int K(double d) => Math.Clamp((int)Math.Floor(d * n), 0, n - 1);
            return ((double)K(Math.Min(a, b)) / n, (double)(K(Math.Max(a, b)) + 1) / n);
        }
    }

    /// <summary>Yeni alan, üstüne geldiği eski alanların yerini alır.</summary>
    public static List<IzgaraAlani> Ekle(IEnumerable<IzgaraAlani> l, IzgaraAlani yeni) =>
        [.. l.Where(a => !Kesisir(a, yeni)).TakeLast(EnCok - 1), yeni];

    public static bool Kesisir(IzgaraAlani a, IzgaraAlani b)
    {
        const double e = 1e-6;
        return a.Sol < b.Sag - e && b.Sol < a.Sag - e && a.Ust < b.Alt - e && b.Ust < a.Alt - e;
    }
}

/// <summary>Tek tuşla kurulan masa: açılacak uygulamalar, yerleri, tema ve ses.</summary>
/// <param name="Tema">null: tema değişmez.</param>
/// <param name="Ses">0-100, null: ses değişmez.</param>
/// <param name="DockProfili">null: dock değişmez.</param>
public sealed record Sahne(string Ad, List<PencereYeri> Pencereler, string? Tema, int? Ses, string? DockProfili)
{
    /// <summary>Açılması gereken uygulamalar. Aynı uygulama bir kez açılır; ikinci penceresi açılmaz.</summary>
    public IReadOnlyList<string> Acilacaklar(IEnumerable<string> acik)
    {
        var a = acik.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. Pencereler.Select(p => p.Yol).Distinct(StringComparer.OrdinalIgnoreCase).Where(y => !a.Contains(y))];
    }
}

/// <summary>Bir odak süresinin kaydı.</summary>
public sealed class OdakKaydi
{
    public DateTime Bas { get; set; }
    /// <summary>Saniye.</summary>
    public int Sure { get; set; }
    /// <summary>Süre sonuna kadar sürdü mü.</summary>
    public bool Tamam { get; set; }
    public Dictionary<string, int> Uygulamalar { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public int Gecis { get; set; }
    /// <summary>Dikkat dağıtan uygulamada geçen saniye.</summary>
    public int Dagilan { get; set; }
    /// <summary>Dağılmadan geçen payın yüzdesi.</summary>
    public int Puan => Sure <= 0 ? 0 : Math.Clamp(100 - 100 * Dagilan / Sure, 0, 100);
}

public sealed class OdakVerisi
{
    public const int EnCok = 300;
    public List<OdakKaydi> Kayitlar { get; set; } = [];

    public void Ekle(OdakKaydi k) { Kayitlar.Add(k); if (Kayitlar.Count > EnCok) Kayitlar.RemoveRange(0, Kayitlar.Count - EnCok); }

    /// <summary>Son yedi günün odak dakikaları, bugün sonda.</summary>
    public IReadOnlyList<int> Hafta(DateOnly bugun) =>
        [.. Enumerable.Range(0, 7).Select(i => Kayitlar.Where(k => DateOnly.FromDateTime(k.Bas) == bugun.AddDays(i - 6)).Sum(k => k.Sure) / 60)];
}

/// <summary>Odak sürerken öndeki uygulama değiştikçe süreleri toplar.</summary>
public sealed class OdakSayaci(DateTime bas)
{
    public const int UyariAraligi = 180;
    /// <summary>Daha kısa süren denemeler kaydedilmez.</summary>
    public const int EnAz = 60;
    private readonly OdakKaydi _k = new() { Bas = bas };
    private string? _ad;
    private bool _dagitan;
    private DateTime _an = bas;
    private DateTime _uyari = DateTime.MinValue;

    /// <returns>Şimdi nazikçe uyarılmalı mı. Üç dakikada birden sık uyarmaz.</returns>
    public bool Onde(string? ad, bool dagitan, DateTime simdi)
    {
        Topla(simdi);
        if (_ad is not null && ad is not null && ad != _ad) _k.Gecis++;
        (_ad, _dagitan) = (ad ?? _ad, ad is null ? _dagitan : dagitan);
        if (!dagitan || ad is null || (simdi - _uyari).TotalSeconds < UyariAraligi) return false;
        _uyari = simdi;
        return true;
    }

    public OdakKaydi? Bitir(DateTime simdi, bool tamam)
    {
        Topla(simdi);
        _k.Sure = (int)(simdi - _k.Bas).TotalSeconds;
        _k.Tamam = tamam;
        return _k.Sure < EnAz ? null : _k;
    }

    private void Topla(DateTime simdi)
    {
        var sn = (int)Math.Round((simdi - _an).TotalSeconds);
        _an = simdi;
        if (_ad is null || sn <= 0) return;
        _k.Uygulamalar[_ad] = _k.Uygulamalar.GetValueOrDefault(_ad) + sn;
        if (_dagitan) _k.Dagilan += sn;
    }
}
