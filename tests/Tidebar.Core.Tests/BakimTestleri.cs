using Tidebar.Core;
using Xunit;

namespace Tidebar.Core.Tests;

public sealed class BakimTestleri : IDisposable
{
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-bakim").FullName;
    private static readonly DateTime Simdi = new(2026, 12, 28, 12, 0, 0);
    public void Dispose() => Directory.Delete(_kok, true);

    private string Yaz(string yol, int boy, int gunOnce, byte dolgu = 1)
    {
        var y = Path.GetFullPath(Path.Combine(_kok, yol));
        Directory.CreateDirectory(Path.GetDirectoryName(y)!);
        File.WriteAllBytes(y, [.. Enumerable.Repeat(dolgu, boy)]);
        File.SetCreationTime(y, Simdi.AddDays(-gunOnce));
        File.SetLastWriteTime(y, Simdi.AddDays(-gunOnce));
        return y;
    }

    private void Eskit(string klasor, int gun) { var k = Path.Combine(_kok, klasor); Directory.SetCreationTime(k, Simdi.AddDays(-gun)); Directory.SetLastWriteTime(k, Simdi.AddDays(-gun)); }

    [Fact]
    public void Fark_ayni_adli_surecleri_toplar_ve_yeniden_kullanilan_numarayi_ayirir()
    {
        var sn = TimeSpan.TicksPerSecond;
        SurecOkumasi[] eski = [new(1, "a", 100 * sn, 1, 10), new(2, "b", 50 * sn, 1, 10)];
        SurecOkumasi[] yeni = [new(1, "a", 105 * sn, 1, 10), new(3, "A", 5 * sn, 2, 20), new(2, "b", 1 * sn, 9, 10)];
        var f = YukOlcumu.Fark(eski, yeni, TimeSpan.FromSeconds(10));
        Assert.Equal(["a", "b"], f.Select(u => u.Ad));
        Assert.Equal((1.0, 30L), (f[0].Cekirdek, f[0].Bellek));
        Assert.Equal(0.1, f[1].Cekirdek, 3);
    }

    [Fact]
    public void Dedektif_yalnizca_uzun_sureni_bir_kez_soyler()
    {
        var d = new KasmaDedektifi();
        UygulamaYuku[] yuk = [new("OneDrive", 0.95, 1), new("svchost", 3, 1)];
        UygulamaYuku? Bak(double dk, UygulamaYuku[]? y = null, string? onde = null, string[]? sessiz = null) => d.Bak(y ?? yuk, onde, sessiz ?? [], Simdi.AddMinutes(dk));
        Assert.Null(Bak(0));
        Assert.Null(Bak(3.5));
        Assert.Equal("OneDrive", Bak(4)?.Ad);
        Assert.Null(Bak(60));
        Assert.Equal("OneDrive", Bak(185)?.Ad);
        // Arada durursa süre baştan başlar.
        Assert.Null(Bak(400, []));
        Assert.Null(Bak(401));
        Assert.Null(Bak(404));
        Assert.Null(Bak(410, onde: "onedrive"));
        Assert.Null(Bak(411));
        Assert.Null(Bak(420, sessiz: ["onedrive"]));
        Assert.Equal("OneDrive", Bak(421)?.Ad);
    }

    [Fact]
    public void Gecicide_yalnizca_butunu_eski_olan_listelenir()
    {
        Yaz("temp/eski/a.tmp", 10, 20); Yaz("temp/karisik/a.tmp", 10, 20); Yaz("temp/karisik/b.tmp", 10, 1); Yaz("temp/yeni.tmp", 10, 2); Yaz("temp/eski.tmp", 5, 9);
        foreach (var k in (string[])["temp/eski", "temp/karisik"]) Eskit(k, 20);
        var l = new DiskTemizligi(Path.Combine(_kok, "temp"), null, [], Simdi).Tara();
        Assert.Equal(["eski", "eski.tmp"], l.Select(o => Path.GetFileName(o.Yol)).Order(StringComparer.Ordinal));
        Assert.All(l, o => Assert.True(DiskTemizligi.Silinebilir(o)));
        using (new FileStream(Path.Combine(_kok, "temp", "eski.tmp"), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.False(DiskTemizligi.Silinebilir(l.Single(o => o.Yol.EndsWith("eski.tmp", StringComparison.Ordinal))));
    }

    [Fact]
    public void Aynilarda_en_eski_kalir_ve_kopya_degisirse_silinmez()
    {
        const int mb = 1 << 20;
        var ilk = Yaz("belge/ilk.bin", mb, 30); var kopya = Yaz("belge/alt/kopya.bin", mb, 3); Yaz("belge/baska.bin", mb, 3, dolgu: 2);
        Yaz("belge/proje/x.bin", mb, 1); Directory.CreateDirectory(Path.Combine(_kok, "belge", "proje", ".git")); Yaz("belge/node_modules/x.bin", mb, 1);
        var o = Assert.Single(new DiskTemizligi(null, null, [Path.Combine(_kok, "belge")], Simdi).Tara());
        Assert.Equal((TemizlikTuru.Ayni, kopya, ilk), (o.Tur, o.Yol, o.Esi));
        Assert.True(DiskTemizligi.Silinebilir(o));
        File.Delete(ilk);
        Assert.False(DiskTemizligi.Silinebilir(o));
    }

    [Fact]
    public void Kalacak_kopya_baska_bolumde_de_listelenmez()
    {
        const int mb = 1 << 20;
        var ilk = Yaz("indirilen/kur.exe", mb, 90); Yaz("indirilen/kur (1).exe", mb, 60); var tek = Yaz("indirilen/eski.msi", 10, 60); Yaz("indirilen/yeni.exe", 10, 2);
        var k = Path.Combine(_kok, "indirilen");
        var l = new DiskTemizligi(null, k, [k], Simdi).Tara();
        Assert.DoesNotContain(l, o => o.Yol == ilk);
        Assert.Equal(tek, Assert.Single(l, o => o.Tur == TemizlikTuru.Kurulum).Yol);
        Assert.Equal(l.Count, l.DistinctBy(o => o.Yol).Count());
    }

    [Fact]
    public void Winget_tablosu_dilden_bagimsiz_okunur()
    {
        const string c = "\r   - \r   \\ \rAd            Kimlik         Sürüm         Kullanılabilir Kaynak\r\n" +
            "----------------------------------------------------------------\r\n" +
            "Git           Git.Git        2.55.0.5      2.56.1.2       winget\r\n" +
            "Zoom Workplac Zoom.Zoom.EXE  7.2.5 (51704) 7.3.0 (55624)  winget\r\n" +
            "Kesik Ad      Uzun.Kimli…    1.0           2.0            winget\r\n" +
            "3 yükseltme kullanılabilir.\r\n";
        Assert.Equal([new("Git", "Git.Git", "2.55.0.5", "2.56.1.2"), new("Zoom Workplac", "Zoom.Zoom.EXE", "7.2.5 (51704)", "7.3.0 (55624)")], WingetListesi.Oku(c));
        Assert.Empty(WingetListesi.Oku("Yüklü paket bulunamadı.\r\n"));
        Assert.False(WingetListesi.KimlikGecerli("--id"));
    }
}
