using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Yan;

internal sealed partial class YanSekmeler
{
    private IReadOnlyList<YanSekme> Sag =>
    [
        new("sag-widget", "\uF246", Dil.C("Pano"), Widgetlar),
        new("sag-sohbet", "\uE8BD", Dil.C("Yapay zekâ sohbeti"), Sohbet),
        new("sag-not", "\uE70B", Dil.C("Notlar ve çizim"), () => Gorsel.Tasima.Hedef(YapiskanNotlar(), m => baglam.YapiskanMetin is { } y && y(m))),
        new("sag-aliskanlik", "\uE9D5", Dil.C("Alışkanlıklar"), Aliskanliklar),
        new("sag-kelime", "\uE8C1", Dil.C("İngilizce kelimeler"), KelimeSekmesi),
        new("sag-ses", "\uE767", Dil.C("Ortam sesleri"), OrtamSesleri),
        new("sag-ekran", "\uE7F4", Dil.C("Ekran araçları"), EkranAraclari),
    ];

        private FrameworkElement Widgetlar()
    {
        // Panel genişleyince kutular da genişler; 44, panelin kenar boşluklarıdır.
        const double Satir = 84;
        var Sutun = Math.Floor((Math.Clamp(baglam.Ayarlar.Simdiki.PanelEni, Core.Ayar.Ayarlar.EnAzPanelEni, Core.Ayar.Ayarlar.EnCokPanelEni) - 44) / 2.0);
        var alan = new WrapPanel { Width = Sutun * 2 + 2 };
        void Yaz()
        {
            alan.Children.Clear();
            foreach (var w in D.Veri.Widgetlar.ToList())
            {
                var kart = Kart(WidgetIcerigi.Olustur(baglam, w.Tur, w.En == 2));
                (kart.Width, kart.Height, kart.Margin) = (Sutun * w.En - 8, Satir * w.Boy - 8, new Thickness(0, 0, 8, 8));
                var tutamac = new Thumb { Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 10, 10), Cursor = System.Windows.Input.Cursors.SizeNWSE, ToolTip = Dil.C("Boyutlandırmak için çek") };
                tutamac.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Grid Background='Transparent'><Path Data='M4,14 L14,4 M9,14 L14,9' Stroke='#88FFFFFF' StrokeThickness='1.5' /></Grid></ControlTemplate>");
                double dx = 0, dy = 0;
                tutamac.DragDelta += (_, e) => { dx += e.HorizontalChange; dy += e.VerticalChange; (kart.Width, kart.Height) = (Math.Clamp(Sutun * w.En - 8 + dx, 120, Sutun * 2 - 8), Math.Clamp(Satir * w.Boy - 8 + dy, 60, Satir * 4 - 8)); };
                tutamac.DragCompleted += (_, _) => { D.Degistir(_ => { w.En = Math.Clamp((int)Math.Round((kart.Width + 8) / Sutun), 1, 2); w.Boy = Math.Clamp((int)Math.Round((kart.Height + 8) / Satir), 1, 4); }); Yaz(); };
                var g = new Grid { Children = { kart, tutamac } };
                var m = new ContextMenu();
                DockAlani.DockEkleri.Ekle(m, Dil.C("Yukarı taşı"), () => Tasi(w, -1));
                DockAlani.DockEkleri.Ekle(m, Dil.C("Aşağı taşı"), () => Tasi(w, 1));
                DockAlani.DockEkleri.Ekle(m, Dil.C("Kaldır"), () => { D.Degistir(v => v.Widgetlar.Remove(w)); Yaz(); });
                g.ContextMenu = m;
                alan.Children.Add(g);
            }
            var eklenebilir = WidgetIcerigi.Turler.Where(t => !D.Veri.Widgetlar.Exists(w => w.Tur == t.Tur)).ToList();
            if (eklenebilir.Count == 0) return;
            alan.Children.Add(Dugme(Dil.C("Ekle"), () =>
            {
                var m = new ContextMenu();
                foreach (var t in eklenebilir) DockAlani.DockEkleri.Ekle(m, t.Ad, () => { D.Degistir(v => v.Widgetlar.Add(new WidgetYeri { Tur = t.Tur })); Yaz(); });
                m.IsOpen = true;
            }));
        }
        void Tasi(WidgetYeri w, int yon)
        {
            D.Degistir(v => { var i = v.Widgetlar.IndexOf(w); var y = Math.Clamp(i + yon, 0, v.Widgetlar.Count - 1); v.Widgetlar.RemoveAt(i); v.Widgetlar.Insert(y, w); });
            Yaz();
        }
        Yaz();
        return Kaydir(alan);
    }

    private readonly List<(bool Ben, string Metin)> _konusma = [];

    private FrameworkElement Sohbet()
    {
        var liste = new StackPanel();
        var kaydir = Kaydir(liste);
        var mesgul = false;
        void Yaz()
        {
            liste.Children.Clear();
            if (_konusma.Count == 0) liste.Children.Add(Uzun(baglam.Gemini.AnahtarVar ? Dil.C("Yazdığın ve seçtiğin metinler Gemini'ye gider. Konuşma diske yazılmaz.") : Dil.C("Önce Claude ve Gemini panelinden Gemini anahtarını ekle."), soluk: true));
            foreach (var (ben, metin) in _konusma)
            {
                var k = new TextBox { Text = metin, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Kaynak<Brush>("Metin"), Boy = 13 };
                var b = Kart(k);
                (b.HorizontalAlignment, b.MaxWidth) = (ben ? HorizontalAlignment.Right : HorizontalAlignment.Left, 320);
                if (ben) b.Background = new SolidColorBrush(Color.FromArgb(60, 94, 234, 212));
                liste.Children.Add(b);
            }
            if (mesgul) liste.Children.Add(Yazi(Dil.C("Yazıyor..."), 12, soluk: true));
            kaydir.ScrollToEnd();
        }
        async Task Gonder(GeminiIsi i, string gosterilen, string istek)
        {
            if (mesgul || istek.Trim().Length == 0) return;
            mesgul = true;
            _konusma.Add((true, gosterilen));
            Yaz();
            var (_, yanit) = await baglam.Gemini.Calistir(i, istek, "sohbet");
            mesgul = false;
            _konusma.Add((false, yanit));
            Yaz();
        }
        var kutu = Kutu(Dil.C("Gemini'ye yaz"), async k =>
        {
            var soru = k.Text.Trim();
            if (soru.Length == 0 || mesgul) return;
            k.Clear();
            await Gonder(GeminiProtokolu.Sor, soru, SohbetMetni.Kur(_konusma, soru));
        });
        var panodan = new WrapPanel();
        if (baglam.Bayrak("pano-ai"))
        {
            panodan.Children.Add(Uzun(Dil.C("Panodaki metinle:"), 12, soluk: true));
            panodan.Margin = new Thickness(0, 4, 0, 0);
            foreach (var i in GeminiProtokolu.Isler.Skip(1))
                panodan.Children.Add(Dugme(i.Ad, async () =>
                {
                    var m = Clipboard.ContainsText() ? Clipboard.GetText() : "";
                    if (m.Trim().Length == 0) { baglam.AdadaGoster(Dil.C("Panoda metin yok")); return; }
                    await Gonder(i, $"{i.Ad}: {(m.Length > 200 ? m[..200] + "..." : m)}", m);
                }));
        }
        Yaz();
        var alt = Dikey(panodan, Ipuclu(kutu, Dil.C("Bir şey sor, Enter gönderir")), Dugme(Dil.C("Konuşmayı temizle"), () => { _konusma.Clear(); Yaz(); }));
        DockPanel.SetDock(alt, Dock.Bottom);
        return new DockPanel { Children = { alt, kaydir } };
    }

    private FrameworkElement YapiskanNotlar()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            liste.Children.Add(Sarmal(
                Dugme(Dil.C("Yeni yapışkan not"), () => { baglam.YapiskanEkle?.Invoke(); Yaz(); }),
                Dugme(Dil.C("Not defteri"), () => { panel()?.Kapan(); baglam.KomutCalistir("defter"); }),
                Dugme("Kanban", () => { panel()?.Kapan(); baglam.KomutCalistir("kanban"); }),
                Dugme(Dil.C("Çizim tahtası"), () => { panel()?.Kapan(); baglam.KomutCalistir("cizim"); })));
            foreach (var n in D.Veri.YapiskanNotlar)
                liste.Children.Add(Satir(n.Metin.Trim() is { Length: > 0 } m ? m.Split('\n')[0] : Dil.C("Boş not"), null, () => { baglam.YapiskanGoster?.Invoke(n); panel()?.Kapan(); }));
            liste.Children.Add(Uzun(Dil.C("Notlar masaüstünde durur, sürükleyip boyutlandırabilirsin."), soluk: true));
        }
        liste.Loaded += (_, _) => Yaz();
        return Kaydir(liste);
    }

    private FrameworkElement Aliskanliklar()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            var bugun = DateOnly.FromDateTime(DateTime.Now);
            foreach (var a in D.Veri.Aliskanliklar)
            {
                var gunler = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 7, 0, 0) };
                for (var i = 6; i >= 0; i--)
                {
                    var g = bugun.AddDays(-i);
                    var dolu = a.Gunler.Contains(g);
                    var d = new Button { Style = Kaynak<Style>("SimgeDugmesi"), Width = 40, Height = 34, ToolTip = g.ToString(Dil.GunBicimi), Content = new Border { Width = 34, Height = 28, Kose = 8, Background = dolu ? Kaynak<Brush>("Vurgu") : Gorsel.Palet.OrtuFircasi(36), Child = new TextBlock { Text = g.ToString("ddd"), Boy = 11, Foreground = dolu ? Kaynak<Brush>("Zemin") : Kaynak<Brush>("Metin"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } } };
                    System.Windows.Automation.AutomationProperties.SetName(d, $"{a.Ad}, {g:d MMMM}{(dolu ? Dil.C(", yapıldı") : "")}");
                    d.Click += (_, _) => { D.Degistir(_ => a.Cevir(g)); baglam.OlayBildir("aliskanlik"); Yaz(); };
                    gunler.Children.Add(d);
                }
                var sil = Simge("\uE711", Dil.B($"Sil: {a.Ad}"), () => { D.Degistir(v => v.Aliskanliklar.Remove(a)); Yaz(); }, 24);
                DockPanel.SetDock(sil, Dock.Right);
                liste.Children.Add(Kart(Dikey(new DockPanel { Children = { sil, Yazi(Dil.B($"{a.Ad}, {a.Seri(bugun)} günlük seri"), 13.5, kalin: true) } }, gunler)));
            }
            if (D.Veri.Aliskanliklar.Count == 0) liste.Children.Add(Uzun(Dil.C("Takip etmek istediğin alışkanlığı yaz, örneğin 30 dakika okuma."), soluk: true));
        }
        var kutu = Kutu(Dil.C("Alışkanlık ekle"), k => { if (k.Text.Trim() is { Length: > 0 and < 80 } a) { D.Degistir(v => v.Aliskanliklar.Add(new Aliskanlik { Ad = a })); k.Clear(); Yaz(); } });
        Yaz();
        var ust = Ipuclu(kutu, Dil.C("Yeni alışkanlık, Enter ekler"));
        DockPanel.SetDock(ust, Dock.Top);
        return new DockPanel { Children = { ust, Kaydir(liste) } };
    }

    private FrameworkElement KelimeSekmesi()
    {
        var liste = new StackPanel();
        foreach (var k in Kelimeler.Gunun(DateOnly.FromDateTime(DateTime.Now)))
        {
            // Önce kendin hatırla: anlamı tıklayınca görünür.
            var anlam = Uzun($"{k.Turkce}\n{k.Ornek}", 13);
            anlam.Visibility = Visibility.Collapsed;
            var d = new Button { Style = Kaynak<Style>("SatirDugmesi"), Content = Dikey(Yazi(k.Ingilizce, 17, kalin: true), anlam) };
            System.Windows.Automation.AutomationProperties.SetName(d, k.Ingilizce);
            d.Click += (_, _) => anlam.Visibility = anlam.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            liste.Children.Add(Kart(d));
        }
        liste.Children.Add(Uzun(Dil.C("Her gün beş yeni kelime. Anlamını görmek için tıkla."), soluk: true));
        return Kaydir(liste);
    }

    private FrameworkElement OrtamSesleri()
    {
        var liste = new StackPanel();
        var ad = Kutu(Dil.C("Karışımın adı"));
        void Yaz()
        {
            liste.Children.Clear();
            foreach (var (t, isim) in ((OrtamSesi, string)[])[(OrtamSesi.Yagmur, Dil.C("Yağmur")), (OrtamSesi.Dalga, Dil.C("Deniz")), (OrtamSesi.Ruzgar, Dil.C("Rüzgâr")), (OrtamSesi.Ugultu, Dil.C("Derin uğultu")), (OrtamSesi.BeyazGurultu, Dil.C("Beyaz gürültü"))])
            {
                var d = new Slider { Maximum = 1, Value = Sesler.OrtamDuzeyi(t), SmallChange = 0.02, LargeChange = 0.1, Width = 190, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
                System.Windows.Automation.AutomationProperties.SetName(d, Dil.B($"{isim} düzeyi"));
                d.ValueChanged += (_, e) => Sesler.OrtamAyarla(t, e.NewValue);
                liste.Children.Add(Satir(isim, null, null, null, d));
            }
            liste.Children.Add(Uzun(Dil.C("Birden çok sesi açıp düzeylerini ayarla, sonra karışımı kaydet."), soluk: true));
            liste.Children.Add(Dugme(Dil.C("Hepsini sustur"), () => { Sesler.OrtamSustur(); Yaz(); }));
            var kaydet = Dugme(Dil.C("Kaydet"), Kaydet);
            DockPanel.SetDock(kaydet, Dock.Right);
            liste.Children.Add(Baslik(Dil.C("Karışımların")));
            foreach (var k in D.Veri.Karisimlar)
                liste.Children.Add(Satir(k.Ad, string.Join(", ", k.Duzeyler.Select(x => Dil.B($"{SesAdi(x.Key)} %{x.Value * 100:0}"))), () => { Sesler.OrtamKur(k.Duzeyler); Yaz(); }, null,
                    Simge("\uE711", Dil.B($"Sil: {k.Ad}"), () => { D.Degistir(v => v.Karisimlar.Remove(k)); Yaz(); }, 26)));
            (ad.Parent as Panel)?.Children.Clear();
            liste.Children.Add(new DockPanel { Margin = new Thickness(0, 8, 0, 0), Children = { kaydet, Ipuclu(ad, Dil.C("Karışımın adı")) } });
        }
        void Kaydet()
        {
            var duzeyler = Sesler.OrtamDuzeyleri;
            if (duzeyler.Count == 0) { baglam.AdadaGoster(Dil.C("Önce en az bir sesi aç")); return; }
            var isim = ad.Text.Trim() is { Length: > 0 } a ? a : Dil.B($"Karışım {D.Veri.Karisimlar.Count + 1}");
            D.Degistir(v => { v.Karisimlar.RemoveAll(k => k.Ad == isim); v.Karisimlar.Add(new SesKarisimi { Ad = isim, Duzeyler = duzeyler }); });
            ad.Clear();
            Yaz();
        }
        liste.Loaded += (_, _) => Yaz();
        return Kaydir(liste);

        static string SesAdi(OrtamSesi s) => s switch { OrtamSesi.Yagmur => Dil.C("yağmur"), OrtamSesi.Dalga => "deniz", OrtamSesi.Ruzgar => Dil.C("rüzgâr"), OrtamSesi.Ugultu => Dil.C("uğultu"), _ => Dil.C("gürültü") };
    }

    private FrameworkElement EkranAraclari()
    {
        var liste = new StackPanel();
        void Ekle(string modul, string ad, string aciklama, Func<Task> yap)
        {
            if (!baglam.Bayrak(modul)) return;
            liste.Children.Add(Satir(ad, aciklama, async () => { panel()?.Close(); await Task.Delay(180); await yap(); }));
        }
        liste.Loaded += (_, _) =>
        {
            liste.Children.Clear();
            var e = baglam.EkranAraclari;
            Ekle("ekran-goruntu", Dil.C("Ekran görüntüsü"), Dil.C("Alan seç, kopyalanır ve kaydedilir"), e.Goruntu);
            Ekle("ekran-kayit", e.Kaydediyor ? Dil.C("Kaydı durdur") : Dil.C("Ekran kaydı"), Dil.C("Seçtiğin alanın sessiz videosu"), e.Kayit);
            Ekle("ekran-renk", Dil.C("Renk seçici"), Dil.C("Tıkladığın rengin kodu kopyalanır"), e.Renk);
            Ekle("ekran-ocr", Dil.C("Ekrandan metin al"), Dil.C("Seçtiğin alandaki yazı kopyalanır, bilgisayarda çözülür"), e.Oku);
            Ekle("ekran-sor", Dil.C("Ekrandan yapay zekâya sor"), Dil.C("Seçtiğin alandaki yazı Gemini'ye gider, resim gitmez"), async () =>
            {
                if (await e.Metin() is not { } m) return;
                var (_, yanit) = await baglam.Gemini.Calistir(new GeminiIsi(Dil.C("Ekranı açıkla"), Dil.C("Ekrandan alınan metni Türkçe açıkla. İçinde soru varsa yanıtla.")), m, "ekran");
                _konusma.Add((true, m)); _konusma.Add((false, yanit));
                _acilacak?.Invoke();
            });
            if (liste.Children.Count == 0) liste.Children.Add(Uzun(Dil.C("Ekran araçları kapalı gelir. İstediklerini ayarların Modüller bölümünden aç."), soluk: true));
        };
        return Kaydir(liste);
    }

    private readonly Action? _acilacak = () => baglam.PanelSekmesiAc("sag-sohbet");
}
