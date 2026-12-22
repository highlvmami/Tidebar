namespace Tidebar.Core;

/// <summary>Rozetler, seri ve oyun rekorları.</summary>
public sealed class EglenceVerisi
{
    public Dictionary<string, DateOnly> Rozetler { get; set; } = [];
    public Dictionary<string, int> Sayaclar { get; set; } = [];
    public int Seri { get; set; }
    public int EnUzunSeri { get; set; }
    public DateOnly? SonGun { get; set; }
    /// <summary>Adanın en son ne zaman açıldığı.</summary>
    public DateTime? SonIlgi { get; set; }
    public int YilanRekoru { get; set; }
    public int Rekor2048 { get; set; }
    /// <summary>İzin verilen eklentiler: klasör adı ve izin verildiği andaki içeriğin özeti.</summary>
    public Dictionary<string, string> Eklentiler { get; set; } = [];
}

/// <param name="Olay">Sayılan olay. "seri" gün serisidir.</param>
public sealed record Rozet(string Kimlik, string Ad, string Aciklama, string Simge, string Olay, int Esik);

public static class Rozetler
{
    public static IReadOnlyList<Rozet> Hepsi { get; } =
    [
        new("ilk", "İlk dalga", "Tidebar'ı ilk kez çalıştır", "\uE734", "seri", 1),
        new("seri3", "Alıştın", "Üç gün üst üste kullan", "\uE735", "seri", 3),
        new("seri7", "Haftalık", "Yedi gün üst üste kullan", "\uE735", "seri", 7),
        new("seri30", "Demirbaş", "Otuz gün üst üste kullan", "\uE735", "seri", 30),
        new("pom1", "İlk domates", "Bir pomodoro bitir", "\uE916", "pomodoro", 1),
        new("pom25", "Domates tarlası", "Yirmi beş pomodoro bitir", "\uE916", "pomodoro", 25),
        new("alis10", "Düzenli", "Alışkanlıklarını on kez işaretle", "\uE73E", "aliskanlik", 10),
        new("odak", "Tünel", "Odak modunu aç", "\uE7B3", "odak", 1),
        new("tema", "Terzi", "Kendi temanı kaydet", "\uE790", "tema", 1),
        new("duzen", "Derli toplu", "İndirilenler klasörünü düzenle", "\uE8B7", "duzen", 1),
        new("yilan20", "Uzun hikâye", "Yılanda yirmi puan yap", "\uE7FC", "yilan20", 1),
        new("oyun2048", "İki bin kırk sekiz", "2048 karesine ulaş", "\uE7FC", "kare2048", 1),
        new("baykus", "Baykuş", "Gece üçte bilgisayar başında ol", "\uE708", "gece", 1),
        new("yercekimi", "Newton", "Masaüstündeki ikonları düşür", "\uE74B", "yercekimi", 1),
        new("cay", "Demli", "Gizli bir söz bul", "\uEC32", "surpriz", 1),
        new("konami", "Eski toprak", "Gizli tuş sırasını bul", "\uE7FC", "konami", 1),
    ];

    /// <summary>Gizli rozetin nasıl kazanıldığı, kazanılana kadar söylenmez.</summary>
    public static bool Gizli(Rozet r) => r.Kimlik is "cay" or "konami" or "baykus";

    /// <summary>Olayı sayar ve yeni kazanılan rozetleri verir.</summary>
    public static IReadOnlyList<Rozet> Say(EglenceVerisi v, string olay, DateOnly gun)
    {
        if (!Hepsi.Any(r => r.Olay == olay)) return [];
        v.Sayaclar[olay] = v.Sayaclar.GetValueOrDefault(olay) + 1;
        return Bak(v, olay, v.Sayaclar[olay], gun);
    }

    /// <summary>Günde bir kez seriyi uzatır, gün atlandıysa baştan başlatır.</summary>
    public static IReadOnlyList<Rozet> GunBildir(EglenceVerisi v, DateOnly gun)
    {
        if (v.SonGun is { } s && s >= gun) return [];
        v.Seri = v.SonGun == gun.AddDays(-1) ? v.Seri + 1 : 1;
        (v.SonGun, v.EnUzunSeri) = (gun, Math.Max(v.EnUzunSeri, v.Seri));
        return Bak(v, "seri", v.Seri, gun);
    }

    private static List<Rozet> Bak(EglenceVerisi v, string olay, int sayi, DateOnly gun)
    {
        var yeni = Hepsi.Where(r => r.Olay == olay && sayi >= r.Esik && !v.Rozetler.ContainsKey(r.Kimlik)).ToList();
        foreach (var r in yeni) v.Rozetler[r.Kimlik] = gun;
        return yeni;
    }
}

public enum Ruh { Sakin, Uykulu, Panik }

public static class RuhHali
{
    public const double PanikYuzdesi = 90;
    public static readonly TimeSpan KusmeSuresi = TimeSpan.FromDays(3);

    public static Ruh Sec(int saat, IReadOnlyCollection<double> sonIslemci) =>
        sonIslemci.Count >= 3 && sonIslemci.All(c => c >= PanikYuzdesi) ? Ruh.Panik : saat is >= 2 and < 6 ? Ruh.Uykulu : Ruh.Sakin;

    public static bool Kustu(DateTime? sonIlgi, DateTime simdi) => sonIlgi is { } s && simdi - s > KusmeSuresi;
}

/// <summary>Yukarı yukarı aşağı aşağı sol sağ sol sağ B A.</summary>
public sealed class KonamiKodu
{
    private static readonly string[] Sira = ["Up", "Up", "Down", "Down", "Left", "Right", "Left", "Right", "B", "A"];
    private int _yer;

    public bool Bas(string tus)
    {
        // Fazladan basılan ilk yukarı sırayı bozmasın.
        if (tus == Sira[_yer]) _yer++;
        else if (!(_yer == 2 && tus == "Up")) _yer = tus == "Up" ? 1 : 0;
        if (_yer < Sira.Length) return false;
        _yer = 0;
        return true;
    }
}

/// <summary>Arama kutusuna yazılınca çıkan küçük sürprizler.</summary>
public static class Surpriz
{
    public static string? Bul(string metin, Random? r = null)
    {
        r ??= Random.Shared;
        return metin.Trim().ToLower(System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) switch
        {
            "çay" or "cay" => "Demliyorum, beş dakikaya hazır",
            "sa" or "selamünaleyküm" => "Aleykümselam",
            "selam" or "merhaba" => "Selam, bugün ne yapıyoruz?",
            "42" => "Hayatın, evrenin ve her şeyin cevabı",
            "zar at" or "zar" => $"Zar: {r.Next(1, 7)} ve {r.Next(1, 7)}",
            "yazı tura" or "yazi tura" => r.Next(2) == 0 ? "Yazı" : "Tura",
            "nasılsın" or "naber" => "Dalgalıyım, sen?",
            "sıkıldım" => "Adadaki oyun sekmesinde yılan var",
            _ => null,
        };
    }
}
