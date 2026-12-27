using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Sağ paneldeki panonun ve masaüstü kutularının ortak içerikleri.</summary>
internal static class WidgetIcerigi
{
    private static readonly CultureInfo Tr = Dil.Kultur;
    public static readonly IReadOnlyList<(string Tur, string Ad)> Turler =
        [("saat", Dil.C("Saat")), ("takvim", Dil.C("Takvim")), ("hava", Dil.C("Hava durumu")), ("is", Dil.C("Yapılacaklar")), ("gun", Dil.C("Yaklaşan gün")), ("ders", Dil.C("Sıradaki ders")), ("sistem", Dil.C("Sistem")), ("aliskanlik", Dil.C("Alışkanlıklar")), ("kelime", Dil.C("Kelime")), ("doviz", Dil.C("Döviz"))];

    /// <param name="genis">İki sütunluk veya büyük kutu.</param>
    public static FrameworkElement Olustur(Baglam baglam, string tur, bool genis)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        switch (tur)
        {
            case "saat":
                var (saat, gun) = (Yazi("", genis ? 30 : 22, kalin: true), Yazi("", 12, soluk: true));
                var s = Dikey(saat, gun);
                Periyodik(s, TimeSpan.FromSeconds(1), () => (saat.Text, gun.Text) = (DateTime.Now.ToString("HH:mm"), DateTime.Now.ToString(Dil.GunBicimi)));
                return s;
            case "sistem":
                var (cpu, ram) = (Yazi(Dil.C("İşlemci"), 13), Yazi(Dil.C("Bellek"), 13));
                var p = Dikey(cpu, ram);
                SistemOlcer? olcer = null;
                var mesgul = false;
                p.Unloaded += async (_, _) =>
                {
                    while (mesgul) await Task.Delay(50);
                    olcer?.Dispose();
                    olcer = null;
                };
                // Sayaçları ilk kez açmak bir saniyeyi bulabiliyor; panel açılırken arayüzü bekletmesin.
                Periyodik(p, TimeSpan.FromSeconds(2), async () =>
                {
                    if (mesgul) return;
                    mesgul = true;
                    try
                    {
                        var o = await Task.Run(() => (olcer ??= new SistemOlcer()).Oku());
                        (cpu.Text, ram.Text) = (o.Cpu is { } c ? Dil.B($"İşlemci %{c:0}") : Dil.C("İşlemci ölçülüyor"), Dil.B($"Bellek %{100.0 * o.BellekDolu / Math.Max(1, o.BellekToplam):0}"));
                    }
                    finally { mesgul = false; }
                });
                return p;
            case "gun":
                return baglam.Notlar.Gunler.FirstOrDefault(g => g.Tarih >= bugun) is { } yakin
                    ? Dikey(Yazi(Notlar.Kalan(yakin.Tarih, bugun), 20, kalin: true), Yazi(yakin.Ad, 12, soluk: true)) : Uzun(Dil.C("Yaklaşan gün yok. Adanın notlar sekmesinden ekle."), soluk: true);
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
                    if (isler.Children.Count == 0) isler.Children.Add(Uzun(Dil.C("Yapılacak iş yok, keyfine bak."), soluk: true));
                }
                IsYaz();
                return Kaydir(isler);
            case "kelime":
                var kel = Kelimeler.Gunun(bugun)[0];
                return Dikey(Yazi(kel.Ingilizce, 17, kalin: true), Uzun($"{kel.Turkce}. {kel.Ornek}", 12, soluk: true));
            case "doviz":
                var kurlar = Uzun(Dil.C("Yükleniyor..."), 12.5);
                kurlar.Loaded += async (_, _) => kurlar.Text = await Kurlar();
                return kurlar;
            case "aliskanlik":
                return Kaydir(Dikey([.. baglam.Yan.Veri.Aliskanliklar.Select(a => Yazi($"{(a.Gunler.Contains(bugun) ? "✓" : "○")} {a.Ad}")), .. baglam.Yan.Veri.Aliskanliklar.Count == 0 ? [Uzun(Dil.C("Alışkanlık eklenmedi"), soluk: true)] : Array.Empty<UIElement>()]));
            case "ders":
                return DersProgrami.Siradaki(baglam.Yan.Veri.Dersler, DateTime.Now) is { } d ? Dikey(Yazi(d.Ders.Ad, 15, kalin: true), Yazi($"{(d.Suruyor ? Dil.C("Sürüyor, bitiş") : d.Bas.ToString("dddd"))} {(d.Suruyor ? d.Ders.Bit : d.Ders.Bas):HH:mm}", 12, soluk: true)) : Uzun(Dil.C("Ders eklenmedi"), soluk: true);
            case "takvim": return Takvim(baglam);
            case "hava": return Hava(baglam);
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

