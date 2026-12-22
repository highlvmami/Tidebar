namespace Tidebar.Core;

public sealed class Cisim(double x, double y, double r)
{
    public double X { get; set; } = x;
    public double Y { get; set; } = y;
    public double R { get; } = r;
    public double Vx { get; set; }
    public double Vy { get; set; }
    public double Aci { get; set; }
    /// <summary>Elle tutulan cisim yer çekiminden etkilenmez ama diğerlerini iter.</summary>
    public bool Tutuluyor { get; set; }
    internal double Ox, Oy;
    internal bool Dokundu;
}

/// <summary>Düşen, seken ve birbirini iten yuvarlak cisimler. Hareket bitince durur.</summary>
public sealed class YerCekimi(double en, double boy)
{
    private const double G = 2400, Sekme = 0.42, Surtunme = 0.97, SekmeHizi = 150, Adim = 1.0 / 120, DurgunHiz = 45, DurgunSure = 0.6;
    private double _kalan, _durgun;

    public List<Cisim> Cisimler { get; } = [];

    public void Uyandir() => _durgun = 0;

    /// <returns>Hareket sürüyorsa true.</returns>
    public bool Ilerle(double sn)
    {
        _kalan = Math.Min(_kalan + sn, 0.1);
        for (; _kalan >= Adim; _kalan -= Adim) Hesapla();
        var hizli = Cisimler.Exists(c => c.Tutuluyor || Math.Abs(c.Vx) + Math.Abs(c.Vy) > DurgunHiz);
        _durgun = hizli ? 0 : _durgun + sn;
        return _durgun < DurgunSure;
    }

    /// <summary>Önce yerler düzeltilir, hız bu düzeltmeden bulunur. Böylece yığın titremeden durur.</summary>
    private void Hesapla()
    {
        foreach (var c in Cisimler)
        {
            (c.Ox, c.Oy, c.Dokundu) = (c.X, c.Y, false);
            if (c.Tutuluyor) continue;
            c.Vy += G * Adim;
            c.X += c.Vx * Adim;
            c.Y += c.Vy * Adim;
        }
        for (var t = 0; t < 5; t++)
        {
            for (var i = 0; i < Cisimler.Count; i++) for (var j = i + 1; j < Cisimler.Count; j++) Ayir(Cisimler[i], Cisimler[j]);
            foreach (var c in Cisimler)
            {
                var (x, y) = (Math.Clamp(c.X, c.R, en - c.R), Math.Clamp(c.Y, c.R, boy - c.R));
                c.Dokundu |= x != c.X || y != c.Y;
                (c.X, c.Y) = (x, y);
            }
        }
        foreach (var c in Cisimler)
        {
            if (c.Tutuluyor) continue;
            var (vx, vy) = (c.Vx, c.Vy);
            (c.Vx, c.Vy) = ((c.X - c.Ox) / Adim, (c.Y - c.Oy) / Adim);
            // Hızlı çarpan duvardan ve yerden seker.
            if (c.Y >= boy - c.R && vy > SekmeHizi) c.Vy = -vy * Sekme;
            if (c.X <= c.R && vx < -SekmeHizi || c.X >= en - c.R && vx > SekmeHizi) c.Vx = -vx * Sekme;
            if (!c.Dokundu) continue;
            (c.Vx, c.Vy) = (c.Vx * Surtunme, c.Vy > 0 ? c.Vy * Surtunme : c.Vy);
            c.Aci += c.Vx * Adim / c.R * 57.3;
        }
    }

    private static void Ayir(Cisim a, Cisim b)
    {
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        var (d2, r) = (dx * dx + dy * dy, a.R + b.R);
        if (d2 >= r * r) return;
        a.Dokundu = b.Dokundu = true;
        var d = Math.Sqrt(d2);
        // Üst üste konan iki cisim ayrılacak bir yön bulsun.
        var (nx, ny) = d < 0.01 ? (0.6, -0.8) : (dx / d, dy / d);
        var (pa, pb) = a.Tutuluyor ? (0.0, 1.0) : b.Tutuluyor ? (1.0, 0.0) : (0.5, 0.5);
        // Kalan küçük çakışma yavaşça açılır, cisimler fırlamaz.
        var ic = Math.Min(r - d, 6);
        a.X -= nx * ic * pa; a.Y -= ny * ic * pa;
        b.X += nx * ic * pb; b.Y += ny * ic * pb;
    }
}
