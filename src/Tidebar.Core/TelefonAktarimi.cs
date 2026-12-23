using System.Buffers;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Tidebar.Core;

/// <summary>
/// Telefonun tarayıcısından yerel ağ üzerinden dosya alan küçük sunucu. Yalnızca kullanıcı başlatınca çalışır,
/// adresinde her açılışta değişen gizli bir anahtar vardır ve yerel ağ dışından gelen bağlantıyı kabul etmez.
/// </summary>
public sealed class TelefonAktarimi : IDisposable
{
    public const long EnBuyukDosya = 4L * 1024 * 1024 * 1024;
    private const int EnUzunBaslik = 8192, AyniAnda = 4;
    private static readonly TimeSpan BaslikSuresi = TimeSpan.FromSeconds(10), VeriSuresi = TimeSpan.FromSeconds(60);

    private readonly string _klasor;
    private readonly string _anahtar = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
    private readonly TcpListener _dinleyici;
    private readonly CancellationTokenSource _dur = new();
    private readonly SemaphoreSlim _sira = new(AyniAnda);

    private readonly Action<string>? _kumanda;
    public static readonly IReadOnlySet<string> KumandaKomutlari = new HashSet<string> { "cal", "onceki", "sonraki", "sesartir", "sesazalt", "geri", "ileri", "kilitle" };

    /// <param name="adres">Dinlenecek tek adres; bütün ağ kartları açılmaz.</param>
    /// <param name="kumanda">Verilirse sayfada kumanda düğmeleri çıkar. Yalnızca <see cref="KumandaKomutlari"/> gelir, başka iş parçacığından çağrılır.</param>
    public TelefonAktarimi(string klasor, IPAddress adres, Action<string>? kumanda = null)
    {
        _kumanda = kumanda;
        _klasor = klasor;
        _dinleyici = new TcpListener(adres, 0);
        _dinleyici.Start(AyniAnda);
        Adres = $"http://{_dinleyici.LocalEndpoint}/{_anahtar}/";
        _ = Dinle();
    }

    public string Adres { get; }

    /// <summary>Tamamlanan dosyanın yolu. Başka iş parçacığından gelir.</summary>
    public event Action<string>? Geldi;

    public void Dispose()
    {
        _dur.Cancel();
        _dinleyici.Stop();
    }

    private async Task Dinle()
    {
        try
        {
            while (!_dur.IsCancellationRequested)
            {
                var istemci = await _dinleyici.AcceptTcpClientAsync(_dur.Token);
                if (!_sira.Wait(0)) { istemci.Dispose(); continue; }
                _ = Karsila(istemci);
            }
        }
        catch (Exception h) when (h is OperationCanceledException or SocketException or ObjectDisposedException) { }
    }

    private async Task Karsila(TcpClient istemci)
    {
        try
        {
            using (istemci)
            {
                if (istemci.Client.RemoteEndPoint is not IPEndPoint uzak || !Yerel(uzak.Address)) return;
                await using var akis = istemci.GetStream();
                var yanit = await Isle(akis);
                using var sure = Sure(BaslikSuresi);
                await akis.WriteAsync(yanit, sure.Token);
            }
        }
        catch (Exception h) when (h is IOException or OperationCanceledException or SocketException or ObjectDisposedException or UnauthorizedAccessException) { }
        finally { _sira.Release(); }
    }

    private CancellationTokenSource Sure(TimeSpan t)
    {
        var s = CancellationTokenSource.CreateLinkedTokenSource(_dur.Token);
        s.CancelAfter(t);
        return s;
    }

