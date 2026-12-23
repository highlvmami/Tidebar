using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Masaustu;

/// <summary>Dock menüsünden hep üstte tutma ve saydamlık. Kapanınca veya hile korumalı oyun açılınca pencereler eski hâline döner.</summary>
internal sealed class PencereDurumModulu(Baglam baglam) : IModul
{
    private static readonly (string Ad, double Oran)[] Saydamliklar = [(Dil.C("Tam görünür"), 1), (Dil.C("Hafif saydam"), 0.88), (Dil.C("Yarı saydam"), 0.7), (Dil.C("Çok saydam"), 0.5)];
    private readonly HashSet<nint> _ustte = [], _saydam = [];

    public void Baslat() => baglam.PencereMenusu = Menu;

    public void Durdur()
    {
        baglam.PencereMenusu = null;
        // Kapanmış pencerenin tutamacı başka birine geçmiş olabilir; yalnızca hâlâ listede olanlara dokunulur.
        var acik = IzgaraModulu.Pencereler(baglam).Select(p => p.Tutamac).ToHashSet();
        foreach (var p in _ustte.Where(acik.Contains)) PencereDurumu.UstteTut(p, false);
        foreach (var p in _saydam.Where(acik.Contains)) PencereDurumu.SaydamlikKaldir(p);
        _ustte.Clear();
        _saydam.Clear();
    }

    private void Menu(ItemsControl m, IReadOnlyList<AcikPencere> l)
    {
        var ustte = l.All(p => PencereDurumu.UstteMi(p.Tutamac));
        var u = new MenuItem { Header = Dil.C("Hep üstte tut"), IsChecked = ustte };
        u.Click += (_, _) => Uygula(l, p =>
        {
            if (!PencereDurumu.UstteTut(p, !ustte)) return false;
            if (ustte) _ustte.Remove(p); else _ustte.Add(p);
            return true;
        });
        m.Items.Add(u);
        var s = new MenuItem { Header = Dil.C("Saydamlık") };
        var simdi = PencereDurumu.Saydamlik(l[0].Tutamac);
        foreach (var (ad, oran) in Saydamliklar)
        {
            var o = new MenuItem { Header = ad, IsChecked = Math.Abs(simdi - oran) < 0.02 };
            o.Click += (_, _) => Uygula(l, p =>
            {
                if (oran < 1) { if (!PencereDurumu.SaydamYap(p, oran)) return false; _saydam.Add(p); }
                else if (PencereDurumu.Saydamlik(p) < 1) { PencereDurumu.SaydamlikKaldir(p); _saydam.Remove(p); }
                return true;
            });
            s.Items.Add(o);
        }
        m.Items.Add(s);
    }

    private void Uygula(IReadOnlyList<AcikPencere> l, Func<nint, bool> i)
    {
        if (l.Count(p => !i(p.Tutamac)) > 0) baglam.AdadaGoster(Dil.C("Bu pencere değiştirilemedi. Yönetici olarak açılmış olabilir."));
    }
}

/// <summary>Kullanıcı kendi ızgarasını ekranın küçük bir kopyası üstünde çizer.</summary>
internal sealed class IzgaraCizPenceresi : AracPenceresi
{
    private readonly Baglam _b;
    private readonly Canvas _tuval = new() { Background = Brushes.Transparent, Cursor = Cursors.Cross, ClipToBounds = true };
    private Point? _bas;
    private Border? _taslak;

