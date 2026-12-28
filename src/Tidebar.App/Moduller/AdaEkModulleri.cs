using Tidebar.App.Ada;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

/// <summary>Son bir dakikanın işlemci ve ağ ölçümleri. Yalnızca bellektedir.</summary>
internal sealed class SistemGecmisi
{
    private readonly List<double> _islemci = [], _inen = [], _giden = [];
    public IReadOnlyList<double> Islemci => _islemci;
    public IReadOnlyList<double> Inen => _inen;
    public IReadOnlyList<double> Giden => _giden;
    public event Action? Degisti;

    public void Ekle(double islemci, double inen, double giden)
    {
        foreach (var (l, d) in ((List<double>, double)[])[(_islemci, islemci), (_inen, inen), (_giden, giden)])
        {
            if (l.Count >= KucukGrafik.Dolu) l.RemoveAt(0);
            l.Add(d);
        }
        Degisti?.Invoke();
    }
}

/// <summary>Sekme açılınca grafik dolu gelsin diye iki sayaç, zaten çalışan iki saniyelik tikte okunur.</summary>
internal sealed class SistemModulu(Baglam baglam) : IModul
{
    private readonly SistemGecmisi _gecmis = new();
    private readonly SistemOlcer.AgOlcer _ag = new();
    private (long, long) _onceki;
    private AdaSekmesi? _sekme;
    private bool _mesgul;

    public void Baslat()
    {
        _sekme = new AdaSekmesi("sistem", Dil.C("Sistem"), "\uE9D9", () => new SistemIcerik(_gecmis, baglam));
        baglam.SekmeEkle(_sekme);
        baglam.Izleyici.Tiklandi += Olc;
    }

    public void Durdur()
    {
        baglam.Izleyici.Tiklandi -= Olc;
        if (_sekme is not null) baglam.SekmeCikar(_sekme);
    }

    private async void Olc()
    {
        if (_mesgul) return;
        _mesgul = true;
        try
        {
            var ilk = _onceki == default;
            var cpu = SistemOlcer.Islemci(ref _onceki);
            var (inen, giden) = await Task.Run(_ag.Oku);
            // İlk okuma yalnızca başlangıç noktasıdır.
            if (!ilk) _gecmis.Ekle(Math.Clamp(cpu, 0, 100), inen, giden);
        }
        finally { _mesgul = false; }
    }
}

/// <summary>Dersten önce, ders başında ve sonunda haber verir; ders sürerken adanın altındaki çizgi dolar.</summary>
internal sealed class DersZiliModulu(Baglam baglam) : IModul
{
    private DateTime _son = DateTime.Now;

    public void Baslat() => Saat.Dakika += Bak;

    public void Durdur()
    {
        Saat.Dakika -= Bak;
        baglam.CizgiYaz(null);
    }

    private void Bak()
    {
        var (once, simdi) = (_son, DateTime.Now);
        _son = simdi;
        var dersler = baglam.Yan.Veri.Dersler;
        foreach (var m in DersZili.Calanlar(dersler, once, simdi)) baglam.AdadaGoster(new AdaIletisi(m, "\uEA8F"));
        baglam.CizgiYaz(DersZili.Oran(dersler, simdi));
    }
}
