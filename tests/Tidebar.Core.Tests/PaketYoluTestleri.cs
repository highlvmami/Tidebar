using Tidebar.Core;
using Tidebar.Core.Ayar;
using Xunit;

namespace Tidebar.Core.Tests;

public sealed class PaketYoluTestleri
{
    private const string Aile = "Claude_pzs8sxrjxfjjc", Yeni = "Claude_20.10192.1.0_x64__pzs8sxrjxfjjc";
    private const string Eski = @"C:\Program Files\WindowsApps\Claude_20.3155.1.0_x64__pzs8sxrjxfjjc\app\claude.exe";
    private static readonly Dictionary<string, string> Kurulu = new(StringComparer.OrdinalIgnoreCase) { [Aile] = Yeni };

    [Fact]
    public void Guncellenen_uygulamanin_yolu_yeni_surume_gecer() =>
        Assert.Equal($@"C:\Program Files\WindowsApps\{Yeni}\app\claude.exe", PaketYolu.Yenile(Eski, Kurulu));

    [Theory]
    [InlineData(@"C:\WINDOWS\explorer.exe")]
    [InlineData(@"shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude")]
    [InlineData(@"C:\Program Files\WindowsApps\Baska_1.0.0.0_x64__abcdefghjkmnp\a.exe")]
    public void Digerleri_degismez(string yol) => Assert.Equal(yol, PaketYolu.Yenile(yol, Kurulu));

    [Fact]
    public void Ayar_dosyasinin_metninde_calisir()
    {
        var yol = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "ayarlar.json");
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
        try
        {
            var d = new AyarDeposu(yol);
            d.Degistir(a => a.DockSabitleri = [new("Gezgin", @"C:\WINDOWS\explorer.exe"), new("Claude", Eski)]);
            Assert.Equal([Aile], PaketYolu.Aileler(d.DisaAktar()));
            Assert.True(d.IceAktar(PaketYolu.Yenile(d.DisaAktar(), Kurulu)));
            Assert.Equal([@"C:\WINDOWS\explorer.exe", $@"C:\Program Files\WindowsApps\{Yeni}\app\claude.exe"], d.Simdiki.DockSabitleri!.Select(s => s.Yol));
        }
        finally { Directory.Delete(Path.GetDirectoryName(yol)!, recursive: true); }
    }
}
