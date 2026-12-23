using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

/// <summary>Telefondan dosya alma. Kullanıcı başlatmadan hiçbir kapı açılmaz; uzun süre dosya gelmezse kendiliğinden kapanır.</summary>
internal sealed class TelefonHizmeti : IDisposable
{
    public const int AcikKalmaDakikasi = 15;
    private readonly Baglam _baglam;
    private readonly DispatcherTimer _kapan = new() { Interval = TimeSpan.FromMinutes(AcikKalmaDakikasi) };
    private TelefonAktarimi? _aktarim;

    public TelefonHizmeti(Baglam baglam)
    {
        _baglam = baglam;
        _kapan.Tick += (_, _) => Kapat();
    }

    public event Action? Degisti;
    public string? Adres => _aktarim?.Adres;
    public string? SonDosya { get; private set; }
    public static string Klasor => Path.Combine(Windows.Storage.UserDataPaths.GetDefault().Downloads, "Tidebar");

    /// <returns>Açılamadıysa nedeni, açıldıysa null.</returns>
    public string? Ac()
    {
        if (_aktarim is not null) return null;
#if DENEME_KOPYASI
        // Deneme kopyası ağa açılmaz, güvenlik duvarı penceresi de çıkarmaz.
        var ip = IPAddress.Loopback;
#else
        if (YerelAdres() is not { } ip) return Dil.C("Yerel ağ bulunamadı. Bilgisayarı Wi-Fi'a bağla.");
#endif
        var dagitici = Dispatcher.CurrentDispatcher;
        try { _aktarim = new TelefonAktarimi(Klasor, ip, _baglam.Bayrak("telefon-kumanda") ? k => dagitici.BeginInvoke(() => Kumanda(k)) : null); }
        catch (SocketException) { return Dil.C("Bağlantı açılamadı, yeniden dene."); }
        _aktarim.Geldi += yol => dagitici.BeginInvoke(() =>
        {
            SonDosya = yol;
            if (_aktarim is not null) { _kapan.Stop(); _kapan.Start(); }
            _baglam.AdadaGoster(new AdaIletisi(Dil.B($"Geldi: {Path.GetFileName(yol)}"), "\uE8EA"));
            Degisti?.Invoke();
        });
        _kapan.Start();
        Degisti?.Invoke();
        return null;
    }

    private void Kumanda(string komut)
    {
        // Modül kapatıldıysa açık kalan sayfa da çalışmaz.
        if (_aktarim is null || !_baglam.Bayrak("telefon-kumanda")) return;
        _kapan.Stop();
        _kapan.Start();
        const byte Sol = 0x25, Sag = 0x27;
        switch (komut)
        {
            case "cal": Kabuk.MedyaTusu(0xB3); break;
            case "sonraki": Kabuk.MedyaTusu(0xB0); break;
            case "onceki": Kabuk.MedyaTusu(0xB1); break;
            case "sesartir" or "sesazalt" when Ses.Oku() is { } s: Ses.DuzeyYaz(Math.Clamp(s.Duzey + (komut == "sesartir" ? 0.05 : -0.05), 0, 1)); break;
            case "geri": Kabuk.MedyaTusu(Sol); break;
            case "ileri": Kabuk.MedyaTusu(Sag); break;
            case "kilitle": Guc.Kilitle(); break;
        }
    }

    public void Kapat()
    {
        _kapan.Stop();
        _aktarim?.Dispose();
        _aktarim = null;
        Degisti?.Invoke();
    }

    public void Dispose() => Kapat();

#if !DENEME_KOPYASI
    /// <summary>İnternete çıkan ağ kartının yerel adresi. Sanal kartların ağ geçidi olmadığı için onlar seçilmez.</summary>
    private static IPAddress? YerelAdres() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(k => k.OperationalStatus == OperationalStatus.Up && k.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp))
        .OrderByDescending(k => k.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
        .Select(k => k.GetIPProperties())
        .Where(o => o.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
        .SelectMany(o => o.UnicastAddresses)
        .Select(a => a.Address)
        .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && TelefonAktarimi.Yerel(a));
#endif
}
