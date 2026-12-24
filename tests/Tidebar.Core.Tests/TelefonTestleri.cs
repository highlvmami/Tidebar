using System.Net;
using System.Net.Sockets;

namespace Tidebar.Core.Tests;

public sealed class TelefonTestleri : IDisposable
{
    private readonly string _kok = Directory.CreateTempSubdirectory("tidebar-telefon").FullName;
    private readonly HttpClient _istemci = new();
    private readonly TelefonAktarimi _s;

    public TelefonTestleri() => _s = new TelefonAktarimi(_kok, IPAddress.Loopback);
    public void Dispose() { _s.Dispose(); _istemci.Dispose(); Directory.Delete(_kok, recursive: true); }

    [Fact]
    public async Task Dosya_gelir_ve_ustune_yazmaz()
    {
        var gelen = new List<string>();
        _s.Geldi += y => { lock (gelen) gelen.Add(Path.GetFileName(y)); };
        Assert.Contains("Dosya seç", await _istemci.GetStringAsync(_s.Adres));
        var veri = new byte[700_000];
        Random.Shared.NextBytes(veri);
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.OK, (await _istemci.PostAsync(_s.Adres + "yukle?ad=" + Uri.EscapeDataString("fotoğraf 1.jpg"), new ByteArrayContent(veri))).StatusCode);
        Assert.Equal(["fotoğraf 1.jpg", "fotoğraf 1 (2).jpg"], gelen);
        Assert.Equal(veri, File.ReadAllBytes(Path.Combine(_kok, gelen[1])));
        Assert.Equal(2, Directory.GetFiles(_kok).Length);
    }

    [Fact]
    public async Task Yalnizca_paylasilan_dosya_iner()
    {
        Directory.CreateDirectory(Path.Combine(_kok, "p"));
        var d = Path.Combine(_kok, "p", "ödev notu.txt");
        await File.WriteAllTextAsync(d, "merhaba");
        Assert.Equal("[]", await _istemci.GetStringAsync(_s.Adres + "dosyalar"));
        Assert.Equal(HttpStatusCode.NotFound, (await _istemci.GetAsync(_s.Adres + "indir?n=0")).StatusCode);
        _s.Paylas([d, d, Path.Combine(_kok, "yok.txt")]);
        Assert.Contains("\"n\":0", await _istemci.GetStringAsync(_s.Adres + "dosyalar"));
        var y = await _istemci.GetAsync(_s.Adres + "indir?n=0");
        Assert.Equal("merhaba", await y.Content.ReadAsStringAsync());
        Assert.Equal("ödev notu.txt", y.Content.Headers.ContentDisposition!.FileNameStar);
        foreach (var n in new[] { "1", "-1", "x", "0/../../a" }) Assert.Equal(HttpStatusCode.NotFound, (await _istemci.GetAsync(_s.Adres + "indir?n=" + n)).StatusCode);
    }

    [Fact]
    public async Task Pano_ve_liste_yalnizca_kopru_verilince_calisir()
    {
        Assert.DoesNotContain("Ortak pano", await _istemci.GetStringAsync(_s.Adres));
        foreach (var y in new[] { "pano", "liste" }) Assert.Equal(HttpStatusCode.NotFound, (await _istemci.GetAsync(_s.Adres + y)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _istemci.PostAsync(_s.Adres + "not", new StringContent("a"))).StatusCode);

        string? pano = null;
        var isler = new List<string>();
        using var s = new TelefonAktarimi(_kok, IPAddress.Loopback, kopru: new()
        {
            PanoAl = () => Task.FromResult(pano), PanoYaz = m => { pano = m; return Task.CompletedTask; },
            ListeAl = () => Task.FromResult("{}"), IsEkle = m => { isler.Add(m); return Task.CompletedTask; }, IsCevir = (n, m) => { isler.Add($"{n}{m}"); return Task.CompletedTask; },
        });
        Assert.Contains("Ortak pano", await _istemci.GetStringAsync(s.Adres));
        Assert.Equal(HttpStatusCode.NoContent, (await _istemci.GetAsync(s.Adres + "pano")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _istemci.PostAsync(s.Adres + "pano", new StringContent("çğı"))).StatusCode);
        Assert.Equal("çğı", await _istemci.GetStringAsync(s.Adres + "pano"));
        await _istemci.PostAsync(s.Adres + "is", new StringContent("süt al"));
        await _istemci.PostAsync(s.Adres + "iscevir?n=2", new StringContent("x"));
        Assert.Equal(["süt al", "2x"], isler);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await _istemci.PostAsync(s.Adres + "pano", new StringContent(new string('a', 70000)))).StatusCode);
    }

    [Fact]
    public async Task Yanlis_anahtar_reddedilir()
    {
        var kok = new Uri(_s.Adres).GetLeftPart(UriPartial.Authority);
        foreach (var yol in new[] { "/", "/" + new string('0', 32) + "/", "/x/yukle?ad=a" })
            Assert.Equal(HttpStatusCode.NotFound, (await _istemci.PostAsync(kok + yol, new ByteArrayContent([1]))).StatusCode);
        Assert.Empty(Directory.GetFiles(_kok));
    }

    [Fact]
    public async Task Yarim_kalan_dosya_iz_birakmaz()
    {
        var u = new Uri(_s.Adres);
        using (var t = new TcpClient(u.Host, u.Port))
            await t.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes($"POST {u.AbsolutePath}yukle?ad=a.txt HTTP/1.1\r\nContent-Length: 500\r\n\r\nyarim"));
        for (var i = 0; i < 40 && Directory.GetFiles(_kok).Length > 0 || i < 5; i++) await Task.Delay(50);
        Assert.Empty(Directory.GetFiles(_kok));
    }

    [Theory]
    [InlineData("../../gizli.txt", "gizli.txt")]
    [InlineData(@"C:\Windows\a.dll", "a.dll")]
    [InlineData("a:b?.txt", "ab.txt")]
    [InlineData("  .. ", "dosya")]
    [InlineData("con.txt", "_con.txt")]
    [InlineData("resim\u202Egpj.exe", "resimgpj.exe")]
    public void Ad_guvenli_yapilir(string ad, string beklenen) => Assert.Equal(beklenen, TelefonAktarimi.GuvenliAd(ad));

    [Theory]
    [InlineData("192.168.1.5", true)]
    [InlineData("172.20.0.1", true)]
    [InlineData("::ffff:10.0.0.2", true)]
    [InlineData("8.8.8.8", false)]
    [InlineData("172.32.0.1", false)]
    public void Yalnizca_yerel_ag(string adres, bool beklenen) => Assert.Equal(beklenen, TelefonAktarimi.Yerel(IPAddress.Parse(adres)));
}
