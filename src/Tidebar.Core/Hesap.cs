using System.Globalization;

namespace Tidebar.Core;

/// <summary>Hesap makinesi ve birim çevirici: "12,5*4", "(3+4)^2", "%18 * 250", "5 km mil", "98 F C".</summary>
public static class Hesap
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // Birim, türü ve türün temel birimine çarpanı.
    private static readonly Dictionary<string, (string Tur, double Carpan)> Birimler = new(StringComparer.Ordinal)
    {
        ["mm"] = ("uzunluk", 0.001), ["cm"] = ("uzunluk", 0.01), ["m"] = ("uzunluk", 1), ["km"] = ("uzunluk", 1000),
        ["inç"] = ("uzunluk", 0.0254), ["inch"] = ("uzunluk", 0.0254), ["ft"] = ("uzunluk", 0.3048), ["yd"] = ("uzunluk", 0.9144), ["mil"] = ("uzunluk", 1609.344),
        ["mg"] = ("kütle", 0.000001), ["g"] = ("kütle", 0.001), ["gr"] = ("kütle", 0.001), ["kg"] = ("kütle", 1), ["ton"] = ("kütle", 1000),
        ["lb"] = ("kütle", 0.45359237), ["oz"] = ("kütle", 0.028349523125),
        ["ml"] = ("hacim", 0.001), ["cl"] = ("hacim", 0.01), ["l"] = ("hacim", 1), ["lt"] = ("hacim", 1), ["m3"] = ("hacim", 1000),
        ["m2"] = ("alan", 1), ["dönüm"] = ("alan", 1000), ["hektar"] = ("alan", 10000), ["km2"] = ("alan", 1000000),
        ["sn"] = ("süre", 1), ["dk"] = ("süre", 60), ["sa"] = ("süre", 3600), ["saat"] = ("süre", 3600), ["gün"] = ("süre", 86400), ["hafta"] = ("süre", 604800),
        ["sec"] = ("süre", 1), ["min"] = ("süre", 60), ["h"] = ("süre", 3600), ["hour"] = ("süre", 3600), ["hours"] = ("süre", 3600), ["day"] = ("süre", 86400), ["days"] = ("süre", 86400), ["week"] = ("süre", 604800),
        ["mile"] = ("uzunluk", 1609.344), ["miles"] = ("uzunluk", 1609.344), ["hectare"] = ("alan", 10000), ["km/h"] = ("hız", 1 / 3.6), ["m/s"] = ("hız", 1),
        ["km/sa"] = ("hız", 1 / 3.6), ["m/sn"] = ("hız", 1), ["mph"] = ("hız", 0.44704), ["knot"] = ("hız", 1852 / 3600.0),
        ["b"] = ("veri", 1), ["kb"] = ("veri", 1024), ["mb"] = ("veri", 1048576), ["gb"] = ("veri", 1073741824), ["tb"] = ("veri", 1099511627776),
        ["c"] = ("sıcaklık", 0), ["f"] = ("sıcaklık", 0), ["k"] = ("sıcaklık", 0),
    };

    /// <returns>Yazı henüz anlamlı bir işlem değilse null.</returns>
    public static string? Coz(string metin)
    {
        metin = metin.Trim().TrimEnd('=').Trim();
        if (metin.Length is 0 or > 200) return null;
        var sonuc = BirimCevir(metin, out var birim) ?? Islem(metin);
        if (sonuc is not { } s || !double.IsFinite(s)) return null;
        return Yaz(s) + (birim is null ? "" : " " + birim);
    }

    private static string Yaz(double s)
    {
        if (s != 0 && Math.Abs(s) is >= 1e15 or < 1e-9) return s.ToString("0.######E+0", Dil.Kultur);
        // 0,1+0,2 gibi işlemlerdeki ikili kayan nokta artığı gösterilmez.
        var y = double.Parse(s.ToString("G12", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return y == 0 ? "0" : y.ToString(Dil.Ingilizce ? "0.##########" : "#,0.##########", Dil.Kultur);
    }

    private static double? BirimCevir(string metin, out string? birim)
    {
        birim = null;
        var p = metin.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (p.Count > 3) p.RemoveAll(x => x is "kaç" or "kac" or "=" or "to");
        if (p.Count < 3) return null;
        var hedef = Sade(p[^1]);
        var kaynak = Sade(p[^2]);
        if (!Birimler.TryGetValue(kaynak, out var a) || !Birimler.TryGetValue(hedef, out var b) || a.Tur != b.Tur) return null;
        if (Islem(string.Join(' ', p.Take(p.Count - 2))) is not { } sayi) return null;
        birim = a.Tur == "sıcaklık" ? (hedef == "k" ? "K" : "°" + hedef.ToUpperInvariant()) : p[^1];
        if (a.Tur != "sıcaklık") return sayi * a.Carpan / b.Carpan;
        var c = kaynak switch { "f" => (sayi - 32) / 1.8, "k" => sayi - 273.15, _ => sayi };
        return hedef switch { "f" => c * 1.8 + 32, "k" => c + 273.15, _ => c };
    }

    private static string Sade(string b) => b.Replace("°", "").Replace('²', '2').Replace('³', '3').ToLower(Tr);

    private static double? Islem(string metin)
    {
        var a = new Ayristirici(metin.Replace('×', '*').Replace('÷', '/').Replace(':', '/').Replace('−', '-'));
        return a.Coz();
    }

    /// <summary>Soldan sağa tek geçişte okuyan küçük ayrıştırıcı. Hatalı yazıda null döner.</summary>
    private sealed class Ayristirici(string m)
    {
        private int _i, _derinlik;
        private bool _hata;

        public double? Coz()
        {
            var s = Toplam();
            Bosluk();
            return _hata || _i != m.Length ? null : s;
        }

        private double Toplam()
        {
            var s = Carpim();
            while (!_hata)
            {
                if (Al('+')) s = Yuzdeli(s, Carpim(), 1);
                else if (Al('-')) s = Yuzdeli(s, Carpim(), -1);
                else break;
            }
            return s;
        }

        private bool _sonYuzde;

        // Hesap makinelerindeki gibi: 200 + %10 = 220.
        private double Yuzdeli(double sol, double sag, int isaret) => _sonYuzde ? sol + isaret * sol * sag : sol + isaret * sag;

        private double Carpim()
        {
            var s = Us();
            while (!_hata)
            {
                if (Al('*') || Al('x')) { s *= Us(); _sonYuzde = false; }
                else if (Al('/')) { s /= Us(); _sonYuzde = false; }
                else break;
            }
            return s;
        }

        private double Us()
        {
            if (Al('-')) return -Us();
            if (Al('+')) return Us();
            var s = Deger();
            if (!Al('^')) return s;
            var us = Us();
            _sonYuzde = false;
            return Math.Pow(s, us);
        }

        private double Deger()
        {
            _sonYuzde = false;
            // İç içe binlerce parantez yığını taşırmasın.
            if (++_derinlik > 60) { _hata = true; return 0; }
            var onYuzde = Al('%');
            double s;
            if (Al('('))
            {
                s = Toplam();
                if (!Al(')')) _hata = true;
                _sonYuzde = false;
            }
            else s = Sayi();
            if (onYuzde || Al('%')) { s /= 100; _sonYuzde = true; }
            _derinlik--;
            return s;
        }

        private double Sayi()
        {
            Bosluk();
            var bas = _i;
            while (_i < m.Length && (char.IsAsciiDigit(m[_i]) || m[_i] is ',' or '.')) _i++;
            var y = m[bas.._i];
            // Virgül ondalıktır. Virgülle birlikte veya birden çok kullanılan nokta binlik ayırıcıdır.
            if (y.Contains(',') || y.Count(c => c == '.') > 1) y = y.Replace(".", "").Replace(',', '.');
            if (double.TryParse(y, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var s)) return s;
            _hata = true;
            return 0;
        }

        private bool Al(char c)
        {
            Bosluk();
            if (_i >= m.Length || m[_i] != c) return false;
            _i++;
            return true;
        }

        private void Bosluk() { while (_i < m.Length && m[_i] == ' ') _i++; }
    }
}
