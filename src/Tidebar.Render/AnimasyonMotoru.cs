using System.Diagnostics;
using System.Windows.Media;

namespace Tidebar.Render;

/// <summary>
/// Ekranın kendi yenileme hızında çalışan tek animasyon döngüsü. Hareket eden bir şey yoksa tamamen durur.
/// </summary>
public static class AnimasyonMotoru
{
    private static readonly List<(Func<double, bool> Kare, string Sahip)> Isler = [];
    /// <summary>Kısa açılışlar bu süre boyunca kare sınırına takılmaz.</summary>
    private static readonly TimeSpan Serbest = TimeSpan.FromSeconds(1.5);
    private static TimeSpan s_onceki;
    private static long s_sonIs;
    private static bool s_calisiyor, s_karede;

    /// <summary>Uzun süren hareketlerde saniyedeki en fazla kare. Pilde ve düşük kaynak modunda düşürülür, 0 sınırsız demektir.</summary>
    public static int EnFazlaKare { get; set; }

    /// <summary>Hareketi azalt açıkken yaylar hedefe doğrudan gider.</summary>
    public static bool HareketAzalt { get; set; }

    /// <summary>Hareketlerin hızı, 1 normal.</summary>
    public static double Hiz { get; set; } = 1;

    public static bool Calisiyor => s_calisiyor;

    /// <summary>Her karede geçen süreyi milisaniye olarak bildirir.</summary>
    public static event Action<double>? KareCizildi;

    /// <summary>Bir modülün karede harcadığı süre: modül kimliği, milisaniye.</summary>
    public static event Action<string, double>? SureOlculdu;

    /// <summary>İşi döngüye ekler. İş, hareket bittiğinde false döndürür ve listeden çıkar.</summary>
    public static void Baslat(Func<double, bool> kare, string sahip)
    {
        if (!Isler.Exists(i => i.Kare == kare)) { Isler.Add((kare, sahip)); s_sonIs = Stopwatch.GetTimestamp(); }
        if (s_calisiyor) return;
        s_calisiyor = true;
        s_onceki = TimeSpan.Zero;
        CompositionTarget.Rendering += Kare;
    }

    private static void Kare(object? _, EventArgs e)
    {
        // Pencere taşımak bekleyen çizimi hemen yaptırabilir; o çizimin olayı bu karenin içine girer.
        if (s_karede) return;
        var simdi = ((RenderingEventArgs)e).RenderingTime;
        if (simdi == s_onceki) return; // WPF aynı kare için olayı birden çok kez gönderebiliyor.
        var gecen = s_onceki == TimeSpan.Zero ? 1.0 / 60 : (simdi - s_onceki).TotalSeconds;
        if (EnFazlaKare > 0 && Stopwatch.GetElapsedTime(s_sonIs) > Serbest && s_onceki != TimeSpan.Zero && gecen < 0.9 / EnFazlaKare) return;
        s_onceki = simdi;

        s_karede = true;
        try { Islet(gecen); }
        finally { s_karede = false; }
        KareCizildi?.Invoke(gecen * 1000);

        if (Isler.Count > 0) return;
        CompositionTarget.Rendering -= Kare;
        s_calisiyor = false;
    }

    private static void Islet(double gecen)
    {
        for (var i = Isler.Count - 1; i >= 0; i--)
        {
            var (kare, sahip) = Isler[i];
            var bas = Stopwatch.GetTimestamp();
            var surer = false;
            // Hata veren iş listeden çıkar, yoksa her karede yeniden patlar.
            try { surer = kare(gecen * Hiz); }
            finally { if (!surer) Isler.RemoveAt(i); }
            SureOlculdu?.Invoke(sahip, Stopwatch.GetElapsedTime(bas).TotalMilliseconds);
        }
    }
}
