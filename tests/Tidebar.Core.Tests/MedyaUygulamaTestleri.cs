using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class MedyaUygulamaTestleri
{
    private const string Spotify = "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify";

    [Theory]
    [InlineData(Spotify, @"C:\Program Files\WindowsApps\SpotifyAB.SpotifyMusic_1.2.3.0_x64__zpdnekdrzrea0\Spotify.exe", null, true)]
    [InlineData(Spotify, @"C:\Program Files\WindowsApps\Baska.Uygulama_1.2.3.0_x64__zpdnekdrzrea0\Spotify.exe", null, false)]
    [InlineData("Microsoft.ZuneMusic_8wekyb3d8bbwe!Microsoft.ZuneMusic", @"shell:AppsFolder\Microsoft.ZuneMusic_8wekyb3d8bbwe!Microsoft.ZuneMusic", null, true)]
    [InlineData("MSEdge", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", null, true)]
    [InlineData("OperaSoftware.OperaGXWebBrowser.1790509734", @"C:\Opera GX\opera.exe", null, true)]
    [InlineData("308046B0AF4A39CB", @"C:\Firefox\firefox.exe", "308046B0AF4A39CB", true)]
    [InlineData("308046B0AF4A39CB", @"C:\Firefox\firefox.exe", null, false)]
    [InlineData("Chrome", @"C:\x\baska.exe", "Chrome.UserData.Profile1", true)]
    [InlineData("vlc.exe", @"C:\VLC\VLC.exe", null, true)]
    [InlineData("vlc.exe", @"C:\VLC\vlc2.exe", null, false)]
    [InlineData("MSEdge", @"C:\x\notepad.exe", null, false)]
    [InlineData("", @"C:\x\notepad.exe", "", false)]
    public void Pencere_kimlikle_eslesir(string kimlik, string yol, string? pencere, bool beklenen) => Assert.Equal(beklenen, MedyaUygulama.Ayni(kimlik, yol, pencere));

    [Fact]
    public void Surec_penceresiz_bulunur()
    {
        string[] l = ["", "chrome", "Spotify", "msedge", "vlc", "opera"];
        Assert.Equal("Spotify", MedyaUygulama.Surec(Spotify, l));
        Assert.Equal("msedge", MedyaUygulama.Surec("MSEdge", l));
        Assert.Equal("vlc", MedyaUygulama.Surec("vlc.exe", l));
        Assert.Null(MedyaUygulama.Surec("308046B0AF4A39CB", l));
        Assert.Null(MedyaUygulama.Surec("foobar2000.exe", l));
    }

    [Fact]
    public void Atlama_videoda_ve_uzun_yayinda()
    {
        var uc = TimeSpan.FromMinutes(3);
        Assert.False(MedyaUygulama.Atlanir(false, 176, 176, uc));
        Assert.False(MedyaUygulama.Atlanir(false, 0, 0, uc));
        Assert.True(MedyaUygulama.Atlanir(true, 0, 0, uc));
        Assert.True(MedyaUygulama.Atlanir(false, 176, 99, uc));
        Assert.True(MedyaUygulama.Atlanir(false, 176, 176, TimeSpan.FromMinutes(50)));
    }
}