    private static async Task<string> Kurlar() =>
        await Komut.DovizHizmeti.Al() is { } k ? string.Join("\n", k.Select(x => $"{x.Kod} {x.Lira:0.00} TL")) : Dil.C("Kurlar alınamadı");

    private static FrameworkElement Takvim(Baglam b)
    {
        var ad = Yazi("", 13, kalin: true);
        var g = new UniformGrid { Columns = 7, Margin = new Thickness(0, 6, 0, 0) };
        DateOnly? yazilan = null;
        void Yaz()
        {
            var bugun = DateOnly.FromDateTime(DateTime.Now);
            if (yazilan == bugun) return;
            yazilan = bugun;
            ad.Text = Tr.TextInfo.ToTitleCase(bugun.ToString("MMMM yyyy", Tr));
            g.Children.Clear();
            foreach (var h in (string[])[Dil.C("Pt"), Dil.C("Sa"), Dil.C("Ça"), Dil.C("Pe"), Dil.C("Cu"), Dil.C("Ct"), Dil.C("Pz")]) g.Children.Add(Hucre(h, soluk: true));
            var ilk = new DateOnly(bugun.Year, bugun.Month, 1);
            for (var i = 0; i < ((int)ilk.DayOfWeek + 6) % 7; i++) g.Children.Add(new Border());
            for (var d = ilk; d.Month == ilk.Month; d = d.AddDays(1))
            {
                var onemli = b.Notlar.Gunler.Where(n => n.Tarih == d).Select(n => n.Ad).ToList();
                var h = Hucre(d.Day.ToString(Tr), soluk: false);
                if (d == bugun) { h.SetResourceReference(Border.BackgroundProperty, "Vurgu"); ((TextBlock)h.Child).SetResourceReference(TextBlock.ForegroundProperty, "Zemin"); }
                if (onemli.Count > 0) { h.BorderThickness = new Thickness(1); h.SetResourceReference(Border.BorderBrushProperty, "Uyari"); h.ToolTip = string.Join("\n", onemli); }
                g.Children.Add(h);
            }
        }
        var s = Dikey(ad, g);
        Periyodik(s, TimeSpan.FromMinutes(1), Yaz);
        // Küçük kutuda da ayın tamamı görünsün.
        return new Viewbox { Child = new Border { Width = 260, Child = s }, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };

        static Border Hucre(string m, bool soluk)
        {
            var y = Yazi(m, 12, soluk);
            (y.HorizontalAlignment, y.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
            return new Border { Child = y, Height = 25, Kose = 8, Margin = new Thickness(1) };
        }
    }

    private static FrameworkElement Hava(Baglam b)
    {
        var (derece, durum, ayrinti) = (Yazi("", 28, kalin: true), Uzun("", 12.5), Uzun("", 12, soluk: true));
        var sahne = new HavaSahnesi { Opacity = 0.8 };
        var s = Dikey(derece, durum, ayrinti);
        async void Yenile()
        {
            if (b.Ayarlar.Simdiki.HavaKonumu is not { } yer) { (derece.Text, durum.Text) = ("", Dil.C("Adanın hava sekmesinden şehrini seç.")); return; }
            if (HavaHizmeti.Elde(b.Ayarlar) is null) durum.Text = Dil.C("Yükleniyor...");
            await HavaHizmeti.Tazele(b.Ayarlar);
            if (HavaHizmeti.Elde(b.Ayarlar) is not { } t) { durum.Text = Dil.C("Hava durumu alınamadı"); return; }
            (derece.Text, durum.Text) = (HavaHizmeti.Derece(t.Sicaklik), $"{HavaProtokolu.Kod(t.Kod).Ad}, {yer.Ad.Split(',')[0]}");
            ayrinti.Text = string.Join("\n", t.Gunler.Take(4).Select((g, i) => $"{(i == 0 ? Dil.C("Bugün") : g.Tarih.ToString("dddd", Tr))}: {HavaHizmeti.Derece(g.EnYuksek)} / {HavaHizmeti.Derece(g.EnDusuk)}{(g.Yagis is { } y and > 0 ? Dil.B($", yağış %{y}") : "")}"));
            sahne.Yaz(t.Kod, DateTime.Now.Hour is < 7 or >= 19);
        }
        Periyodik(s, TimeSpan.FromMinutes(5), Yenile);
        return new Grid { Children = { sahne, s } };
    }
}
