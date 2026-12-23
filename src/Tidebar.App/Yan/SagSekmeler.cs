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
    public IReadOnlyList<YanSekme> Sag =>
    [
        new("sag-widget", "\uF246", "Pano", Widgetlar),
        new("sag-sohbet", "\uE8BD", "Yapay zekâ sohbeti", Sohbet),
        new("sag-not", "\uE70B", "Yapışkan notlar", YapiskanNotlar),
        new("sag-aliskanlik", "\uE9D5", "Alışkanlıklar", Aliskanliklar),
        new("sag-kelime", "\uE8C1", "İngilizce kelimeler", KelimeSekmesi),
        new("sag-ses", "\uE767", "Ortam sesleri", OrtamSesleri),
        new("sag-ekran", "\uE7F4", "Ekran araçları", EkranAraclari),
    ];

    private static readonly (string Tur, string Ad)[] WidgetTurleri =
        [("saat", "Saat"), ("sistem", "Sistem"), ("gun", "Yaklaşan gün"), ("is", "Yapılacaklar"), ("kelime", "Kelime"), ("doviz", "Döviz"), ("aliskanlik", "Alışkanlıklar"), ("ders", "Sıradaki ders")];

    private FrameworkElement Widgetlar()
    {
        const double Sutun = 178, Satir = 84;
        var alan = new WrapPanel { Width = Sutun * 2 + 2 };
        void Yaz()
        {
            alan.Children.Clear();
            foreach (var w in D.Veri.Widgetlar.ToList())
            {
                var kart = Kart(Widget(w.Tur, w));
                (kart.Width, kart.Height, kart.Margin) = (Sutun * w.En - 8, Satir * w.Boy - 8, new Thickness(0, 0, 8, 8));
                var tutamac = new Thumb { Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 10, 10), Cursor = System.Windows.Input.Cursors.SizeNWSE, ToolTip = "Boyutlandırmak için çek" };
                tutamac.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Grid Background='Transparent'><Path Data='M4,14 L14,4 M9,14 L14,9' Stroke='#88FFFFFF' StrokeThickness='1.5' /></Grid></ControlTemplate>");
                double dx = 0, dy = 0;
                tutamac.DragDelta += (_, e) => { dx += e.HorizontalChange; dy += e.VerticalChange; (kart.Width, kart.Height) = (Math.Clamp(Sutun * w.En - 8 + dx, 120, Sutun * 2 - 8), Math.Clamp(Satir * w.Boy - 8 + dy, 60, Satir * 4 - 8)); };
                tutamac.DragCompleted += (_, _) => { D.Degistir(_ => { w.En = Math.Clamp((int)Math.Round((kart.Width + 8) / Sutun), 1, 2); w.Boy = Math.Clamp((int)Math.Round((kart.Height + 8) / Satir), 1, 4); }); Yaz(); };
                var g = new Grid { Children = { kart, tutamac } };
                var m = new ContextMenu();
                DockAlani.DockEkleri.Ekle(m, "Yukarı taşı", () => Tasi(w, -1));
                DockAlani.DockEkleri.Ekle(m, "Aşağı taşı", () => Tasi(w, 1));
                DockAlani.DockEkleri.Ekle(m, "Kaldır", () => { D.Degistir(v => v.Widgetlar.Remove(w)); Yaz(); });
                g.ContextMenu = m;
                alan.Children.Add(g);
            }
            var eklenebilir = WidgetTurleri.Where(t => !D.Veri.Widgetlar.Exists(w => w.Tur == t.Tur)).ToList();
            if (eklenebilir.Count == 0) return;
            alan.Children.Add(Dugme("Ekle", () =>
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

    private FrameworkElement Widget(string tur, WidgetYeri w)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        switch (tur)
        {
            case "saat":
                var (saat, gun) = (Yazi("", w.En == 2 ? 30 : 22, kalin: true), Yazi("", 12, soluk: true));
                var s = Dikey(saat, gun);
                Periyodik(s, TimeSpan.FromSeconds(1), () => (saat.Text, gun.Text) = (DateTime.Now.ToString("HH:mm"), DateTime.Now.ToString("d MMMM dddd")));
                return s;
            case "sistem":
                var (cpu, ram) = (Yazi("İşlemci", 13), Yazi("Bellek", 13));
                var p = Dikey(cpu, ram);
                SistemOlcer? olcer = null;
                p.Unloaded += (_, _) => { olcer?.Dispose(); olcer = null; };
                Periyodik(p, TimeSpan.FromSeconds(2), () => { var o = (olcer ??= new SistemOlcer()).Oku(); (cpu.Text, ram.Text) = (o.Cpu is { } c ? $"İşlemci %{c:0}" : "İşlemci ölçülüyor", $"Bellek %{100.0 * o.BellekDolu / Math.Max(1, o.BellekToplam):0}"); });
                return p;
            case "gun":
                return baglam.Notlar.Gunler.FirstOrDefault(g => g.Tarih >= bugun) is { } yakin
                    ? Dikey(Yazi(Notlar.Kalan(yakin.Tarih, bugun), 20, kalin: true), Yazi(yakin.Ad, 12, soluk: true)) : Uzun("Yaklaşan gün yok. Adanın notlar sekmesinden ekle.", soluk: true);
            case "is":
                var isler = new StackPanel();
                void IsYaz()
                {
                    isler.Children.Clear();
                    foreach (var i in baglam.Notlar.Isler.Where(i => !i.Bitti))
                    {
                        var k = new CheckBox { Content = Uzun(i.Metin), Foreground = Kaynak<Brush>("Metin"), Margin = new Thickness(0, 0, 0, 5), VerticalContentAlignment = VerticalAlignment.Center };
                        k.Checked += (_, _) => { baglam.Notlar.IsCevir(i); Dispatcher.CurrentDispatcher.InvokeAsync(IsYaz); };
                        isler.Children.Add(k);
                    }
                    if (isler.Children.Count == 0) isler.Children.Add(Uzun("Yapılacak iş yok, keyfine bak.", soluk: true));
                }
                IsYaz();
                return Kaydir(isler);
            case "kelime":
                var kel = Kelimeler.Gunun(bugun)[0];
                return Dikey(Yazi(kel.Ingilizce, 17, kalin: true), Uzun($"{kel.Turkce}. {kel.Ornek}", 12, soluk: true));
            case "doviz":
                var kurlar = Uzun("Yükleniyor...", 12.5);
                kurlar.Loaded += async (_, _) => kurlar.Text = await Kurlar();
                return kurlar;
            case "aliskanlik":
                return Kaydir(Dikey([.. D.Veri.Aliskanliklar.Select(a => Yazi($"{(a.Gunler.Contains(bugun) ? "✓" : "○")} {a.Ad}")), .. D.Veri.Aliskanliklar.Count == 0 ? [Uzun("Alışkanlık eklenmedi", soluk: true)] : Array.Empty<UIElement>()]));
            case "ders":
                return DersProgrami.Siradaki(D.Veri.Dersler, DateTime.Now) is { } d ? Dikey(Yazi(d.Ders.Ad, 15, kalin: true), Yazi($"{(d.Suruyor ? "Sürüyor, bitiş" : d.Bas.ToString("dddd"))} {(d.Suruyor ? d.Ders.Bit : d.Ders.Bas):HH:mm}", 12, soluk: true)) : Uzun("Ders eklenmedi", soluk: true);
            default: return Yazi("");
        }
    }

    /// <summary>Öğe ekrandayken çağrılır, gidince durur.</summary>
    private static void Periyodik(FrameworkElement e, TimeSpan aralik, Action i)
    {
        var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = aralik };
        t.Tick += (_, _) => i();
        e.Loaded += (_, _) => { i(); t.Start(); };
        e.Unloaded += (_, _) => t.Stop();
    }

    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 100_000 };
    private static (string Metin, DateTime An)? s_kur;
    private static async Task<string> Kurlar()
    {
        if (s_kur is { } k && DateTime.UtcNow - k.An < TimeSpan.FromHours(3)) return k.Metin;
        try
        {
            if (Doviz.Oku(await Istemci.GetStringAsync(Doviz.Adres)) is not { } d) return "Kurlar okunamadı";
            var m = string.Join("\n", d.Kurlar.Select(x => $"{x.Kod} {x.Lira:0.00} TL"));
            s_kur = (m, DateTime.UtcNow);
            return m;
        }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException) { return "Kurlar alınamadı"; }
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
            if (_konusma.Count == 0) liste.Children.Add(Uzun(baglam.Gemini.AnahtarVar ? "Yazdığın ve seçtiğin metinler Gemini'ye gider. Konuşma diske yazılmaz." : "Önce Claude ve Gemini panelinden Gemini anahtarını ekle.", soluk: true));
            foreach (var (ben, metin) in _konusma)
            {
                var k = new TextBox { Text = metin, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Kaynak<Brush>("Metin"), Boy = 13 };
                var b = Kart(k);
                (b.HorizontalAlignment, b.MaxWidth) = (ben ? HorizontalAlignment.Right : HorizontalAlignment.Left, 320);
                if (ben) b.Background = new SolidColorBrush(Color.FromArgb(60, 94, 234, 212));
                liste.Children.Add(b);
            }
            if (mesgul) liste.Children.Add(Yazi("Yazıyor...", 12, soluk: true));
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
        var kutu = Kutu("Gemini'ye yaz", async k =>
        {
            var soru = k.Text.Trim();
            if (soru.Length == 0 || mesgul) return;
            k.Clear();
            await Gonder(GeminiProtokolu.Sor, soru, SohbetMetni.Kur(_konusma, soru));
        });
        var panodan = new WrapPanel();
        if (baglam.Bayrak("pano-ai"))
        {
            panodan.Children.Add(Uzun("Panodaki metinle:", 12, soluk: true));
            panodan.Margin = new Thickness(0, 4, 0, 0);
            foreach (var i in GeminiProtokolu.Isler.Skip(1))
                panodan.Children.Add(Dugme(i.Ad, async () =>
                {
                    var m = Clipboard.ContainsText() ? Clipboard.GetText() : "";
                    if (m.Trim().Length == 0) { baglam.AdadaGoster("Panoda metin yok"); return; }
                    await Gonder(i, $"{i.Ad}: {(m.Length > 200 ? m[..200] + "..." : m)}", m);
                }));
        }
        Yaz();
        var alt = Dikey(panodan, Ipuclu(kutu, "Bir şey sor, Enter gönderir"), Dugme("Konuşmayı temizle", () => { _konusma.Clear(); Yaz(); }));
        DockPanel.SetDock(alt, Dock.Bottom);
        return new DockPanel { Children = { alt, kaydir } };
    }

    private FrameworkElement YapiskanNotlar()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            liste.Children.Add(Dugme("Yeni yapışkan not", () => { baglam.YapiskanEkle?.Invoke(); Yaz(); }));
            foreach (var n in D.Veri.YapiskanNotlar)
                liste.Children.Add(Satir(n.Metin.Trim() is { Length: > 0 } m ? m.Split('\n')[0] : "Boş not", null, () => { baglam.YapiskanGoster?.Invoke(n); panel()?.Kapan(); }));
            liste.Children.Add(Uzun("Notlar masaüstünde durur, sürükleyip boyutlandırabilirsin.", soluk: true));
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
                    var d = new Button { Style = Kaynak<Style>("SimgeDugmesi"), Width = 40, Height = 34, ToolTip = g.ToString("d MMMM dddd"), Content = new Border { Width = 34, Height = 28, Kose = 8, Background = dolu ? Kaynak<Brush>("Vurgu") : Gorsel.Palet.OrtuFircasi(36), Child = new TextBlock { Text = g.ToString("ddd"), Boy = 11, Foreground = dolu ? Kaynak<Brush>("Zemin") : Kaynak<Brush>("Metin"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } } };
                    System.Windows.Automation.AutomationProperties.SetName(d, $"{a.Ad}, {g:d MMMM}{(dolu ? ", yapıldı" : "")}");
                    d.Click += (_, _) => { D.Degistir(_ => a.Cevir(g)); baglam.OlayBildir("aliskanlik"); Yaz(); };
                    gunler.Children.Add(d);
                }
                var sil = Simge("\uE711", $"Sil: {a.Ad}", () => { D.Degistir(v => v.Aliskanliklar.Remove(a)); Yaz(); }, 24);
                DockPanel.SetDock(sil, Dock.Right);
                liste.Children.Add(Kart(Dikey(new DockPanel { Children = { sil, Yazi($"{a.Ad}, {a.Seri(bugun)} günlük seri", 13.5, kalin: true) } }, gunler)));
            }
            if (D.Veri.Aliskanliklar.Count == 0) liste.Children.Add(Uzun("Takip etmek istediğin alışkanlığı yaz, örneğin 30 dakika okuma.", soluk: true));
        }
        var kutu = Kutu("Alışkanlık ekle", k => { if (k.Text.Trim() is { Length: > 0 and < 80 } a) { D.Degistir(v => v.Aliskanliklar.Add(new Aliskanlik { Ad = a })); k.Clear(); Yaz(); } });
        Yaz();
        var ust = Ipuclu(kutu, "Yeni alışkanlık, Enter ekler");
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
        liste.Children.Add(Uzun("Her gün beş yeni kelime. Anlamını görmek için tıkla.", soluk: true));
        return Kaydir(liste);
    }

    private static double s_ortamDuzeyi = 0.4;
    private FrameworkElement OrtamSesleri()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            foreach (var (t, ad) in ((OrtamSesi, string)[])[(OrtamSesi.Yagmur, "Yağmur"), (OrtamSesi.Dalga, "Deniz"), (OrtamSesi.Ruzgar, "Rüzgâr"), (OrtamSesi.Ugultu, "Derin uğultu"), (OrtamSesi.BeyazGurultu, "Beyaz gürültü")])
                liste.Children.Add(Satir(ad, Sesler.Ortam == t ? "Çalıyor" : null, () => { _ = Sesler.OrtamCal(Sesler.Ortam == t ? null : t, s_ortamDuzeyi); Yaz(); }, null, Yazi(Sesler.Ortam == t ? "■" : "▶", 14)));
            var d = new Slider { Maximum = 1, Value = s_ortamDuzeyi, SmallChange = 0.02, LargeChange = 0.1, Margin = new Thickness(8, 10, 8, 0) };
            System.Windows.Automation.AutomationProperties.SetName(d, "Ortam sesi düzeyi");
            d.ValueChanged += (_, e) => Sesler.OrtamDuzeyi(s_ortamDuzeyi = e.NewValue);
            liste.Children.Add(d);
        }
        Yaz();
        return Kaydir(liste);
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
            Ekle("ekran-goruntu", "Ekran görüntüsü", "Alan seç, kopyalanır ve kaydedilir", e.Goruntu);
            Ekle("ekran-kayit", e.Kaydediyor ? "Kaydı durdur" : "Ekran kaydı", "Seçtiğin alanın sessiz videosu", e.Kayit);
            Ekle("ekran-renk", "Renk seçici", "Tıkladığın rengin kodu kopyalanır", e.Renk);
            Ekle("ekran-ocr", "Ekrandan metin al", "Seçtiğin alandaki yazı kopyalanır, bilgisayarda çözülür", e.Oku);
            Ekle("ekran-sor", "Ekrandan yapay zekâya sor", "Seçtiğin alandaki yazı Gemini'ye gider, resim gitmez", async () =>
            {
                if (await e.Metin() is not { } m) return;
                var (_, yanit) = await baglam.Gemini.Calistir(new GeminiIsi("Ekranı açıkla", "Ekrandan alınan metni Türkçe açıkla. İçinde soru varsa yanıtla."), m, "ekran");
                _konusma.Add((true, m)); _konusma.Add((false, yanit));
                _acilacak?.Invoke();
            });
            if (liste.Children.Count == 0) liste.Children.Add(Uzun("Ekran araçları kapalı gelir. İstediklerini ayarların Modüller bölümünden aç.", soluk: true));
        };
        return Kaydir(liste);
    }

    private readonly Action? _acilacak = () => baglam.SagPanel?.Invoke("sag-sohbet");
}
