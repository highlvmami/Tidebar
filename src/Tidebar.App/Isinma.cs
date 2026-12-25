using Tidebar.App.DockAlani;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Native;

namespace Tidebar.App;

/// <summary>
/// Açılışta arayüz kurulurken ayarları okur, dock'un ikon ve adlarını hazırlar. Yetişmeyeni arayüz eskisi gibi kendisi alır,
/// yani burada hiçbir şeyin bitmesi beklenmez; yalnızca ayarlar beklenir.
/// </summary>
internal static class Isinma
{
    private static readonly TaskCompletionSource<AyarDeposu> s_ayarlar = new();

    public static AyarDeposu Ayarlar => s_ayarlar.Task.GetAwaiter().GetResult();

    public static void Baslat()
    {
        // Kabuk nesneleri tek iş parçacıklı daire (STA) ister.
        var t = new Thread(Calis) { IsBackground = true, Name = "Isinma" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    private static void Calis()
    {
        AyarDeposu depo;
        try { depo = new AyarDeposu(Yollar.Varsayilan.AyarDosyasi); }
        catch (Exception h) { s_ayarlar.SetException(h); return; }
        // Arayüz ayarları değiştirmeye başlamadan gereken her şey kopyalanır.
        var a = depo.Simdiki;
        List<string>? yollar = a.Moduller.GetValueOrDefault("dock", true) && a.DockSabitleri is { } s ? [.. s.Select(u => u.Yol), .. a.DockKlasorleri.SelectMany(k => k.Uygulamalar).Select(u => u.Yol)] : null;
        var oyunlar = Oyunlar.Liste([.. a.EkOyunlar]);
        s_ayarlar.SetResult(depo);
        if (yollar is null) return;
        try
        {
            using var l = new AcikPencereler(() => oyunlar, dinle: false);
            var acik = l.Listele().Select(p => p.Yol).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            foreach (var y in acik.Except(yollar, StringComparer.OrdinalIgnoreCase)) DockListesi.AdiHazirla(y);
            foreach (var y in yollar.Union(acik, StringComparer.OrdinalIgnoreCase)) if (!DockDuzeni.Ayrac(y)) IkonDeposu.Hazirla(y);
        }
        // Yalnızca ön hazırlık: olmazsa arayüz aynı işi kendisi yapar ve hatayı orada ele alır.
        catch (Exception h) when (h is System.Runtime.InteropServices.COMException or System.IO.IOException or UnauthorizedAccessException) { }
    }
}
