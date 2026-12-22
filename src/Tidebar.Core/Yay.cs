namespace Tidebar.Core;

/// <summary>
/// Sönümlü yay. Küçük sabit adımlarla ilerler, bu yüzden 60, 120 ve 144 Hz ekranda aynı sürede aynı yere varır.
/// </summary>
public sealed class Yay(double deger, double sertlik = 320, double sonum = 30, double esik = 0.05)
{
    private const double Adim = 1.0 / 480;
    private double _kalan;

    public double Deger { get; private set; } = deger;
    public double Hedef { get; set; } = deger;
    public double Hiz { get; private set; }
    public double Sertlik { get; set; } = sertlik;
    public double Sonum { get; set; } = sonum;

    public bool Durdu => Deger == Hedef && Hiz == 0;

    /// <summary>Hedefe animasyonsuz geçer.</summary>
    public void Atla(double hedef)
    {
        Deger = Hedef = hedef;
        Hiz = _kalan = 0;
    }

    /// <summary>Hedefi değiştirmeden iter; yay salınıp yerine döner.</summary>
    public void Durt(double hiz) => Hiz += hiz;

    public void Ilerle(double saniye)
    {
        if (Durdu) return;
        // Uzun bir takılmadan sonra zıplamasın.
        _kalan += Math.Min(saniye, 0.1);
        for (; _kalan >= Adim; _kalan -= Adim)
        {
            Hiz += ((Hedef - Deger) * Sertlik - Hiz * Sonum) * Adim;
            Deger += Hiz * Adim;
        }
        if (Math.Abs(Hedef - Deger) < esik && Math.Abs(Hiz) < esik * 10) Atla(Hedef);
    }
}
