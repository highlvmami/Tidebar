namespace Tidebar.Core;

/// <summary>Ekranda yüzen küçük kutunun bulunduğu yere göre aldığı biçim.</summary>
public enum KutuBicimi { Serbest, SolUst, SagUst, SolAlt, SagAlt, SolKenar, SagKenar, SolSakli, SagSakli }

/// <summary>Kutunun bir yerdeki durumu. Serbestken ortası ve üst kenarı, kenardayken ortası ekrana oranlıdır.</summary>
public sealed class KutuYeri
{
    /// <summary>null: kutunun kendi yeri.</summary>
    public double? Yatay { get; set; }
    public double Dikey { get; set; }
    public KutuBicimi Bicim { get; set; }
    /// <summary>Birbirine kenetlenen kutuların ortak adı. Boşsa kutu yalnızdır.</summary>
    public string Grup { get; set; } = "";

    public KutuYeri Kopya() => new() { Yatay = Yatay, Dikey = Dikey, Bicim = Bicim, Grup = Grup };
}

/// <summary>Bir kutunun saklanan ayarları.</summary>
public sealed class KutuAyari
{
    public const int EnCokUygulama = 40;

    /// <summary>Son bırakıldığı yer. null: hiç taşınmadı.</summary>
    public KutuYeri? Yer { get; set; }
    /// <summary>0 küçük, 1 orta, 2 büyük.</summary>
    public int Boy { get; set; } = 1;
    /// <summary>Yüzde. İmleç üstüne gelince kutu tam görünür.</summary>
    public int Saydamlik { get; set; } = 100;
    /// <summary>Müzik köşedeyken kapak yerine dönen plak.</summary>
    public bool Plak { get; set; }
    /// <summary>Uygulamanın süreç adı → o uygulama öndeyken bırakıldığı yer.</summary>
    public Dictionary<string, KutuYeri> Uygulamalar { get; set; } = [];

    public KutuYeri? YerAl(string? uygulama) => uygulama is not null && Uygulamalar.TryGetValue(uygulama, out var y) ? y : Yer;

    /// <summary>Genel yeri de değiştirir: kendi kaydı olmayan uygulamalarda kutu en son bırakıldığı yerde durur.</summary>
    public void YerYaz(KutuYeri yer, string? uygulama)
    {
        Yer = yer;
        if (uygulama is null) return;
        if (Uygulamalar.Count >= EnCokUygulama && !Uygulamalar.ContainsKey(uygulama)) Uygulamalar.Remove(Uygulamalar.Keys.First());
        Uygulamalar[uygulama] = yer.Kopya();
    }
}

/// <summary>Ekran ölçeğinden bağımsız dikdörtgen; başlangıcı çalışma alanının sol üst köşesidir.</summary>
public readonly record struct Cerceve(double X, double Y, double En, double Boy)
{
    public double Sag => X + En;
    public double Alt => Y + Boy;
    public double OrtaX => X + En / 2;
    public double OrtaY => Y + Boy / 2;

    public bool Keser(Cerceve o, double pay = 0) => X < o.Sag + pay && Sag > o.X - pay && Y < o.Alt + pay && Alt > o.Y - pay;
    public bool Icinde(double x, double y, double pay = 0) => x >= X - pay && x <= Sag + pay && y >= Y - pay && y <= Alt + pay;
}

/// <summary>Kutunun kenarlardan uzaklığı. Dock ve köşe düğmeleri altında kalmasın diye köşeye göre değişir.</summary>
public readonly record struct KutuBoslugu(double Sol, double Sag, double SolAlt, double SagAlt);

/// <summary>Yüzen kutuların biçimleri, boyları, yapışma ve kenetlenme yerleri.</summary>
public static class Kutu
{
    public const double Ust = 14, SakliEn = 20, SakliBoy = 76, Ara = 8;
    /// <summary>Gövde yan kenara bu kadar, üst veya alt kenara bir sonraki kadar yaklaşınca yapışır.</summary>
    private const double YanPay = 24, DikeyPay = 48, ItmePayi = 6;
    /// <summary>Yan panel, kenarın ortasındaki bu orana imleç gelince açılır; saklı uç oraya konmaz.</summary>
    private const double PanelOrani = 0.2, PanelPayi = 12;
    private const double KenetPayi = 18, AdaKosePayi = 110, AdaKenarPayi = 60;
    /// <summary>Saniyede bu hızın üstünde bırakılan kutu fırlatılmış sayılır ve bu kadar süre daha kayar.</summary>
    private const double FirlatmaHizi = 1300, KaymaSuresi = 0.22;
    private static readonly double[] Oranlar = [0.85, 1, 1.3];

    public static double Oran(int boy) => Oranlar[Math.Clamp(boy, 0, Oranlar.Length - 1)];
    public static int BoySec(int boy, int yon) => Math.Clamp(boy + yon, 0, Oranlar.Length - 1);

