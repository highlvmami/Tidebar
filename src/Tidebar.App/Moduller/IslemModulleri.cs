using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Moduller;

/// <summary>Dosya kopyalama ve arşiv açma sürerken yüzdesini adada gösterir.</summary>
internal sealed class KopyaModulu(Baglam baglam) : IModul
{
    public void Baslat() => baglam.Izleyici.Tiklandi += Bak;

    public void Durdur()
    {
        baglam.Izleyici.Tiklandi -= Bak;
        baglam.HapYaz("kopya", null);
    }

    private void Bak()
    {
        var l = IslemPenceresi.Listele().Select(i => (i.Arsiv, Yuzde: PencereIsleri.YuzdeOku(i.Baslik))).Where(i => i.Yuzde is not null).ToList();
        if (l.Count == 0) { baglam.HapYaz("kopya", null); return; }
        // Birden çok işte en geride olan yazılır, o bitmeden iş bitmez.
        var (arsiv, y) = l.MinBy(i => i.Yuzde);
        baglam.HapYaz("kopya", (arsiv ? Dil.B($"Arşiv %{y}") : Dil.B($"Kopya %{y}")) + (l.Count > 1 ? $" (+{l.Count - 1})" : ""));
    }
}

/// <summary>Ses çıkışı kulaklığa geçince adını ve Windows biliyorsa pilini söyler.</summary>
internal sealed class KulaklikModulu(Baglam baglam) : IModul
{
    // Windows'un ses aygıtına yazdığı biçim: 3 kulaklık, 5 mikrofonlu kulaklık.
    private const string Bicim = "{1DA5D803-D492-4EDD-8C23-E0C0FFEE7F0E} 0", Kap = "System.Devices.ContainerId";
    private readonly Dispatcher _dongu = Dispatcher.CurrentDispatcher;
    private string? _son;
    private bool _durdu;

    public void Baslat()
    {
        _son = Simdiki();
        MediaDevice.DefaultAudioRenderDeviceChanged += Degisti;
    }

    public void Durdur()
    {
        _durdu = true;
        MediaDevice.DefaultAudioRenderDeviceChanged -= Degisti;
    }

    private static string? Simdiki()
    {
        try { return MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default); }
        catch (COMException) { return null; }
    }

    private void Degisti(object s, DefaultAudioRenderDeviceChangedEventArgs e) => _dongu.InvokeAsync(async () =>
    {
        var id = Simdiki();
        if (_durdu || id == _son) return;
        _son = id;
        if (string.IsNullOrEmpty(id)) return;
        // Bluetooth kulaklık pilini bağlandıktan birkaç saniye sonra bildirir.
        await Task.Delay(2500);
        if (_durdu || id != _son || await Bak(id) is not { } b) return;
        baglam.AdadaGoster(new AdaIletisi(b.Pil is { } p ? Dil.B($"{b.Ad} bağlandı, pili %{p}") : Dil.B($"{b.Ad} bağlandı"), "\uE7F6"));
    });

    internal static async Task<(string Ad, int? Pil)?> Bak(string id)
    {
        try
        {
            var a = await DeviceInformation.CreateFromIdAsync(id, [Bicim, Kap]);
            var bicim = a.Properties.GetValueOrDefault(Bicim) is { } x ? Convert.ToInt32(x) : 0;
            var kap = a.Properties.GetValueOrDefault(Kap);
            var bt = (await HizliAyarlar.PilBilgisi.BluetoothOku()).FirstOrDefault(k => k.Kap is not null && k.Kap.Equals(kap));
            // Hoparlör ve ekran sesine geçince haber verilmez.
            if (bicim is not (3 or 5) && bt.Ad is null) return null;
            return (bt.Ad ?? a.Name, bt.Pil);
        }
        catch (Exception h) when (h is COMException or ArgumentException or UnauthorizedAccessException or InvalidCastException or System.IO.FileNotFoundException) { return null; }
    }
}

/// <summary>Aklına geleni tek satırda yazmak için sekme. Kısayolu adayı açar ve yazı kutusuna geçer.</summary>
internal sealed class HizliNotModulu(Baglam baglam) : IModul
{
    private AdaSekmesi? _sekme;
    private GenelKisayol? _kisayol;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        baglam.SekmeEkle(_sekme = new AdaSekmesi("hizli-not", Dil.C("Hızlı not"), "\uE932", () => new HizliNotIcerik(baglam)));
        _kisayol = new GenelKisayol(baglam, "hizli-not", Ac);
        baglam.KomutKaynaklari.Add(_komutlar = () => [new("hizli-not", Dil.C("Hızlı not yaz"), "\uE932", Ac)]);
    }

    public void Durdur()
    {
        baglam.KomutKaynaklari.Remove(_komutlar!);
        _kisayol?.Dispose();
        baglam.SekmeCikar(_sekme!);
    }

    private void Ac() => baglam.SekmeIste("hizli-not");
}

/// <summary>Sekme açılınca klavyeyi isteyen içerik.</summary>
internal interface IYaziIsteyen { TextBox YaziKutusu { get; } }

internal sealed class HizliNotIcerik : DockPanel, IYaziIsteyen
{
    private readonly Baglam _b;
    private readonly StackPanel _son = new() { Margin = new Thickness(0, 10, 0, 0) };
    public TextBox YaziKutusu { get; }

    public HizliNotIcerik(Baglam b)
    {
        _b = b;
        Margin = new Thickness(20, 14, 20, 4);
        var durum = Yazi(Dil.C("Enter nota ekler, Ctrl+Enter görev yapar"), 12, soluk: true);
        YaziKutusu = Kutu(Dil.C("Hızlı not"));
        (YaziKutusu.MaxLength, YaziKutusu.Margin, YaziKutusu.Boy) = (1000, new Thickness(0, 0, 0, 6), 15);
        YaziKutusu.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Enter || YaziKutusu.Text.Trim() is not { Length: > 0 } m) return;
            e.Handled = true;
            var gorev = System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control;
            if (!(gorev ? b.Notlar.IsEkle(m) : b.Notlar.NotaEkle(m))) { durum.Text = Dil.C("Eklenemedi, liste dolu olabilir"); return; }
            YaziKutusu.Clear();
            durum.Text = gorev ? Dil.C("Göreve eklendi") : Dil.C("Nota eklendi");
        };
        var ust = Ipuclu(YaziKutusu, Dil.C("Aklına geleni yaz"));
        foreach (var e in (UIElement[])[ust, durum]) { SetDock(e, Dock.Top); Children.Add(e); }
        Children.Add(_son);
        IsVisibleChanged += (_, _) =>
        {
            b.Notlar.Degisti -= Yaz;
            if (!IsVisible) return;
            b.Notlar.Degisti += Yaz;
            Yaz();
        };
        Unloaded += (_, _) => b.Notlar.Degisti -= Yaz;
    }

    private void Yaz()
    {
        _son.Children.Clear();
        foreach (var s in _b.Notlar.Not.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).TakeLast(3))
        {
            var y = Yazi(s, 13);
            y.Margin = new Thickness(2, 2, 0, 3);
            _son.Children.Add(y);
        }
    }
}
