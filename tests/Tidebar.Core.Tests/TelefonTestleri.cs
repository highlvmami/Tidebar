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
