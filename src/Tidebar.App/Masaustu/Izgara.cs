using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Masaustu;

/// <summary>Pencere sürüklenirken Shift ile alanları gösterir, sallamayı tanır. Fare yalnızca sürükleme sürerken okunur.</summary>
internal sealed class IzgaraModulu(Baglam baglam) : IModul
{
    private const int Shift = 0x10;
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(30) };
    private readonly List<nint> _kucultulen = [];
    private TasimaIzleyici? _izleyici;
    private nint _pencere;
    private Sallama _sallama = new();
    private Window? _ortu;
    private Ekran? _ekran;
    private Border[] _kutular = [];
    private Dikdortgen[] _alanlar = [];
    private int _secili = -1;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        _izleyici = new TasimaIzleyici();
        _izleyici.Degisti += Tasindi;
        _tik.Tick += Bak;
        baglam.KomutKaynaklari.Add(_komutlar = Komutlar);
    }

    public void Durdur()
    {
        _tik.Stop();
        _tik.Tick -= Bak;
        _izleyici?.Dispose();
        _ortu?.Close();
        _ortu = null;
        baglam.KomutKaynaklari.Remove(_komutlar!);
    }

    private IEnumerable<Komut.Komut> Komutlar()
    {
        (string, string, Izgara.Oran)[] yerler = [("sol", Dil.C("Pencereyi sol yarıya al"), new(0, 0, 0.5, 1)), ("sag", Dil.C("Pencereyi sağ yarıya al"), new(0.5, 0, 1, 1)), ("orta", Dil.C("Pencereyi ortaya al"), new(0.15, 0.08, 0.85, 0.92))];
        foreach (var (k, ad, o) in yerler) yield return new("pencere-" + k, ad, "\uE78A", () => { if (Hedef() is { } p) PencereDuzeni.Yerlestir(p.Tutamac, Izgara.Cevir(o, EkranBul(p.Tutamac).CalismaAlani)); }, Aramada: true);
        yield return new("izgara-ciz", Dil.C("Kendi pencere ızgaranı çiz"), "\uE80A", () => Yan.AracPenceresi.Goster(() => new IzgaraCizPenceresi(baglam)));
        yield return new("pencere-dose", Dil.C("Pencereleri ızgaraya döşe"), "\uF0E2", Dose);
    }

    /// <summary>Arama kutusu kapandıktan sonra öndeki, yoksa listenin en üstündeki pencere.</summary>
    private AcikPencere? Hedef() => Pencereler(baglam) is var l && l.Find(p => p.Tutamac == AcikPencereler.Ondeki()) is { } o ? o : l.Find(p => PencereDuzeni.Al(p.Tutamac) is { Kucuk: false });

    internal static List<AcikPencere> Pencereler(Baglam b)
    {
        using var l = new AcikPencereler(() => Oyunlar.Liste(b.Ayarlar.Simdiki.EkOyunlar), dinle: false);
        return l.Listele();
    }

    internal static Ekran EkranBul(nint p) => Ekran.Hepsi() is var h && Ekran.PencereninEkrani(p) is var t && h.FirstOrDefault(e => e.Tutamac == t) is { } e ? e : h.First(x => x.Ana);

    private void Dose()
    {
        foreach (var g in Pencereler(baglam).Where(p => PencereDuzeni.Al(p.Tutamac) is { Kucuk: false }).GroupBy(p => EkranBul(p.Tutamac).Tutamac))
        {
            var l = g.Take(9).ToList();
            var a = EkranBul(l[0].Tutamac).CalismaAlani;
            foreach (var (p, o) in l.Zip(Izgara.Dose(l.Count))) PencereDuzeni.Yerlestir(p.Tutamac, Izgara.Cevir(o, a));
        }
    }

    private void Tasindi(nint p, bool basladi)
    {
        if (basladi)
        {
            if (Pencereler(baglam).All(x => x.Tutamac != p)) return;
            (_pencere, _sallama) = (p, new Sallama());
            _tik.Start();
            return;
        }
        _tik.Stop();
        var yer = _ortu is not null && _secili >= 0 && p == _pencere ? _alanlar[_secili] : (Dikdortgen?)null;
        Gizle();
        if (yer is { } y) PencereDuzeni.Yerlestir(p, y);
        _pencere = 0;
    }

    private void Bak(object? s, EventArgs e)
    {
        var (x, y) = Pencere.Imlec();
        if (baglam.Bayrak("pencere-salla") && _sallama.Ekle(x, Environment.TickCount64)) Salla();
        if (!Native.Masaustu.TusBasili(Shift)) { Gizle(); return; }
        var ekran = Ekran.Hepsi().FirstOrDefault(k => x >= k.Alan.Sol && x < k.Alan.Sag && y >= k.Alan.Ust && y < k.Alan.Alt);
        if (ekran is null) return;
        if (_ekran?.Tutamac != ekran.Tutamac) { Gizle(); Goster(ekran); }
        var sec = Array.FindIndex(_alanlar, a => x >= a.Sol && x < a.Sag && y >= a.Ust && y < a.Alt);
        if (sec == _secili) return;
        _secili = sec;
        for (var i = 0; i < _kutular.Length; i++) _kutular[i].Background = Renk(i == sec ? (byte)120 : (byte)40);
    }

    private static SolidColorBrush Renk(byte a) { var v = Palet.Tek.Vurgu; return new(Color.FromArgb(a, v.R, v.G, v.B)); }

    private IReadOnlyList<Izgara.Oran> Duzen()
    {
        var a = baglam.Ayarlar.Simdiki;
        if (a.IzgaraDuzeni != Core.Ayar.Ayarlar.KendiIzgarasi) return Izgara.Duzenler[Math.Clamp(a.IzgaraDuzeni, 0, Izgara.Duzenler.Count - 1)];
        return a.OzelIzgara.Count > 0 ? [.. a.OzelIzgara.Select(o => new Izgara.Oran(o.Sol, o.Ust, o.Sag, o.Alt))] : Izgara.Duzenler[2];
    }

    private void Goster(Ekran ekran)
    {
        _ekran = ekran;
        _alanlar = [.. Duzen().Select(o => Izgara.Cevir(o, ekran.CalismaAlani))];
        var tuval = new Canvas();
        _kutular = [.. _alanlar.Select(a =>
        {
            var b = new Border { Kose = 14, BorderThickness = new Thickness(2), BorderBrush = Renk(200), Background = Renk(40), Width = a.Genislik / ekran.Olcek, Height = a.Yukseklik / ekran.Olcek };
            Canvas.SetLeft(b, (a.Sol - ekran.Alan.Sol) / ekran.Olcek);
            Canvas.SetTop(b, (a.Ust - ekran.Alan.Ust) / ekran.Olcek);
            tuval.Children.Add(b);
            return b;
        })];
        _ortu = MasaustuModulleri.Ortu(ekran.Alan, ekran.Olcek, tuval, ustte: true);
        _ortu.Show();
    }

    private void Gizle()
    {
        _ortu?.Close();
        (_ortu, _ekran, _secili) = (null, null, -1);
    }

    private void Salla()
    {
        if (_kucultulen.Count > 0)
        {
            foreach (var p in _kucultulen) if (PencereDuzeni.Al(p) is { Kucuk: true }) PencereDuzeni.GeriYukle(p);
            _kucultulen.Clear();
            Pencere.OneGetir(_pencere);
            return;
        }
        foreach (var p in Pencereler(baglam))
            if (p.Tutamac != _pencere && PencereDuzeni.Al(p.Tutamac) is { Kucuk: false }) { _kucultulen.Add(p.Tutamac); AcikPencereler.Kucult(p.Tutamac); }
    }
}

