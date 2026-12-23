using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Tidebar.App.Masaustu;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Istatistik;

/// <summary>Öndeki uygulamanın adını ve süresini sayar. Pencere başlığı ve içerik kaydedilmez, veri bilgisayardan çıkmaz.</summary>
internal sealed class SureModulu(Baglam baglam) : IModul
{
    private const int Aralik = 5;
    private static readonly TimeSpan Bos = TimeSpan.FromMinutes(2);
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(Aralik) };
    private static readonly Dictionary<string, string> s_adlar = [];
    private SureSayaci? _sayac;
    private int _kaydet;

    public void Baslat()
    {
        baglam.Sure.Veri.Eskileri(DateOnly.FromDateTime(DateTime.Now));
        _sayac = new SureSayaci(baglam.Sure.Veri);
        _tik.Tick += Bak;
        _tik.Start();
        baglam.BayrakYaz("ekran-suresi", true);
    }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Bak;
        baglam.BayrakYaz("ekran-suresi", false);
        baglam.Sure.Degistir(_ => { });
    }

    private void Bak(object? s, EventArgs e)
    {
        // Tam ekran film izlerken klavyeye dokunulmaz, yine de ekran süresidir.
        var bos = KullanimDurumu.Bosta > Bos && baglam.Izleyici.TamEkran == 0;
        _sayac!.Ekle(DateOnly.FromDateTime(DateTime.Now), bos ? null : Ad(), Aralik);
        if (++_kaydet % 24 == 0) baglam.Sure.Degistir(_ => { });
    }

    private string? Ad()
    {
        var onde = AcikPencereler.Ondeki();
        return IzgaraModulu.Pencereler(baglam).Find(p => p.Tutamac == onde) is { } p ? UygulamaAdi(p) : null;
    }

    public static string UygulamaAdi(AcikPencere p)
    {
        if (s_adlar.TryGetValue(p.Yol, out var ad)) return ad;
        ad = Path.GetFileNameWithoutExtension(p.Yol);
        if (!File.Exists(p.Yol)) ad = p.Baslik.Split(" - ")[^1];
        else if (FileVersionInfo.GetVersionInfo(p.Yol).FileDescription is { Length: > 0 and < 60 } u) ad = u;
        return s_adlar[p.Yol] = ad;
    }
}

/// <summary>İmlecin gittiği yolu ekranın gerçek boyuna göre metreye çevirir. Nereye gittiği kaydedilmez.</summary>
internal sealed class FareYoluModulu(Baglam baglam) : IModul
{
    private const double MetreInc = 0.0254, VarsayilanDpi = 96;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
    private (int X, int Y) _son;
    private double _piksel;
    private int _sayac;

    public void Baslat() { _son = Pencere.Imlec(); _tik.Tick += Bak; _tik.Start(); }
    public void Durdur() { _tik.Stop(); _tik.Tick -= Bak; Yaz(); }

    private void Bak(object? s, EventArgs e)
    {
        var n = Pencere.Imlec();
        _piksel += Math.Sqrt(Math.Pow(n.X - _son.X, 2) + Math.Pow(n.Y - _son.Y, 2));
        _son = n;
        if (++_sayac % 600 == 0) Yaz();
        // Boştayken seyrek bakılır.
        _tik.Interval = TimeSpan.FromMilliseconds(KullanimDurumu.Bosta > TimeSpan.FromSeconds(20) ? 1000 : 100);
    }

    private void Yaz()
    {
        if (_piksel < 1) return;
        var m = _piksel / (VarsayilanDpi * Ekran.Hepsi().First(e => e.Ana).Olcek) * MetreInc;
        _piksel = 0;
        baglam.Sure.Degistir(v => v.Gun(DateOnly.FromDateTime(DateTime.Now)).FareMetre += m);
    }
}
