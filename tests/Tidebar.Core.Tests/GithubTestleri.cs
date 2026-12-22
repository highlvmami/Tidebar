namespace Tidebar.Core.Tests;

public class GithubTestleri
{
    [Theory]
    [InlineData("sahip/depo", "sahip/depo")]
    [InlineData(" https://github.com/sahip/depo.git ", "sahip/depo")]
    [InlineData("https://github.com/sahip/de.po/", "sahip/de.po")]
    [InlineData("", null)]
    [InlineData("depo", null)]
    [InlineData("sahip/..", null)]
    [InlineData("https://baska.com/sahip/depo", null)]
    [InlineData("sahip/depo/../../x", null)]
    [InlineData("sahip/depo?x=1", null)]
    public void Depo_adi_yalnizca_gecerliyse_alinir(string metin, string? beklenen) => Assert.Equal(beklenen, GithubIsleri.DepoAdi(metin));

    [Theory]
    [InlineData("in_progress", "null", true, null)]
    [InlineData("completed", "\"success\"", false, true)]
    [InlineData("completed", "\"failure\"", false, false)]
    [InlineData("completed", "\"cancelled\"", false, null)]
    public void Calisma_sonucu_okunur(string durum, string sonuc, bool suruyor, bool? beklenen)
    {
        var i = GithubIsleri.Coz($$"""{"workflow_runs":[{"id":7,"name":"CI","status":"{{durum}}","conclusion":{{sonuc}},"html_url":"https://github.com/a/b/actions/runs/7"}]}""")![0];
        Assert.Equal((7L, "CI", suruyor, beklenen), (i.Kimlik, i.Ad, i.Suruyor, i.Sonuc));
    }

    [Fact]
    public void Yalnizca_yeni_biten_calisma_haber_olur()
    {
        GithubIsi Is(long k, bool suruyor) => new(k, "CI", suruyor, suruyor ? null : true, "");
        Assert.Empty(GithubIsleri.Bitenler(null, [Is(5, false)]));
        Assert.Equal([6L, 8L], GithubIsleri.Bitenler([Is(7, true), Is(6, true), Is(5, false)], [Is(8, false), Is(7, true), Is(6, false), Is(5, false), Is(4, false)]).Select(i => i.Kimlik).Order());
    }

    [Fact]
    public void Bozuk_yanit_ve_yabanci_adres_kabul_edilmez()
    {
        Assert.Null(GithubIsleri.Coz("bozuk"));
        Assert.Null(GithubIsleri.Coz("{}"));
        Assert.Empty(GithubIsleri.Coz("{\"workflow_runs\":[]}")!);
        Assert.Equal("", GithubIsleri.Coz("{\"workflow_runs\":[{\"id\":1,\"html_url\":\"file:///c:/x.exe\"}]}")![0].Adres);
    }
}
