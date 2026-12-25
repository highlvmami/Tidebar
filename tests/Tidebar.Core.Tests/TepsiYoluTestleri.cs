using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class TepsiYoluTestleri
{
    private static readonly Guid Programlar = new("6D809377-6AF0-444B-8957-A3773F02200E");

    [Theory]
    [InlineData(@"{6D809377-6AF0-444B-8957-A3773F02200E}\Uyg\a.exe", @"C:\Program Files\Uyg\a.exe")]
    [InlineData(@"D:\Uyg\a.exe", @"D:\Uyg\a.exe")]
    [InlineData(@"{F38BF404-1D43-42F2-9305-67DE0B28FC23}\a.exe", null)]
    [InlineData("{bozuk", null)]
    [InlineData("a.exe", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Kayittaki_yol_cozulur(string? kayit, string? beklenen) =>
        Assert.Equal(beklenen, TepsiYolu.Coz(kayit, g => g == Programlar ? @"C:\Program Files" : null));

    [Theory]
    [InlineData(@"C:\WINDOWS\explorer.exe", false)]
    [InlineData(@"C:\Tidebar\current\TidebarApp.exe", false)]
    [InlineData(@"C:\WindowsApps\a.exe", true)]
    [InlineData(@"C:\TidebarBaska\a.exe", true)]
    public void Windows_ve_tidebar_listelenmez(string yol, bool beklenen) =>
        Assert.Equal(beklenen, TepsiYolu.Gosterilir(yol, @"C:\Windows", @"C:\Tidebar\current\"));
}
