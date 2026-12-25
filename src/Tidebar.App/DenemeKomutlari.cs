#if DENEME_KOPYASI
using System.IO;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;

namespace MS.Internal.Text.TextInterface { internal static class Deneme { public static void At() => throw new System.IO.FileNotFoundException(); } }

namespace Tidebar.App
{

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
            try { var k = File.ReadAllText(dosya).Trim(); File.Delete(dosya); if (k == "yazilim") { System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly; return; } if (k == "kare") { if (s_kare.Count > 0) { s_kare.Sort(); File.WriteAllText(dosya + ".kare", $"{s_kare.Count} kare, orta {s_kare[s_kare.Count / 2]:0.0} ms, yuzde95 {s_kare[s_kare.Count * 95 / 100]:0.0} ms, en uzun {s_kare[^1]:0.0} ms"); } s_kare.Clear(); return; } if (k == "yigin") { GC.Collect(2, GCCollectionMode.Aggressive, true, true); Native.SurecBellegi.YiginlariKucult(); return; } if (k == "profil") { Profil(dosya); return; } if (k == "bellek") { Bellek(dosya); return; } if (k.StartsWith("yazitipi")) { _ = YaziTipiDene(dosya, int.Parse(k[8..])); return; } if (!b.KomutCalistir(k)) File.WriteAllText(dosya + ".yok", k); }
            catch (IOException) { }
        };
        z.Start();
    }

    private static readonly Dictionary<string, (int Adet, double Ms, double Uzun)> s_is = [];
    private static readonly Stack<long> s_bas = [];

    /// <summary>Arayüz işlerinin süresini sahibine göre toplar.</summary>
    public static void ProfilBaslat(Dispatcher d)
    {
        var yontem = typeof(DispatcherOperation).GetField("_method", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var arg = typeof(DispatcherOperation).GetField("_args", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        d.Hooks.OperationStarted += (_, _) => s_bas.Push(System.Diagnostics.Stopwatch.GetTimestamp());
        d.Hooks.OperationCompleted += (_, e) =>
        {
            if (!s_bas.TryPop(out var b)) return;
            var ms = System.Diagnostics.Stopwatch.GetElapsedTime(b).TotalMilliseconds;
            var m = yontem?.GetValue(e.Operation) as Delegate;
            var ad = m is null ? "?" : $"{m.Method.DeclaringType?.FullName}.{m.Method.Name}";
            if ((m?.Target ?? arg?.GetValue(e.Operation)) is var h && (h as DispatcherTimer ?? arg?.GetValue(e.Operation) as DispatcherTimer) is { } t && typeof(DispatcherTimer).GetField("Tick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(t) is Delegate k)
                ad = $"tik {k.Method.DeclaringType?.FullName}.{k.Method.Name} {t.Interval.TotalMilliseconds}";
            var v = s_is.GetValueOrDefault(ad);
            s_is[ad] = (v.Adet + 1, v.Ms + ms, Math.Max(v.Uzun, ms));
        };
    }

    private static void Profil(string dosya)
    {
        File.WriteAllLines(dosya + ".profil", s_is.OrderByDescending(x => x.Value.Ms).Take(45).Select(x => $"{x.Value.Ms,8:0.0} ms {x.Value.Adet,5} kez enuzun {x.Value.Uzun,7:0.0}  {x.Key}"));
        s_is.Clear();
    }

    /// <summary>Windows'un yazı tipini veremediği anı taklit eder: ölçüm verilen sayıda hata verir, sonra düzelir.</summary>
    private static async Task YaziTipiDene(string dosya, int kez)
    {
        var y = new BozukYazi { Dosya = dosya + ".y", Content = "deneme yazısı" };
        new System.Windows.Window { Title = "yazi tipi denemesi", Width = 300, Height = 120, Content = y }.Show();
        await Task.Delay(500);
        y.Kez = kez;
        y.InvalidateMeasure();
    }

    private sealed class BozukYazi : System.Windows.Controls.ContentControl
    {
        public int Kez;
        public string Dosya = "";
        protected override System.Windows.Size MeasureOverride(System.Windows.Size s)
        {
            if (Kez-- > 0) MS.Internal.Text.TextInterface.Deneme.At();
            var o = base.MeasureOverride(s);
            File.AppendAllText(Dosya, $"ölçüldü {o.Height:0}\n");
            return o;
        }
    }

    private static void Bellek(string dosya)
    {
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        GC.WaitForPendingFinalizers();
        var g = GC.GetGCMemoryInfo();
        File.WriteAllText(dosya + ".bellek", $"canli {GC.GetTotalMemory(true) >> 20} ayrilan {g.TotalCommittedBytes >> 20} derleme {AppDomain.CurrentDomain.GetAssemblies().Length}");
    }
}
}
#endif
