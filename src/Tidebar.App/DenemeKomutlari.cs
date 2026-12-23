#if DENEME_KOPYASI
using System.IO;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;

namespace Tidebar.App;

/// <summary>Yalnızca deneme kopyasında: veri klasöründeki komut.txt dosyasına yazılan komutu çalıştırır. Yayımlanan pakette bu kod yoktur.</summary>
internal static class DenemeKomutlari
{
    public static void Baslat(Baglam b)
    {
        var dosya = Path.Combine(Path.GetDirectoryName(Yollar.Varsayilan.NotDefteri)!, "komut.txt");
        var z = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        z.Tick += (_, _) =>
        {
            if (!File.Exists(dosya)) return;
            try { var k = File.ReadAllText(dosya).Trim(); File.Delete(dosya); if (!b.KomutCalistir(k)) File.WriteAllText(dosya + ".yok", k); }
            catch (IOException) { }
        };
        z.Start();
    }
}
#endif
