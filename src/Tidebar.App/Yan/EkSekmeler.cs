using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>GitHub katkı haritası ile izleme ve okuma listesi.</summary>
internal sealed partial class YanSekmeler
{
    private sealed record GithubBilgisi(string Ad, IReadOnlyList<(DateOnly Gun, int Yogunluk)> Katkilar, int? Toplam, IReadOnlyList<GithubDeposu> Depolar, DateTime An);
    private static readonly HttpClient GithubIstemcisi = GithubIstemcisiYap();
    private static GithubBilgisi? s_github;

    private static HttpClient GithubIstemcisiYap()
    {
        var i = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 3_000_000 };
        i.DefaultRequestHeaders.UserAgent.ParseAdd("desktop-client");
        // Profil sayfasının yalnızca harita parçası istenir.
        i.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        return i;
    }

    private FrameworkElement Github()
    {
        var liste = new StackPanel();
        var kutu = Kutu(Dil.C("GitHub kullanıcı adı"), k =>
        {
            var ad = k.Text.Trim().TrimStart('@');
            if (ad.Length > 0 && !GithubProfili.AdGecerli(ad)) { baglam.AdadaGoster(Dil.C("Bu bir GitHub kullanıcı adı değil")); return; }
            D.Degistir(v => v.GithubKullanicisi = ad);
            _ = Yenile(true);
        });
        kutu.Text = D.Veri.GithubKullanicisi;
        async Task Yenile(bool zorla)
        {
            var ad = D.Veri.GithubKullanicisi;
            liste.Children.Clear();
            if (ad.Length == 0) { liste.Children.Add(new Bos("\uE774", Dil.C("Kullanıcı adını yazıp Enter'a bas. Oturum veya parola gerekmez, yalnızca herkese açık bilgiler görünür."))); return; }
            if (zorla || s_github is not { } eski || eski.Ad != ad || DateTime.UtcNow - eski.An > TimeSpan.FromMinutes(30))
            {
                liste.Children.Add(Uzun(Dil.C("Yükleniyor..."), soluk: true));
                var (bilgi, hata) = await GithubAl(ad);
                if (ad != D.Veri.GithubKullanicisi) return;
                liste.Children.Clear();
                if (bilgi is null) { liste.Children.Add(Uzun(hata!, soluk: true)); liste.Children.Add(Dugme(Dil.C("Yeniden dene"), () => _ = Yenile(true))); return; }
                s_github = bilgi;
            }
            GithubYaz(liste, s_github!, () => _ = Yenile(true));
        }
        liste.Loaded += (_, _) => _ = Yenile(false);
        var ust = Ipuclu(kutu, Dil.C("GitHub kullanıcı adı, Enter"));
        DockPanel.SetDock(ust, Dock.Top);
        return new DockPanel { Children = { ust, Kaydir(liste) } };
    }

    private static async Task<(GithubBilgisi?, string?)> GithubAl(string ad)
    {
        try
        {
            var harita = GithubIstemcisi.GetStringAsync(GithubProfili.KatkiAdresi(ad));
            var depolar = GithubIstemcisi.GetStringAsync(GithubProfili.DepoAdresi(ad));
            await Task.WhenAll(harita, depolar);
            return (new(ad, GithubProfili.Katkilar(await harita), GithubProfili.Toplam(await harita), GithubProfili.Depolar(await depolar) ?? [], DateTime.UtcNow), null);
        }
        catch (HttpRequestException h) when (h.StatusCode == HttpStatusCode.NotFound) { return (null, Dil.C("Bu adda bir kullanıcı yok.")); }
        catch (HttpRequestException h) when (h.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests) { return (null, Dil.C("GitHub bu saat için istek sınırına ulaştı. Bir saat sonra yeniden dene.")); }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or IOException) { return (null, Dil.C("GitHub'a bağlanılamadı.")); }
    }

    private void GithubYaz(StackPanel liste, GithubBilgisi g, Action yenile)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        if (g.Katkilar.Count > 0)
        {
            var seri = GithubProfili.Seri(g.Katkilar, bugun);
            liste.Children.Add(Kart(Dikey(
                Yazi(g.Toplam is { } t ? Dil.B($"Son bir yılda {t:N0} katkı") : Dil.C("Katkılar"), 14, kalin: true),
                Yazi(seri > 0 ? Dil.B($"{seri} gündür aralıksız") : Dil.C("Bugün ilk katkını yapabilirsin"), 12, soluk: true),
                new KatkiHaritasi(g.Katkilar) { Margin = new Thickness(0, 10, 0, 0) })));
        }
        else liste.Children.Add(Uzun(Dil.C("Katkı haritası okunamadı. Depolar aşağıda."), soluk: true));
        liste.Children.Add(Baslik(Dil.C("Son depolar")));
        foreach (var d in g.Depolar)
        {
            var gun = (DateTime.UtcNow - d.Gonderim).Days;
            var alt = string.Join(", ", ((string[])[d.Dil, gun == 0 ? Dil.C("bugün") : Dil.B($"{gun} gün önce"), d.Yildiz > 0 ? Dil.B($"{d.Yildiz:N0} yıldız") : ""]).Where(x => x.Length > 0));
            var s = Satir(d.Ad, alt, () => { DockEkleri.Ac(d.Adres); panel()?.Kapan(); });
            if (d.Aciklama.Length > 0) s.ToolTip = d.Aciklama;
            liste.Children.Add(s);
        }
        if (g.Depolar.Count == 0) liste.Children.Add(Uzun(Dil.C("Herkese açık depo yok."), soluk: true));
        liste.Children.Add(Sarmal(Dugme(Dil.C("Profili aç"), () => { DockEkleri.Ac($"https://github.com/{g.Ad}"); panel()?.Kapan(); }), Dugme(Dil.C("Yenile"), yenile)));
    }

    /// <summary>Son 26 hafta; her sütun bir hafta, her kare bir gün.</summary>
    private sealed class KatkiHaritasi : FrameworkElement
    {
        private const double Kare = 10.5, Adim = 12.6;
        private const int Hafta = 26;
        private readonly List<(Rect Yer, DateOnly Gun, int Yogunluk)> _kareler = [];

        public KatkiHaritasi(IReadOnlyList<(DateOnly Gun, int Yogunluk)> l)
        {
            (Width, Height, HorizontalAlignment) = (Hafta * Adim, 7 * Adim, HorizontalAlignment.Left);
            var son = l[^1].Gun;
            var ilkPazar = son.AddDays(-(int)son.DayOfWeek - 7 * (Hafta - 1));
            foreach (var (g, y) in l.Where(x => x.Gun >= ilkPazar))
                _kareler.Add((new Rect((g.DayNumber - ilkPazar.DayNumber) / 7 * Adim, (int)g.DayOfWeek * Adim, Kare, Kare), g, y));
            System.Windows.Automation.AutomationProperties.SetName(this, Dil.B($"Son {Hafta} haftada {_kareler.Count(k => k.Yogunluk > 0)} gün katkı var"));
            ToolTip = "";
            ToolTipOpening += (_, e) =>
            {
                var p = System.Windows.Input.Mouse.GetPosition(this);
                var k = _kareler.Find(x => x.Yer.Contains(p));
                if (k.Yer.Width > 0) ToolTip = $"{k.Gun:d MMMM dddd}: {k.Yogunluk switch { 0 => Dil.C("katkı yok"), 1 => Dil.C("az"), 2 => Dil.C("orta"), 3 => Dil.C("çok"), _ => Dil.C("en çok") }}"; else e.Handled = true;
            };
        }

        protected override void OnRender(DrawingContext c)
        {
            // Kareler arasındaki boşlukta da ipucu çalışsın.
            c.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
            var v = Palet.Tek.Vurgu;
            var renkler = Enumerable.Range(0, 5).Select(i => i == 0 ? (Brush)Palet.OrtuFircasi(26) : new SolidColorBrush(Color.FromArgb((byte)(55 + 50 * i), v.R, v.G, v.B))).ToArray();
            foreach (var (yer, _, y) in _kareler) c.DrawRoundedRectangle(renkler[y], null, yer, 2.5, 2.5);
        }
    }

    private FrameworkElement IzlemeListesi()
    {
        var liste = new StackPanel();
        var tur = ListeTuru.Izle;
        var kutu = Kutu(Dil.C("Listeye ekle"), k => { if (ListeOgesi.Oku(k.Text, tur) is not { } o) return; D.Degistir(v => v.Listem.Insert(0, o)); k.Clear(); Yaz(); });
        var secenek = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var (t, ad) in ((ListeTuru, string)[])[(ListeTuru.Izle, Dil.C("İzlenecek")), (ListeTuru.Oku, Dil.C("Okunacak"))])
        {
            var r = new RadioButton { Content = ad, IsChecked = t == tur, GroupName = "izleme", Foreground = Kaynak<Brush>("Metin"), Margin = new Thickness(4, 0, 16, 0), VerticalContentAlignment = VerticalAlignment.Center, MinHeight = 28 };
            r.Checked += (_, _) => { tur = t; Yaz(); };
            secenek.Children.Add(r);
        }
        void Yaz()
        {
            liste.Children.Clear();
            var l = D.Veri.Listem.Where(o => o.Tur == tur).OrderBy(o => o.Bitti).ToList();
            foreach (var o in l)
            {
                var s = Satir(o.Ad, o.Adres.Length > 0 ? new Uri(o.Adres).Host : null, o.Adres.Length == 0 ? null : () => { DockEkleri.Ac(o.Adres); panel()?.Kapan(); }, null,
                    Simge(o.Bitti ? "\uE73E" : "\uE739", o.Bitti ? Dil.B($"Bitmedi yap: {o.Ad}") : Dil.B($"Bitti yap: {o.Ad}"), () => { D.Degistir(_ => o.Bitti = !o.Bitti); Yaz(); }, 28),
                    Simge("\uE711", Dil.B($"Sil: {o.Ad}"), () => { D.Degistir(v => v.Listem.Remove(o)); Yaz(); }, 28));
                if (o.Bitti) s.Opacity = 0.55;
                liste.Children.Add(s);
            }
            if (l.Count == 0) liste.Children.Add(new Bos(tur == ListeTuru.Izle ? "\uE714" : "\uE736", tur == ListeTuru.Izle ? Dil.C("İzlemek istediğin film, dizi veya videoyu yaz. Bağlantı da yapıştırabilirsin.") : Dil.C("Okumak istediğin kitabı veya yazının bağlantısını ekle.")));
        }
        Yaz();
        var ust = Dikey(secenek, Ipuclu(kutu, Dil.C("Ad veya bağlantı, Enter ekler")));
        DockPanel.SetDock(ust, Dock.Top);
        return new DockPanel { Children = { ust, Kaydir(liste) } };
    }
}
