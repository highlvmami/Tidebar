namespace Tidebar.Core;

public enum Yogunluk { Sikisik, Normal, Ferah }

/// <summary>Bütün pencerelerin ortak yazı, köşe ve boşluk basamakları. Ara değer yoktur; istenen boyut en yakın basamağa oturur.</summary>
public static class Olcek
{
    public static readonly IReadOnlyList<(string Ad, double Boyut)> Yazilar =
        [("YaziKucuk", 12), ("YaziNormal", 13), ("YaziOrta", 15), ("YaziBaslik", 20), ("YaziBuyuk", 28), ("YaziDev", 40)];

    public static readonly IReadOnlyList<(string Ad, double Kose)> Koseler =
        [("KoseHapKucuk", 3), ("KoseKucuk", 6), ("KoseOrta", 10), ("KoseBuyuk", 14), ("KoseHap", 16)];

    /// <summary>Boşluklar dördün katıdır.</summary>
    public const double Bosluk = 4;

    public const double EnAzYazi = 0.9, EnCokYazi = 1.4;

    public static double YaziCarpani(double istenen) => double.IsFinite(istenen) ? Math.Clamp(istenen, EnAzYazi, EnCokYazi) : 1;

    /// <returns>En büyük basamağı çok aşan boyutlar (bekleme ekranının saati gibi) için null.</returns>
    public static string? YaziAdi(double boyut) => boyut > 60 ? null : Yazilar.MinBy(y => Math.Abs(y.Boyut - boyut)).Ad;

    public static double BoslukCarpani(Yogunluk y) => y switch { Yogunluk.Sikisik => 0.65, Yogunluk.Ferah => 1.4, _ => 1 };
}