/// <summary>Pencere düzenlerini kaydeder ve geri kurar.</summary>
internal sealed class DuzenModulu(Baglam baglam) : IModul
{
    private Func<IEnumerable<Komut.Komut>>? _komutlar;
    public void Baslat() => baglam.KomutKaynaklari.Add(_komutlar = Komutlar);
    public void Durdur() => baglam.KomutKaynaklari.Remove(_komutlar!);

    private IEnumerable<Komut.Komut> Komutlar()
    {
        yield return new("duzen-kaydet", Dil.C("Pencere düzenini kaydet"), "\uE74E", Kaydet);
        foreach (var d in baglam.Yan.Veri.Duzenler)
        {
            yield return new("duzen:" + d.Ad, Dil.B($"Düzeni kur: {d.Ad}"), "\uE78A", () => Kur(d));
            yield return new("duzen-sil:" + d.Ad, Dil.B($"Düzeni sil: {d.Ad}"), "\uE74D", () => baglam.Yan.Degistir(v => v.Duzenler.Remove(d)), Aramada: true);
        }
    }

    private void Kaydet()
    {
        // Ad sorulurken öne gelen pencere sırayı bozmasın diye önce yerler alınır.
        var yerler = Yerler(baglam);
        if (yerler.Count == 0) { baglam.AdadaGoster(Dil.C("Kaydedilecek açık pencere yok")); return; }
        if (MasaustuModulleri.Sor(Dil.C("Düzenin adı"), Dil.B($"Düzen {baglam.Yan.Veri.Duzenler.Count + 1}")) is not { } ad) return;
        baglam.Yan.Degistir(v => { v.Duzenler.RemoveAll(d => d.Ad == ad); v.Duzenler.Add(new PencereKaydi(ad, yerler)); });
        baglam.AdadaGoster(Dil.B($"{ad} kaydedildi, {yerler.Count} pencere"));
    }

    /// <summary>Küçültülmemiş pencerelerin yerleri.</summary>
    internal static List<PencereYeri> Yerler(Baglam b) => [.. IzgaraModulu.Pencereler(b).Select(p => (p, y: PencereDuzeni.Al(p.Tutamac))).Where(x => x.y is { Kucuk: false })
        .Select(x => new PencereYeri(x.p.Yol, x.p.Baslik, x.y!.Value.Yer.Sol, x.y.Value.Yer.Ust, x.y.Value.Yer.Sag, x.y.Value.Yer.Alt, x.y.Value.Kapli))];

    private void Kur(PencereKaydi d)
    {
        var acik = IzgaraModulu.Pencereler(baglam);
        var eslesen = Izgara.Eslestir(d.Pencereler, [.. acik.Select(p => (p.Yol, p.Baslik))]);
        // Listenin sonu en alttaki pencere olduğu için sondan başa kurulur.
        for (var i = d.Pencereler.Count - 1; i >= 0; i--)
        {
            if (eslesen[i] < 0) continue;
            var (y, p) = (d.Pencereler[i], acik[eslesen[i]].Tutamac);
            PencereDuzeni.Yerlestir(p, new Dikdortgen(y.Sol, y.Ust, y.Sag, y.Alt));
            if (y.Kapli) PencereDuzeni.Kapla(p);
        }
        var eksik = eslesen.Count(e => e < 0);
        baglam.AdadaGoster(eksik == 0 ? Dil.B($"{d.Ad} kuruldu") : Dil.B($"{d.Ad} kuruldu, {eksik} pencere açık değil"));
    }
}
