using System.IO;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Bakim;

/// <summary>Arkada işlemciyi dakikalarca yoran uygulamayı adada söyler.</summary>
internal sealed class KasmaModulu(Baglam baglam) : IModul
{
    private static readonly TimeSpan Aralik = TimeSpan.FromSeconds(30);
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = Aralik };
    private readonly KasmaDedektifi _dedektif = new();
    private List<SurecOkumasi>? _once;
    private DateTime _an;

    public void Baslat() { _tik.Tick += Bak; _tik.Start(); }
    public void Durdur() { _tik.Stop(); _tik.Tick -= Bak; _once = null; }

    private async void Bak(object? s, EventArgs e)
    {
        var okuma = await Task.Run(SurecYuku.Oku);
        var simdi = DateTime.UtcNow;
        var (once, sure) = (_once, simdi - _an);
        (_once, _an) = (okuma, simdi);
        if (once is null || !_tik.IsEnabled) return;
        // Uykudan uyanınca aradaki süre ölçüm sayılmaz.
        if (sure > Aralik * 3) { _dedektif.Sifirla(); return; }
        var yukler = YukOlcumu.Fark(once, okuma, sure);
        if (_dedektif.Bak(yukler, Onde(), baglam.Ayarlar.Simdiki.KasmaSessiz, simdi) is not { } u || baglam.Izleyici.TamEkran != 0) return;
        var oyunlar = Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar);
        var ad = await Task.Run(() => Uygulama.Bul(okuma, u.Ad, oyunlar).Ad);
        baglam.AdadaGoster(new AdaIletisi(Dil.B($"{ad} bilgisayarı yoruyor. Bak"), "\uE9D9", Eylem: () => KasmaPenceresi.Ac(baglam), Kalici: true));
    }

    private string? Onde()
    {
        using var l = new AcikPencereler(() => Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar), dinle: false);
        return l.OndekiPencere() is { } p ? Path.GetFileNameWithoutExtension(p.Yol) : null;
    }
}
