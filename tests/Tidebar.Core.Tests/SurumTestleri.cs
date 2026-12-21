using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace Tidebar.Core.Tests;

public class SurumTestleri
{
    [Fact]
    public void Uygulama_surumu_tek_kaynaktan_gelir()
    {
        var beklenen = XDocument.Load(Path.Combine(Kok(), "Directory.Build.props"))
            .Descendants("Version").Single().Value;

        Assert.Equal(beklenen, UygulamaBilgisi.Surum);
    }

    [Fact]
    public void Surum_semver_duzenindedir() =>
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$", UygulamaBilgisi.Surum);

    [Fact]
    public void Degisiklik_gunlugunde_yayimlanmadi_bolumu_vardir() =>
        Assert.Contains("## [Yayımlanmadı]", File.ReadAllText(Path.Combine(Kok(), "CHANGELOG.md")));

    private static string Kok([CallerFilePath] string dosya = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(dosya)!, "..", ".."));
}