    public static bool Koseli(KutuBicimi b) => b is KutuBicimi.SolUst or KutuBicimi.SagUst or KutuBicimi.SolAlt or KutuBicimi.SagAlt;
    public static bool Kenarli(KutuBicimi b) => b is KutuBicimi.SolKenar or KutuBicimi.SagKenar;
    public static bool Sakli(KutuBicimi b) => b is KutuBicimi.SolSakli or KutuBicimi.SagSakli;
    public static bool Solda(KutuBicimi b) => b is KutuBicimi.SolUst or KutuBicimi.SolAlt or KutuBicimi.SolKenar or KutuBicimi.SolSakli;
    public static bool Altta(KutuBicimi b) => b is KutuBicimi.SolAlt or KutuBicimi.SagAlt;

    /// <summary>Saklıyken tıklanınca dönülen biçim.</summary>
    public static KutuBicimi Ac(KutuBicimi b) => b == KutuBicimi.SolSakli ? KutuBicimi.SolKenar : b == KutuBicimi.SagSakli ? KutuBicimi.SagKenar : b;

    /// <summary>Sürüklenen gövde ve imleç neredeyse bırakılınca hangi biçime geçeceği.</summary>
    /// <param name="g">Gövdenin ekrana sığdırılmadan önceki yeri.</param>
    public static KutuBicimi Sec(Cerceve g, double imlecX, double en, double boy)
    {
        var (solaYakin, sagaYakin) = (g.X <= YanPay, g.Sag >= en - YanPay);
        if (!solaYakin && !sagaYakin) return KutuBicimi.Serbest;
        // Dar ekranda ikisine birden değerse imlecin yarısı kazanır.
        var sol = solaYakin && (!sagaYakin || imlecX < en / 2);
        if (g.Y <= DikeyPay) return sol ? KutuBicimi.SolUst : KutuBicimi.SagUst;
        if (g.Alt >= boy - DikeyPay) return sol ? KutuBicimi.SolAlt : KutuBicimi.SagAlt;
        if (sol ? imlecX <= ItmePayi : imlecX >= en - 1 - ItmePayi) return sol ? KutuBicimi.SolSakli : KutuBicimi.SagSakli;
        return sol ? KutuBicimi.SolKenar : KutuBicimi.SagKenar;
    }

    /// <summary>Taşınan ada, imleç bir köşeye veya yan kenara yaklaşınca o biçimi alır. Ada geniş olduğundan gövdesine değil imlece bakılır.</summary>
    public static KutuBicimi AdaSec(double x, double y, double en, double boy)
    {
        var (sol, yan, dikey) = (x < en / 2, Math.Min(x, en - x), Math.Min(y, boy - y));
        if (yan < AdaKosePayi && dikey < AdaKosePayi) return y < boy / 2 ? sol ? KutuBicimi.SolUst : KutuBicimi.SagUst : sol ? KutuBicimi.SolAlt : KutuBicimi.SagAlt;
        return yan >= AdaKenarPayi ? KutuBicimi.Serbest : sol ? KutuBicimi.SolKenar : KutuBicimi.SagKenar;
    }

    /// <summary>Yapışık biçimin yeri. <paramref name="orta"/> yalnızca kenarda ve saklıyken kullanılır, 0-1.</summary>
    /// <param name="w">Gövdenin eni; saklı uçta kullanılmaz.</param>
    public static Cerceve Yer(KutuBicimi b, double w, double h, double orta, double en, double boy, KutuBoslugu bosluk)
    {
        var sol = Solda(b);
        if (Sakli(b)) return new(sol ? 0 : en - SakliEn, PaneldenKac(orta * boy, SakliBoy, boy), SakliEn, SakliBoy);
        var x = sol ? bosluk.Sol : en - w - bosluk.Sag;
        var alt = boy - h - (sol ? bosluk.SolAlt : bosluk.SagAlt);
        return b switch
        {
            KutuBicimi.SolUst or KutuBicimi.SagUst => new(x, Ust, w, h),
            KutuBicimi.SolAlt or KutuBicimi.SagAlt => new(x, alt, w, h),
            _ => new(x, Math.Clamp(orta * boy - h / 2, Ust, Math.Max(Ust, alt)), w, h),
        };
    }

    /// <summary>Yan panelin açıldığı yere değmeyen üst kenar.</summary>
    public static double PaneldenKac(double orta, double h, double boy)
    {
        var uzak = boy * PanelOrani + h / 2 + PanelPayi;
        if (Math.Abs(orta - boy / 2) < uzak) orta = boy / 2 + (orta < boy / 2 ? -uzak : uzak);
        return Math.Clamp(orta - h / 2, 0, Math.Max(0, boy - h));
    }

