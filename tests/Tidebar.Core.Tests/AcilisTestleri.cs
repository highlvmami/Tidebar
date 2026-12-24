using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class AcilisTestleri
{
    [Theory]
    [InlineData("\"C:\\Program Files\\A B\\a.exe\" --x", "C:\\Program Files\\A B\\a.exe", null)]
    [InlineData("C:\\Program Files\\A B\\a.exe -silent", "C:\\Program Files\\A B\\a.exe", null)]
    [InlineData("\"C:\\U\\Discord\\Update.exe\" --processStart Discord.exe", "C:\\U\\Discord\\Update.exe", "Discord.exe")]
    [InlineData("\"C:\\kapanmayan", "\"C:\\kapanmayan", null)]
    public void Komut_cozulur(string k, string yol, string? acilan) => Assert.Equal((yol, acilan), AcilisYuku.Coz(k));

    [Theory]
    [InlineData(@"C:\U\Discord\Update.exe", "Discord.exe", @"C:\U\Discord\app-1\Discord.exe", true)]
    [InlineData(@"C:\U\Discord\Update.exe", "Discord.exe", @"C:\U\Discord\app-1\baska.exe", false)]
    [InlineData(@"C:\Program Files\A\a.exe", null, @"C:\Program Files\A\alt\yardimci.exe", true)]
    [InlineData(@"C:\Program Files\a.exe", null, @"C:\Program Files\B\b.exe", false)]
    [InlineData(@"C:\Windows\System32\cmd.exe", null, @"C:\Windows\System32\svchost.exe", false)]
    [InlineData(@"C:\Program Files\A\a.exe", null, @"C:\Program Files\AB\b.exe", false)]
    public void Surec_kayda_ait(string yol, string? acilan, string surec, bool ait) => Assert.Equal(ait, AcilisYuku.Ait(yol, acilan, surec, @"C:\Windows"));

    [Fact]
    public void Duzeyler()
    {
        Assert.Equal(AcilisDuzeyi.Olculmedi, AcilisYuku.Duzey(null));
        Assert.Equal(AcilisDuzeyi.Dusuk, AcilisYuku.Duzey(new("a", 0.1, 0.1)));
        Assert.Equal(AcilisDuzeyi.Orta, AcilisYuku.Duzey(new("a", 0.5, 0)));
        Assert.Equal(AcilisDuzeyi.Yuksek, AcilisYuku.Duzey(new("a", 0, 3.5)));
    }
}
