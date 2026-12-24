using System.Text.RegularExpressions;

namespace Tidebar.Core;

/// <summary>Yan yana açılan iki uygulama. Oran, soldakinin ekrandaki payıdır.</summary>
public sealed record PencereCifti(string Ad, string SolYol, string SagYol, double Oran);

public sealed class MasaustuKaydi
{
    public string Ad { get; set; } = "";
    /// <summary>"#RRGGBB" veya boş.</summary>
    public string Renk { get; set; } = "";
}

public static partial class PencereIsleri
{
    public const double EnAz = 0.25, EnCok = 0.75;

    [GeneratedRegex(@"%\s?(\d{1,3})(?!\d)|(?<!\d)(\d{1,3})\s?%")]
    private static partial Regex Yuzde();

    /// <summary>"%45 tamamlandı" veya "45% Extracting" gibi başlıktaki yüzde.</summary>
    public static int? YuzdeOku(string baslik) =>
        Yuzde().Match(baslik) is { Success: true } m && int.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value) is <= 100 and var y ? y : null;

    /// <summary>İki pencerenin yerinden soldakinin payı. Üst üste duruyorlarsa yarı yarıya.</summary>
    public static double Oran(int aSol, int aSag, int bSol, int bSag)
    {
        if (aSag > bSol + (bSag - bSol) / 3) return 0.5;
        double a = aSag - aSol, b = bSag - bSol;
        return a <= 0 || b <= 0 ? 0.5 : Math.Clamp(Math.Round(a / (a + b), 2), EnAz, EnCok);
    }

    /// <summary>Canlı pencere seçicide kutuları en büyük gösteren sütun sayısı.</summary>
    public static int Sutun(int sayi, double en, double boy, double oran = 1.6)
    {
        var (secilen, enIyi) = (1, 0.0);
        for (var s = 1; s <= sayi; s++)
        {
            var satir = (sayi + s - 1) / s;
            var g = Math.Min(en / s, boy / satir * oran);
            if (g > enIyi) (secilen, enIyi) = (s, g);
        }
        return secilen;
    }
}
