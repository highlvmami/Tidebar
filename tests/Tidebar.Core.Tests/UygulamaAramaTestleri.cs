namespace Tidebar.Core.Tests;

public class UygulamaAramaTestleri
{
    private static readonly string[] Adlar =
        ["Görev Yöneticisi", "Visual Studio Code", "Hesap Makinesi", "Studio One", "IŞIK", "Not Defteri", "Codeblocks", "7-Zip"];

    private static IReadOnlyList<string> Ara(string a) => UygulamaArama.Ara(Adlar, a, s => s);

    [Theory]
    [InlineData("gorev", "Görev Yöneticisi")]
    [InlineData("GÖREV", "Görev Yöneticisi")]
    [InlineData("isik", "IŞIK")]
    [InlineData("ışık", "IŞIK")]
    [InlineData("vsc", "Visual Studio Code")]
    [InlineData("  makine ", "Hesap Makinesi")]
    public void Turkce_karaktere_ve_buyuk_harfe_bakmaz(string aranan, string beklenen) => Assert.Equal([beklenen], Ara(aranan));

    [Fact]
    public void Basta_eslesen_once_gelir()
    {
        Assert.Equal(["Studio One", "Visual Studio Code"], Ara("studio"));
        Assert.Equal(["Codeblocks", "Visual Studio Code"], Ara("code"));
    }

    [Fact]
    public void Bos_aramada_ve_eslesme_yoksa_bos()
    {
        Assert.Empty(Ara("  "));
        Assert.Empty(Ara("zzz"));
    }

    [Theory]
    [InlineData("ışık", "I")]
    [InlineData("istanbul", "İ")]
    [InlineData("7-Zip", "#")]
    [InlineData("", "#")]
    public void Harf_basligi(string ad, string harf) => Assert.Equal(harf, UygulamaArama.Harf(ad));

    [Theory]
    [InlineData("WhatsApp.Root", "WhatsApp")]
    [InlineData("zelvo", "Zelvo")]
    [InlineData("WhatsAppx", null)]
    [InlineData("Not Defteri Artı", "Not Defteri")]
    [InlineData("Git Bash", null)]
    public void Program_adindan_uygulama_bulunur(string program, string? beklenen) =>
        Assert.Equal(beklenen, UygulamaArama.AddanBul(["WhatsApp", "Zelvo", "Not Defteri", "Git"], program, a => a));
}
