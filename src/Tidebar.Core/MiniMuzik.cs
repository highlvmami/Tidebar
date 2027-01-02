namespace Tidebar.Core;

/// <summary>Sabitlenen müziğin bulunduğu yere göre aldığı biçim.</summary>
public enum MuzikBicimi { Serbest, SolUst, SagUst, SolAlt, SagAlt, SolKenar, SagKenar, SolSakli, SagSakli }

/// <summary>Ekran ölçeğinden bağımsız dikdörtgen; sol üst köşe çalışma alanınınkidir.</summary>
public readonly record struct MiniYer(double X, double Y, double En, double Boy)
{
    public double Sag => X + En;
    public double Alt => Y + Boy;
}

/// <summary>Oynatıcının kenarlardan uzaklığı. Dock ve köşe düğmeleri altında kalmasın diye köşeye göre değişir.</summary>
public readonly record struct MiniBosluk(double Sol, double Sag, double SolAlt, double SagAlt);

/// <summary>Sabitlenen müziğin biçimleri, boyları ve yapışma yerleri.</summary>
public static class MiniMuzik
{
    public const double Ust = 14;
    /// <summary>Gövde yan kenara bu kadar, üst veya alt kenara bir sonraki kadar yaklaşınca yapışır.</summary>
    private const double YanPay = 24, DikeyPay = 48, ItmePayi = 6;
    /// <summary>Yan panel, kenarın ortasındaki bu orana imleç gelince açılır; saklı uç oraya konmaz.</summary>
    private const double PanelOrani = 0.2, PanelPayi = 12;
    private static readonly double[] Oranlar = [0.85, 1, 1.3];

    public static double Oran(int boy) => Oranlar[Math.Clamp(boy, 0, Oranlar.Length - 1)];
    public static int BoySec(int boy, int yon) => Math.Clamp(boy + yon, 0, Oranlar.Length - 1);

    public static bool Koseli(MuzikBicimi b) => b is MuzikBicimi.SolUst or MuzikBicimi.SagUst or MuzikBicimi.SolAlt or MuzikBicimi.SagAlt;
    public static bool Kenarli(MuzikBicimi b) => b is MuzikBicimi.SolKenar or MuzikBicimi.SagKenar;
    public static bool Sakli(MuzikBicimi b) => b is MuzikBicimi.SolSakli or MuzikBicimi.SagSakli;
    public static bool Solda(MuzikBicimi b) => b is MuzikBicimi.SolUst or MuzikBicimi.SolAlt or MuzikBicimi.SolKenar or MuzikBicimi.SolSakli;

    /// <summary>Saklıyken tıklanınca dönülen biçim.</summary>
    public static MuzikBicimi Ac(MuzikBicimi b) => b == MuzikBicimi.SolSakli ? MuzikBicimi.SolKenar : b == MuzikBicimi.SagSakli ? MuzikBicimi.SagKenar : b;

    /// <summary>Biçimin eni ve boyu. Saklı uç her boyda aynıdır.</summary>
    public static (double En, double Boy) Olcu(MuzikBicimi b, int boy)
    {
        if (Sakli(b)) return (20, 76);
        var (o, (en, y)) = (Oran(boy), Koseli(b) ? (160.0, 160.0) : Kenarli(b) ? (60.0, 198.0) : (336.0, 60.0));
        return (Math.Round(en * o), Math.Round(y * o));
    }

    /// <summary>Sürüklenen gövde ve imleç neredeyse bırakılınca hangi biçime geçeceği.</summary>
    /// <param name="g">Gövdenin ekrana sığdırılmadan önceki yeri.</param>
    public static MuzikBicimi Sec(MiniYer g, double imlecX, double en, double boy)
    {
        var (solaYakin, sagaYakin) = (g.X <= YanPay, g.Sag >= en - YanPay);
        if (!solaYakin && !sagaYakin) return MuzikBicimi.Serbest;
        // Dar ekranda ikisine birden değerse imlecin yarısı kazanır.
        var sol = solaYakin && (!sagaYakin || imlecX < en / 2);
        if (g.Y <= DikeyPay) return sol ? MuzikBicimi.SolUst : MuzikBicimi.SagUst;
        if (g.Alt >= boy - DikeyPay) return sol ? MuzikBicimi.SolAlt : MuzikBicimi.SagAlt;
        if (sol ? imlecX <= ItmePayi : imlecX >= en - 1 - ItmePayi) return sol ? MuzikBicimi.SolSakli : MuzikBicimi.SagSakli;
        return sol ? MuzikBicimi.SolKenar : MuzikBicimi.SagKenar;
    }

    /// <summary>Yapışık biçimin yeri. <paramref name="orta"/> yalnızca kenarda ve saklıyken kullanılır, 0-1.</summary>
    public static MiniYer Yer(MuzikBicimi b, int boyu, double orta, double en, double boy, MiniBosluk bosluk)
    {
        var (w, h) = Olcu(b, boyu);
        var sol = Solda(b);
        if (Sakli(b))
        {
            var (o, uzak) = (orta * boy, boy * PanelOrani + h / 2 + PanelPayi);
            if (Math.Abs(o - boy / 2) < uzak) o = boy / 2 + (o < boy / 2 ? -uzak : uzak);
            return new(sol ? 0 : en - w, Math.Clamp(o - h / 2, 0, Math.Max(0, boy - h)), w, h);
        }
        var x = sol ? bosluk.Sol : en - w - bosluk.Sag;
        var alt = boy - h - (sol ? bosluk.SolAlt : bosluk.SagAlt);
        return b switch
        {
            MuzikBicimi.SolUst or MuzikBicimi.SagUst => new(x, Ust, w, h),
            MuzikBicimi.SolAlt or MuzikBicimi.SagAlt => new(x, alt, w, h),
            _ => new(x, Math.Clamp(orta * boy - h / 2, Ust, Math.Max(Ust, alt)), w, h),
        };
    }
}
