using Tidebar.Core;

namespace Tidebar.Core.Tests;

public class KisayolTestleri
{
    [Theory]
    [InlineData("Win+Alt+A")]
    [InlineData("Win+Alt+Space")]
    [InlineData("Win+Ctrl+Shift+F12")]
    [InlineData("Alt+Shift+7")]
    public void Yazilan_kisayol_geri_okunur(string s)
    {
        var k = Kisayol.Oku(s);
        Assert.NotNull(k);
        Assert.Equal(s, k.Value.ToString());
        Assert.Null(k.Value.Hatasi);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("Alt+Space")]          // Arama uygulamalarının kısayolu.
    [InlineData("Ctrl+Alt+Space")]
    [InlineData("Ctrl+Alt+Q")]         // Türkçe klavyede @.
    [InlineData("Ctrl+Alt+Shift+Q")]   // Acil çıkış.
    [InlineData("Ctrl+Alt+Shift+3")]   // Sahneler.
    [InlineData("Ctrl+Shift+C")]
    public void Sorun_cikaracak_kisayol_alinmaz(string s) => Assert.NotNull(Kisayol.Oku(s)!.Value.Hatasi);

    [Theory]
    [InlineData("")]
    [InlineData("Win+")]
    [InlineData("Win+Alt+F25")]
    [InlineData("Win+Alt+Ş")]
    [InlineData("Hyper+A")]
    public void Bozuk_yazi_okunmaz(string s) => Assert.Null(Kisayol.Oku(s));

    [Fact]
    public void Bozuk_veya_yasak_ayar_varsayilana_doner()
    {
        var v = Kisayol.Varsayilanlar["arama"];
        Assert.Equal(v, Kisayol.Al(new Dictionary<string, string>(), "arama"));
        Assert.Equal(v, Kisayol.Al(new Dictionary<string, string> { ["arama"] = "Ctrl+Alt+Shift+Q" }, "arama"));
        Assert.Equal("Win+Shift+J", Kisayol.Al(new Dictionary<string, string> { ["arama"] = "Win+Shift+J" }, "arama").ToString());
        Assert.All(Kisayol.Varsayilanlar.Values, k => Assert.Null(k.Hatasi));
    }
}