    public IzgaraCizPenceresi(Baglam b) : base(Dil.C("Tidebar pencere ızgarası"), 760, 600)
    {
        _b = b;
        var a = Ekran.Hepsi().First(e => e.Ana).CalismaAlani;
        (_tuval.Width, _tuval.Height) = (700, 700.0 * a.Yukseklik / a.Genislik);
        System.Windows.Automation.AutomationProperties.SetName(_tuval, Dil.C("Izgara çizim alanı"));
        _tuval.MouseLeftButtonDown += (_, e) => { _bas = e.GetPosition(_tuval); _tuval.CaptureMouse(); Taslak(e.GetPosition(_tuval)); };
        _tuval.MouseMove += (_, e) => { if (_bas is not null) Taslak(e.GetPosition(_tuval)); };
        _tuval.MouseLeftButtonUp += (_, e) =>
        {
            if (_bas is not { } s) return;
            _tuval.ReleaseMouseCapture();
            var n = e.GetPosition(_tuval);
            _bas = null;
            Kaydet(IzgaraCizimi.Ekle(_b.Ayarlar.Simdiki.OzelIzgara, Alan(s, n)));
        };
        _tuval.LostMouseCapture += (_, _) => { if (_bas is not null) { _bas = null; Yaz(); } };
        Liste.Children.Add(Yazi(Dil.C("Kendi ızgaran"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Fareyle sürükleyerek alan çiz. Yeni alan üstüne geldiği eski alanı siler, alana sağ tıklayınca kalkar. Sonra pencereyi Shift'e basarak sürükle."), soluk: true));
        Liste.Children.Add(new Border { Child = _tuval, Kose = 12, BorderThickness = new Thickness(1), BorderBrush = Kaynak<Brush>("Ortu33"), HorizontalAlignment = HorizontalAlignment.Left });
        var hazir = Sarmal([.. ((string[])[Dil.C("İki yarı"), Dil.C("Üç sütun"), Dil.C("Dört köşe"), Dil.C("Geniş ve iki dar")]).Select((ad, i) => Dugme(ad, () => Kaydet([.. Izgara.Duzenler[i].Select(o => new IzgaraAlani(o.Sol, o.Ust, o.Sag, o.Alt))]))), Dugme(Dil.C("Temizle"), () => Kaydet([]))]);
        hazir.Margin = new Thickness(0, 12, 0, 0);
        Liste.Children.Add(hazir);
        Yaz();
    }

    private void Kaydet(List<IzgaraAlani> l)
    {
        _b.Ayarlar.Degistir(a => { a.OzelIzgara = l; a.IzgaraDuzeni = Core.Ayar.Ayarlar.KendiIzgarasi; });
        Yaz();
    }

    private IzgaraAlani Alan(Point a, Point b) => IzgaraCizimi.Kareler(a.X / _tuval.Width, a.Y / _tuval.Height, b.X / _tuval.Width, b.Y / _tuval.Height);

    private void Taslak(Point n)
    {
        if (_taslak is not null) _tuval.Children.Remove(_taslak);
        _taslak = Kutu(Alan(_bas!.Value, n), 130);
        _tuval.Children.Add(_taslak);
    }

    private void Yaz()
    {
        _tuval.Children.Clear();
        _taslak = null;
        for (var i = 1; i < IzgaraCizimi.Sutun; i++) Cizgi(i * _tuval.Width / IzgaraCizimi.Sutun, 0, 1, _tuval.Height);
        for (var i = 1; i < IzgaraCizimi.Satir; i++) Cizgi(0, i * _tuval.Height / IzgaraCizimi.Satir, _tuval.Width, 1);
        foreach (var a in _b.Ayarlar.Simdiki.OzelIzgara)
        {
            var k = Kutu(a, 60);
            k.MouseRightButtonUp += (_, e) => { e.Handled = true; Kaydet([.. _b.Ayarlar.Simdiki.OzelIzgara.Where(x => x != a)]); };
            _tuval.Children.Add(k);
        }
    }

    private void Cizgi(double x, double y, double en, double boy)
    {
        var r = new Border { Width = en, Height = boy, Background = Palet.OrtuFircasi(26), IsHitTestVisible = false };
        Canvas.SetLeft(r, x);
        Canvas.SetTop(r, y);
        _tuval.Children.Add(r);
    }

    private Border Kutu(IzgaraAlani a, byte koyuluk)
    {
        var v = Palet.Tek.Vurgu;
        var k = new Border { Kose = 8, Width = (a.Sag - a.Sol) * _tuval.Width - 6, Height = (a.Alt - a.Ust) * _tuval.Height - 6, Background = new SolidColorBrush(Color.FromArgb(koyuluk, v.R, v.G, v.B)), BorderBrush = new SolidColorBrush(v), BorderThickness = new Thickness(2) };
        Canvas.SetLeft(k, a.Sol * _tuval.Width + 3);
        Canvas.SetTop(k, a.Ust * _tuval.Height + 3);
        return k;
    }
}

/// <summary>Tek tuşla uygulamaları açar, yerlerine dizer, temayı ve sesi değiştirir. Ctrl+Alt+Shift+1 ile 9 arası ilk dokuz sahneyi kurar.</summary>
internal sealed class SahneModulu(Baglam baglam) : IModul
{
    private const int IlkKimlik = 0x7B20, Tus = 9;
    private static readonly TimeSpan Sabir = TimeSpan.FromSeconds(20);
    private readonly List<KisayolTusu> _tuslar = [];
    private DispatcherTimer? _bekleyen;
    private Func<IEnumerable<Komut.Komut>>? _komutlar;

    public void Baslat()
    {
        for (var i = 0; i < Tus; i++) if (KisayolTusu.CtrlAltShift(IlkKimlik + i, (uint)('1' + i)) is { } t) _tuslar.Add(t);
        ComponentDispatcher.ThreadFilterMessage += Geldi;
        baglam.KomutKaynaklari.Add(_komutlar = Komutlar);
    }

    public void Durdur()
    {
        _bekleyen?.Stop();
        ComponentDispatcher.ThreadFilterMessage -= Geldi;
        foreach (var t in _tuslar) t.Dispose();
        _tuslar.Clear();
        baglam.KomutKaynaklari.Remove(_komutlar!);
    }

    private IEnumerable<Komut.Komut> Komutlar()
    {
        yield return new("sahneler", Dil.C("Sahneler"), "\uE7F4", () => AracPenceresi.Goster(() => new SahnePenceresi(baglam)));
        foreach (var s in baglam.Yan.Veri.Sahneler) yield return new("sahne:" + s.Ad, Dil.B($"Sahneyi kur: {s.Ad}"), "\uE7F4", () => Kur(s));
    }

    private void Geldi(ref MSG i, ref bool islendi)
    {
        var n = (int)i.wParam - IlkKimlik;
        if (i.message != KisayolTusu.Ileti || n is < 0 or >= Tus) return;
        islendi = true;
        if (baglam.Yan.Veri.Sahneler.ElementAtOrDefault(n) is { } s) Kur(s);
        else baglam.AdadaGoster(Dil.B($"{n + 1}. sahne henüz yok"));
    }

    private void Kur(Sahne s)
    {
        _bekleyen?.Stop();
        baglam.Ayarlar.Degistir(a =>
        {
            if (s.Tema is { } t) a.Tema = t;
            if (s.DockProfili is { } p) DockDuzeni.ProfilSec(a, p);
        });
        if (s.Ses is { } n) baglam.KomutCalistir($"ses:{n}");
        var acik = IzgaraModulu.Pencereler(baglam);
        foreach (var y in s.Acilacaklar(acik.Select(p => p.Yol)))
            if (y.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase)) DockEkleri.Ac("explorer.exe", $"\"{y}\""); else DockEkleri.Ac(y);

        var kalan = s.Pencereler.ToList();
        var yerlesen = new HashSet<nint>();
        var onceki = acik.Select(p => p.Tutamac).ToHashSet();
        var bitis = DateTime.UtcNow + Sabir;
        Diz();
        if (kalan.Count == 0) { baglam.AdadaGoster(Dil.B($"{s.Ad} hazır")); return; }
        _bekleyen = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _bekleyen.Tick += (_, _) =>
        {
            Diz();
            if (kalan.Count > 0 && DateTime.UtcNow < bitis) return;
            _bekleyen!.Stop();
            baglam.AdadaGoster(kalan.Count == 0 ? Dil.B($"{s.Ad} hazır") : Dil.B($"{s.Ad} kuruldu, {kalan.Count} pencere açılmadı"));
        };
        _bekleyen.Start();

        void Diz()
        {
            var simdi = IzgaraModulu.Pencereler(baglam);
            // Açılış resmi gibi hemen kapanan pencere yerleştirilmesin diye bir önceki bakışta da görülmüş olmalı.
            var adaylar = simdi.Where(p => onceki.Contains(p.Tutamac) && !yerlesen.Contains(p.Tutamac)).ToList();
            var e = Izgara.Eslestir(kalan, [.. adaylar.Select(p => (p.Yol, p.Baslik))]);
            for (var i = kalan.Count - 1; i >= 0; i--)
            {
                if (e[i] < 0) continue;
                var (y, p) = (kalan[i], adaylar[e[i]].Tutamac);
                PencereDuzeni.Yerlestir(p, new Dikdortgen(y.Sol, y.Ust, y.Sag, y.Alt));
                if (y.Kapli) PencereDuzeni.Kapla(p);
                yerlesen.Add(p);
                kalan.RemoveAt(i);
            }
            onceki = simdi.Select(p => p.Tutamac).ToHashSet();
        }
    }
}

internal sealed class SahnePenceresi : AracPenceresi
{
    private readonly Baglam _b;
    public SahnePenceresi(Baglam b) : base(Dil.C("Tidebar sahneleri"), 580, 640) { _b = b; Yaz(); }

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Sahneler"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Sahne; uygulamaları açar, pencereleri yerine dizer, temayı ve sesi değiştirir. İlk dokuzu Ctrl+Alt+Shift ve sıra numarasıyla da kurulur. Uygulamanın içinde açık olan belge veya sekme hatırlanmaz."), soluk: true));
        var l = _b.Yan.Veri.Sahneler;
        foreach (var (s, i) in l.Select((s, i) => (s, i)).ToList())
        {
            var alt = string.Join(", ", ((string?[])[Dil.B($"{s.Pencereler.Count} pencere"), s.Tema is { } tm ? Tema.GorunenAd(tm) : null, s.Ses is { } n ? Dil.B($"ses %{n}") : null, s.DockProfili is { } p ? Dil.B($"dock {Dil.C(p)}") : null]).Where(x => x is not null));
            Liste.Children.Add(Kart(Satir(i < 9 ? $"{i + 1}. {s.Ad}" : s.Ad, alt, null, null, Dugme(Dil.C("Kur"), () => { _b.KomutCalistir("sahne:" + s.Ad); }),
                Simge("\uE74D", Dil.B($"Sahneyi sil: {s.Ad}"), () =>
                {
                    if (MessageBox.Show(this, Dil.B($"\"{s.Ad}\" sahnesi silinsin mi?"), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    _b.Yan.Degistir(v => v.Sahneler.Remove(s));
                    Yaz();
                }))));
        }
        if (l.Count == 0) Liste.Children.Add(new Bos("\uE7F4", Dil.C("Masanı istediğin gibi diz, sonra aşağıdan bir ad verip kaydet.")));

        var ad = Kutu(Dil.C("Sahnenin adı"));
        var tema = Secenek(Dil.B($"Temayı da değiştir ({Tema.GorunenAd(_b.Ayarlar.Simdiki.Tema)})"));
        var ses = Ses.Oku() is { } d ? Secenek(Dil.B($"Sesi de değiştir (%{d.Duzey * 100:0})")) : null;
        var profil = _b.Ayarlar.Simdiki.DockProfili is { Length: > 0 } dp ? dp : DockDuzeni.Genel;
        var dock = Secenek(Dil.B($"Dock'u da değiştir ({Dil.C(profil)})"));
        Liste.Children.Add(Kart(Dikey([Yazi(Dil.C("Şu anki masayı sahne yap"), 13, kalin: true), Ipuclu(ad, Dil.C("Adı, örnek: Ders")), tema, .. ses is null ? (UIElement[])[] : [ses], dock, Dugme(Dil.C("Kaydet"), () =>
        {
            var isim = ad.Text.Trim();
            var yerler = DuzenModulu.Yerler(_b);
            if (isim.Length == 0 || yerler.Count == 0) { _b.AdadaGoster(isim.Length == 0 ? Dil.C("Sahneye bir ad ver") : Dil.C("Açık pencere yok")); return; }
            var yeni = new Sahne(isim, yerler, tema.IsChecked == true ? _b.Ayarlar.Simdiki.Tema : null, ses?.IsChecked == true && Ses.Oku() is { } o ? (int)Math.Round(o.Duzey * 100) : null, dock.IsChecked == true ? profil : null);
            _b.Yan.Degistir(v => { var i = v.Sahneler.FindIndex(s => s.Ad == isim); if (i < 0) v.Sahneler.Add(yeni); else v.Sahneler[i] = yeni; });
            Yaz();
        })])));
    }

    private static CheckBox Secenek(string ad) => new() { Content = ad, Foreground = Kaynak<Brush>("Metin"), Margin = new Thickness(2, 4, 0, 4), VerticalContentAlignment = VerticalAlignment.Center };
}
