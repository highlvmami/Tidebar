#if DENEME_KOPYASI
using System.IO;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;

namespace Tidebar.App;

/// <summary>Yalnızca deneme kopyasında: veri klasöründeki komut.txt dosyasına yazılan komutu çalıştırır. Yayımlanan pakette bu kod yoktur.</summary>
internal static class DenemeKomutlari
{
    private static readonly List<double> s_kare = [];

    public static void Baslat(Baglam b)
    {
        Render.AnimasyonMotoru.KareCizildi += s_kare.Add;
        var dosya = Path.Combine(Path.GetDirectoryName(Yollar.Varsayilan.NotDefteri)!, "komut.txt");
        var z = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        z.Tick += (_, _) =>
        {
            if (!File.Exists(dosya)) return;
            try { var k = File.ReadAllText(dosya).Trim(); File.Delete(dosya); if (k == "yazilim") { System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly; return; } if (k == "kare") { if (s_kare.Count > 0) { s_kare.Sort(); File.WriteAllText(dosya + ".kare", $"{s_kare.Count} kare, orta {s_kare[s_kare.Count / 2]:0.0} ms, yuzde95 {s_kare[s_kare.Count * 95 / 100]:0.0} ms, en uzun {s_kare[^1]:0.0} ms"); } s_kare.Clear(); return; } if (k == "yigin") { GC.Collect(2, GCCollectionMode.Aggressive, true, true); Native.SurecBellegi.YiginlariKucult(); return; } if (k == "bellek") { Bellek(dosya); return; } if (!b.KomutCalistir(k)) File.WriteAllText(dosya + ".yok", k); }
            catch (IOException) { }
        };
        z.Start();
    }

    private static void Bellek(string dosya)
    {
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        GC.WaitForPendingFinalizers();
        var g = GC.GetGCMemoryInfo();
        File.WriteAllText(dosya + ".bellek", $"canli {GC.GetTotalMemory(true) >> 20} ayrilan {g.TotalCommittedBytes >> 20} derleme {AppDomain.CurrentDomain.GetAssemblies().Length}");
    }
}
#endif