    private async Task<byte[]> Isle(NetworkStream akis)
    {
        var tampon = new byte[EnUzunBaslik];
        int dolu = 0, son;
        using (var sure = Sure(BaslikSuresi))
        {
            while ((son = tampon.AsSpan(0, dolu).IndexOf("\r\n\r\n"u8)) < 0)
            {
                if (dolu == tampon.Length) return Yanit(431, Dil.C("Başlık çok uzun"));
                var n = await akis.ReadAsync(tampon.AsMemory(dolu), sure.Token);
                if (n == 0) return Yanit(400, Dil.C("Eksik istek"));
                dolu += n;
            }
        }

        var satirlar = Encoding.ASCII.GetString(tampon, 0, son).Split("\r\n");
        var ilk = satirlar[0].Split(' ');
        if (ilk.Length != 3) return Yanit(400, Dil.C("Bozuk istek"));
        var yol = ilk[1].Split('?', 2);
        var parca = yol[0].Split('/'); // "", anahtar, "" veya "yukle"
        if (parca.Length != 3 || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parca[1]), Encoding.ASCII.GetBytes(_anahtar))) return Yanit(404, Dil.C("Bulunamadı"));
        if (ilk[0] == "GET" && parca[2].Length == 0) return Yanit(200, Cevir(_kumanda is null ? Sayfa : Sayfa.Replace("<!--kumanda-->", KumandaSayfasi)), "text/html");
        if (ilk[0] == "POST" && _kumanda is not null && KumandaKomutlari.Contains(parca[2])) { _kumanda(parca[2]); return Yanit(200, Dil.C("Tamam")); }
        if (ilk[0] != "POST" || parca[2] != "yukle") return Yanit(404, Dil.C("Bulunamadı"));

        var boyYazisi = satirlar.Skip(1).Select(s => s.Split(':', 2)).FirstOrDefault(s => s.Length == 2 && s[0].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))?[1].Trim();
        if (!long.TryParse(boyYazisi, NumberStyles.None, CultureInfo.InvariantCulture, out var boy)) return Yanit(411, Dil.C("Boy bilinmiyor"));
        if (boy > EnBuyukDosya) return Yanit(413, Dil.C("Dosya çok büyük"));

        var ad = yol.Length == 2 && yol[1].StartsWith("ad=", StringComparison.Ordinal) ? Uri.UnescapeDataString(yol[1][3..]) : "";
        return await Kaydet(akis, tampon.AsMemory(son + 4, (int)Math.Min(dolu - son - 4, boy)), boy, GuvenliAd(ad));
    }

    private async Task<byte[]> Kaydet(NetworkStream akis, ReadOnlyMemory<byte> bas, long boy, string ad)
    {
        Directory.CreateDirectory(_klasor);
        if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(_klasor))!).AvailableFreeSpace < boy + 200_000_000) return Yanit(507, Dil.C("Bilgisayarda yer yok"));
        var gecici = Path.Combine(_klasor, $"{Guid.NewGuid():N}.parca");
        var tampon = ArrayPool<byte>.Shared.Rent(131072);
        try
        {
            await using (var dosya = new FileStream(gecici, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, useAsync: true))
            {
                await dosya.WriteAsync(bas, _dur.Token);
                for (var kalan = boy - bas.Length; kalan > 0;)
                {
                    using var sure = Sure(VeriSuresi);
                    var n = await akis.ReadAsync(tampon.AsMemory(0, (int)Math.Min(tampon.Length, kalan)), sure.Token);
                    if (n == 0) return Yanit(400, Dil.C("Yarım kaldı"));
                    await dosya.WriteAsync(tampon.AsMemory(0, n), _dur.Token);
                    kalan -= n;
                }
            }
            var hedef = Tasi(gecici, ad);
            Geldi?.Invoke(hedef);
            return Yanit(200, Dil.C("Tamam"));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(tampon);
            File.Delete(gecici); // Taşındıysa artık yoktur; yarım kaldıysa çöp bırakmaz.
        }
    }

    /// <summary>Var olan dosyanın üstüne yazmaz, adın sonuna sayı ekler.</summary>
    private string Tasi(string gecici, string ad)
    {
        for (var i = 1; ; i++)
        {
            var hedef = Path.Combine(_klasor, i == 1 ? ad : $"{Path.GetFileNameWithoutExtension(ad)} ({i}){Path.GetExtension(ad)}");
            if (File.Exists(hedef) || Directory.Exists(hedef)) continue;
            try { File.Move(gecici, hedef); }
            catch (IOException) when (File.Exists(hedef)) { continue; } // Aynı anda gelen ikinci dosya aynı adı aldı.
            // Windows, internetten inen dosyalar gibi açmadan önce uyarabilsin.
            try { File.WriteAllText(hedef + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\n"); }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException or NotSupportedException) { }
            return hedef;
        }
    }

    public static string GuvenliAd(string ad)
    {
        ad = ad[(ad.LastIndexOfAny(['/', '\\']) + 1)..];
        var yasak = Path.GetInvalidFileNameChars();
        // Yön değiştiren görünmez karakterler "resim[ters]gpj.exe" gibi adları saklayabilir.
        ad = string.Concat(ad.Where(c => !yasak.Contains(c) && !char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format)).Trim(' ', '.');
        if (ad.Length > 120) ad = ad[..100].TrimEnd() + (Path.GetExtension(ad) is { Length: <= 12 } u ? u : "");
        var kok = ad.Split('.')[0].TrimEnd().ToUpperInvariant();
        var ayrilmis = kok is "CON" or "PRN" or "AUX" or "NUL" || kok.Length == 4 && (kok.StartsWith("COM", StringComparison.Ordinal) || kok.StartsWith("LPT", StringComparison.Ordinal)) && char.IsDigit(kok[3]);
        return ad.Length == 0 ? "dosya" : ayrilmis ? "_" + ad : ad;
    }

    public static bool Yerel(IPAddress a)
    {
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
        if (IPAddress.IsLoopback(a)) return true;
        if (a.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = a.GetAddressBytes();
        return b[0] == 10 || b[0] == 172 && b[1] is >= 16 and <= 31 || b[0] == 192 && b[1] == 168;
    }

    private static byte[] Yanit(int kod, string govde, string tur = "text/plain")
    {
        var g = Encoding.UTF8.GetBytes(govde);
        var b = Encoding.ASCII.GetBytes($"HTTP/1.1 {kod} {(kod == 200 ? "OK" : Dil.C("Hata"))}\r\nContent-Type: {tur}; charset=utf-8\r\nContent-Length: {g.Length}\r\nConnection: close\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'\r\n\r\n");
        return [.. b, .. g];
    }

    private static string Cevir(string sayfa)
    {
        if (!Dil.Ingilizce) return sayfa;
        foreach (var m in (string[])["<h2>Kumanda</h2>", ">Çal veya duraklat<", ">Ses azalt<", ">Ses artır<", ">Slayt geri<", ">Slayt ileri<", ">Bilgisayarı kilitle<", ">Önceki<", ">Sonraki<", "lang=\"tr\"", "Tidebar'a gönder",
            "Bilgisayara göndermek istediğin dosyaları seç.", ">Dosya seç<", ": gönderiliyor", "\"gönderildi\"", "\": %\"+Math.floor(100*e.loaded/e.total)", ": gönderilemedi"]) sayfa = sayfa.Replace(m, Dil.C(m));
        return sayfa;
    }

    private const string KumandaSayfasi = """
        <h2>Kumanda</h2><style>button{font:inherit;font-weight:600;background:#112b3d;color:#eaf6f5;border:1px solid #3a6078;border-radius:14px;padding:16px 8px;width:46%;margin:1%}button:active{background:#5eead4;color:#0a1f2e}</style>
        <div onclick="if(event.target.id)fetch(event.target.id,{method:'POST'})"><button id="onceki">Önceki</button><button id="sonraki">Sonraki</button><button id="cal" style="width:94%">Çal veya duraklat</button><button id="sesazalt">Ses azalt</button><button id="sesartir">Ses artır</button><button id="geri">Slayt geri</button><button id="ileri">Slayt ileri</button><button id="kilitle" style="width:94%">Bilgisayarı kilitle</button></div>
        """;

    private const string Sayfa = """
        <!doctype html><html lang="tr"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Tidebar'a gönder</title>
        <style>body{font:17px system-ui;background:#0a1f2e;color:#eaf6f5;margin:0;padding:32px 20px;text-align:center}label{display:block;background:#5eead4;color:#0a1f2e;font-weight:600;padding:18px;border-radius:16px;margin:24px 0}input{position:absolute;opacity:0}p{margin:10px 0;word-break:break-word}</style>
        <h1>Tidebar</h1><p>Bilgisayara göndermek istediğin dosyaları seç.</p><label>Dosya seç<input id="d" type="file" multiple></label><div id="l"></div><!--kumanda-->
        <script>
        d.onchange=async()=>{for(const f of d.files){const p=document.createElement("p");l.append(p);p.textContent=f.name+": gönderiliyor";
        await new Promise(b=>{const x=new XMLHttpRequest();x.open("POST","yukle?ad="+encodeURIComponent(f.name));
        x.upload.onprogress=e=>p.textContent=f.name+": %"+Math.floor(100*e.loaded/e.total);
        x.onload=()=>{p.textContent=f.name+": "+(x.status==200?"gönderildi":x.responseText);b()};x.onerror=()=>{p.textContent=f.name+": gönderilemedi";b()};x.send(f)})}d.value=""}
        </script></html>
        """;
}
