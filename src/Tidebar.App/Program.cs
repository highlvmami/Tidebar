using System.IO;
using Tidebar.Core;
using Tidebar.Core.Bekci;
using Tidebar.Native;
using Velopack;

namespace Tidebar.App;

internal static class Program
{
    private static readonly TimeSpan KapanmaBekleme = TimeSpan.FromSeconds(8);

    [STAThread]
    private static void Main()
    {
        // Kurulum ve kaldırma sırasında Velopack uygulamayı kısa süreliğine özel argümanlarla çalıştırır; o durumda buradan çıkılır.
        VelopackApp.Build()
            // Bekleyen güncellemeyi Velopack kendisi kurmasın: oyun denetimi ve geri dönüş hazırlığı Guncelleyici'de.
            .SetAutoApplyOnStartup(false)
            .OnBeforeUpdateFastCallback(_ => CalisaniKapat())
            .OnBeforeUninstallFastCallback(_ =>
            {
                CalisaniKapat();
                BaslangicKaydi.Acik = false;
                try { YapayZeka.PanelModeli.BagOlustur().Kaldir(); }
                catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
            })
            .Run();

        Dil.Kur(Dil.Secim(Yollar.Varsayilan.AyarDosyasi));
        Isinma.Baslat();
        var uygulama = new App();
        uygulama.InitializeComponent();
        uygulama.Run();
    }

    /// <summary>Çalışan Tidebar'ı düzgün kapatır ki görev çubuğu geri gelsin.</summary>
    private static void CalisaniKapat()
    {
        if (EventWaitHandle.TryOpenExisting(BekciProtokolu.KapanOlayi, out var olay))
        {
            using (olay) olay.Set();
            var son = DateTime.UtcNow + KapanmaBekleme;
            while (DateTime.UtcNow < son && (Var(BekciProtokolu.UygulamaKilidi) || Var(BekciProtokolu.BekciKilidi))) Thread.Sleep(100);
        }
        Native.Masaustu.GeriAl(Yollar.Varsayilan.GeciciDurum);
        if (File.Exists(Yollar.Varsayilan.GorevCubuguDurumu)) new GorevCubugu(Yollar.Varsayilan.GorevCubuguDurumu).GeriGetir();
    }

    private static bool Var(string kilit)
    {
        if (!Mutex.TryOpenExisting(kilit, out var m)) return false;
        m.Dispose();
        return true;
    }
}
