using System.Diagnostics;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;

namespace Tidebar.App.Otomasyon;

/// <summary>Yerleşimi saate veya açık uygulamaya göre değiştirir, koşul bitince eskisine döner. Kural yokken hiçbir şey okumaz.</summary>
internal sealed class YerlesimKuralModulu(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
    private bool _kuruyor;

    public void Baslat()
    {
        _tik.Tick += Bak;
        baglam.Ayarlar.Degisti += Ayarla;
        Ayarla();
    }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Bak;
        baglam.Ayarlar.Degisti -= Ayarla;
        // Oyun için duran modül yerleşime dokunmaz; kullanıcı kapattıysa eski yerleşim geri gelir.
        if (!baglam.Kapaniyor && baglam.Moduller?.Tanimlar.FirstOrDefault(t => t.Kimlik == "yerlesim-kural") is { } t && !baglam.Moduller.AcikMi(t))
            _tik.Dispatcher.InvokeAsync(() => Gec(null));
    }

    private void Ayarla() => _tik.IsEnabled = baglam.Ayarlar.Simdiki is { } a && (a.YerlesimKurallari.Exists(k => k.Acik) || a.AktifYerlesim is not null);

    private void Bak(object? s, EventArgs e)
    {
        var l = baglam.Ayarlar.Simdiki.YerlesimKurallari;
        var uygulama = l.Exists(k => k.Acik && k.Uygulama.Length > 0) ? Surecler() : new HashSet<string>();
        Gec(YerlesimKurali.Sec(l, DateTime.Now, uygulama)?.Yerlesim);
    }

    private void Gec(string? istenen)
    {
        var a = baglam.Ayarlar.Simdiki;
        if (_kuruyor || a.AktifYerlesim?.Yerlesim == istenen) return;
        var once = YerlesimIsleri.Durum(baglam);
        var (kur, kayit) = AktifYerlesim.Gec(a.AktifYerlesim, istenen, once, k => YerlesimIsleri.Bul(baglam, k, once));
        if (kur is null && kayit is null && a.AktifYerlesim is null) return;
        _kuruyor = true;
        try
        {
            baglam.Ayarlar.Degistir(x => { if (kur is not null) Yerlesim.Uygula(x, kur); x.AktifYerlesim = kayit; });
            var sonra = YerlesimIsleri.Durum(baglam);
            // Kurulan hâl okunduğu biçimiyle saklanır; elle yapılan değişiklik bundan anlaşılır.
            if (kayit is not null) baglam.Ayarlar.Degistir(x => x.AktifYerlesim!.Uygulanan = sonra);
            YerlesimIsleri.AdayiYenile(baglam, once, sonra);
        }
        finally { _kuruyor = false; }
        if (kur is null) return;
        var ad = kayit is null ? null : YerlesimIsleri.Secenekler(baglam).FirstOrDefault(y => y.Kimlik == istenen).Ad;
        baglam.AdadaGoster(new Ada.AdaIletisi(ad is null ? Dil.C("Önceki yerleşime dönüldü") : Dil.B($"{ad} yerleşimi kuruldu"), "\uE70F"));
    }

    private static HashSet<string> Surecler()
    {
        var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses()) using (p) l.Add(p.ProcessName + ".exe");
        return l;
    }
}
