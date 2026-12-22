using System.ComponentModel;
using System.Diagnostics;
using Tidebar.Core;
using Tidebar.Core.Bekci;
using Tidebar.Core.Guncelleme;
using Tidebar.Native;

namespace Tidebar.Bekci;

/// <summary>
/// Güncelleme sırasında, kurulum klasörünün dışındaki bir kopyadan çalışır. Yeni sürüm açılamazsa
/// saklanan eski paketi ve ayar yedeğini geri koyar.
/// </summary>
internal sealed class GuncellemeNobeti(string kurulum, Gunluk gunluk)
{
    private static readonly TimeSpan Aralik = TimeSpan.FromMilliseconds(250);
    private readonly Yollar _yollar = Yollar.Varsayilan;

    private string Uygulama => Path.Combine(kurulum, "current", "TidebarApp.exe");

    public void Calistir()
    {
        var mantik = new NobetMantigi();
        var sure = Stopwatch.StartNew();
        // Kuran sürüm daha kapanmadı; onu yeni sürüm sanma.
        while (Calisiyor() && sure.Elapsed < NobetMantigi.AcilisSuresi) Thread.Sleep(Aralik);
        sure.Restart();
        while (true)
        {
            Thread.Sleep(Aralik);
            switch (mantik.Bak(sure.Elapsed, Calisiyor(), !GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu).Suruyor))
            {
                case NobetKarari.Baslat: Baslat(); break;
                case NobetKarari.GeriDon: GeriDon(); return;
                case NobetKarari.Bitti: return;
            }
        }
    }

    private void GeriDon()
    {
        var kayit = GuncellemeKaydi.Oku(_yollar.GuncellemeDurumu);
        gunluk.Yaz($"{kayit.Yeni} açılamadı, {kayit.Eski} sürümüne dönülüyor.");
        foreach (var ad in (string[])["Tidebar.Bekci", "TidebarApp"]) KurulumdakileriKapat(ad);
        if (File.Exists(_yollar.GorevCubuguDurumu)) new GorevCubugu(_yollar.GorevCubuguDurumu).GeriGetir();

        var tamam = false;
        try
        {
            using var kur = Process.Start(new ProcessStartInfo(Path.Combine(kurulum, "Update.exe"),
                ["--silent", "apply", "--norestart", "--package", _yollar.OncekiPaket(kayit.Eski)]) { UseShellExecute = false });
            tamam = kur is not null && kur.WaitForExit(TimeSpan.FromMinutes(2)) && kur.ExitCode == 0;
        }
        catch (Win32Exception h) { gunluk.Yaz($"Eski sürüm kurulamadı: {h.Message}"); }

        if (tamam && File.Exists(_yollar.OncekiAyarlar)) File.Copy(_yollar.OncekiAyarlar, _yollar.AyarDosyasi, overwrite: true);
        kayit.Engelle(kayit.Yeni, tamam
            ? $"{kayit.Yeni} sürümü açılamadı, {kayit.Eski} sürümüne ve eski ayarlarına dönüldü."
            : $"{kayit.Yeni} sürümü açılamadı ve eski sürüme dönülemedi. Kurulum dosyasını yeniden çalıştır.");
        kayit.Kaydet(_yollar.GuncellemeDurumu);
        new CokmeSayaci(_yollar.CokmeDosyasi).Sifirla();
        gunluk.Yaz(kayit.Bildirim!);
        Baslat();
    }

    private void Baslat()
    {
        try { Process.Start(new ProcessStartInfo(Uygulama, "--baslangic") { UseShellExecute = false })?.Dispose(); }
        catch (Win32Exception h) { gunluk.Yaz($"Başlatılamadı: {h.Message}"); }
    }

    private void KurulumdakileriKapat(string ad)
    {
        foreach (var s in Process.GetProcessesByName(ad))
            using (s)
                try
                {
                    if (s.MainModule?.FileName.StartsWith(kurulum + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) != true) continue;
                    s.Kill();
                    s.WaitForExit(5000);
                }
                catch (Exception h) when (h is Win32Exception or InvalidOperationException) { }
    }

    private static bool Calisiyor()
    {
        if (!Mutex.TryOpenExisting(BekciProtokolu.UygulamaKilidi, out var kilit)) return false;
        kilit.Dispose();
        return true;
    }
}