    /// <summary>Hızlı bırakılan kutunun kayıp oturacağı köşe. Yavaş bırakıldıysa null.</summary>
    /// <param name="hizX">Saniyedeki yol.</param>
    public static KutuBicimi? Firlat(Cerceve g, double hizX, double hizY, double en, double boy)
    {
        if (Math.Sqrt(hizX * hizX + hizY * hizY) < FirlatmaHizi) return null;
        var (sol, ust) = (g.OrtaX + hizX * KaymaSuresi < en / 2, g.OrtaY + hizY * KaymaSuresi < boy / 2);
        return (sol, ust) switch { (true, true) => KutuBicimi.SolUst, (false, true) => KutuBicimi.SagUst, (true, false) => KutuBicimi.SolAlt, _ => KutuBicimi.SagAlt };
    }

    /// <summary>Aynı köşeye veya kenara yapışan kutular üst üste binmez; sonraki yanına dizilir.</summary>
    /// <param name="yukari">Alt köşelerde dizi yukarı doğru büyür.</param>
    public static Cerceve Ayir(Cerceve g, IReadOnlyList<Cerceve> dolu, double en, double boy, bool yukari)
    {
        var ilk = g;
        var solda = g.OrtaX < en / 2;
        for (var i = 0; i < 24; i++)
        {
            if (dolu.Where(d => d.Keser(g, Ara - 0.5)).Cast<Cerceve?>().FirstOrDefault() is not { } d) return g;
            var y = yukari ? d.Y - Ara - g.Boy : d.Alt + Ara;
            // Sütun dolunca ekranın içine doğru yeni sütun açılır.
            g = y >= 0 && y + g.Boy <= boy ? g with { Y = y } : g with { X = solda ? d.Sag + Ara : d.X - Ara - g.En, Y = ilk.Y };
            if (g.X < 0 || g.Sag > en) return ilk;
        }
        return ilk;
    }

    /// <summary>Başka bir serbest kutunun yanına yaklaşan kutuyu onun yanına oturtur.</summary>
    public static (Cerceve Yer, string Kimlik)? Kenetle(Cerceve g, IEnumerable<(string Kimlik, Cerceve Yer)> otekiler)
    {
        (Cerceve, string)? en = null;
        var enYakin = double.MaxValue;
        foreach (var (kimlik, o) in otekiler)
        {
            var yatayda = g.X < o.Sag + KenetPayi && g.Sag > o.X - KenetPayi;
            var dikeyde = g.Y < o.Alt + KenetPayi && g.Alt > o.Y - KenetPayi;
            if (dikeyde) { Dene(g with { X = o.Sag + Ara, Y = Hizala(g.Y, g.Boy, o.Y, o.Boy) }); Dene(g with { X = o.X - Ara - g.En, Y = Hizala(g.Y, g.Boy, o.Y, o.Boy) }); }
            if (yatayda) { Dene(g with { Y = o.Alt + Ara, X = Hizala(g.X, g.En, o.X, o.En) }); Dene(g with { Y = o.Y - Ara - g.Boy, X = Hizala(g.X, g.En, o.X, o.En) }); }

            void Dene(Cerceve y)
            {
                var (dx, dy) = (Math.Abs(y.X - g.X), Math.Abs(y.Y - g.Y));
                if (dx > KenetPayi || dy > KenetPayi || dx + dy >= enYakin) return;
                (enYakin, en) = (dx + dy, (y, kimlik));
            }
        }
        return en;

        // Başı, ortası veya sonu yakınsa aynı hizaya gelir; değilse olduğu yerde kalır.
        static double Hizala(double a, double boy, double b, double otekiBoy)
        {
            var aday = ((double[])[b, b + (otekiBoy - boy) / 2, b + otekiBoy - boy]).MinBy(x => Math.Abs(x - a));
            return Math.Abs(aday - a) <= KenetPayi ? aday : a;
        }
    }

    /// <summary>Birlikte taşınan kutulardan hiçbiri ekrandan çıkmasın diye kırpılan kayma.</summary>
    public static (double X, double Y) GrupSiniri(IReadOnlyList<Cerceve> kutular, double dx, double dy, Cerceve sinir) =>
        (Kirp(dx, sinir.X - kutular.Min(k => k.X), sinir.Sag - kutular.Max(k => k.Sag)), Kirp(dy, sinir.Y - kutular.Min(k => k.Y), sinir.Alt - kutular.Max(k => k.Alt)));

    private static double Kirp(double d, double enAz, double enCok) => enAz > enCok ? enAz : Math.Clamp(d, enAz, enCok);

    /// <summary>Boyu değişen kutunun kenetli komşusu, arası aynı kalacak kadar itilir.</summary>
    public static Cerceve Itele(Cerceve eski, Cerceve yeni, Cerceve komsu) =>
        komsu.X >= eski.Sag ? komsu with { X = komsu.X + yeni.Sag - eski.Sag }
        : komsu.Sag <= eski.X ? komsu with { X = komsu.X + yeni.X - eski.X }
        : komsu.Y >= eski.Alt ? komsu with { Y = komsu.Y + yeni.Alt - eski.Alt }
        : komsu with { Y = komsu.Y + yeni.Y - eski.Y };
}
