using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Kanban'ı bir deponun issue'larıyla eşler. Önce farkları gösterir, yalnızca seçilenler uygulanır.</summary>
internal sealed class GithubTahtaPenceresi : AracPenceresi
{
    private static readonly (string, string)[] Basliklar = [("Accept", "application/vnd.github+json"), ("X-GitHub-Api-Version", "2022-11-28")];
    private readonly Baglam _b;
    private readonly GizliAnahtar _anahtar = new(Yollar.Varsayilan.GithubAnahtari);
    private readonly StackPanel _farklar = new() { Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _durum = Uzun("", soluk: true);
    private bool _mesgul;

    public GithubTahtaPenceresi(Baglam b) : base(Dil.C("Kanban ve GitHub"), 620, 640)
    {
        _b = b;
        Yaz();
    }

    private string Depo => _b.Ayarlar.Simdiki.KanbanDeposu;

    private void Yaz()
    {
        Liste.Children.Clear();
        _farklar.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Kanban'ı GitHub issue'larıyla eşle"), 18, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Açık issue'lar kart olur, Bitti sütunundaki kartın issue'su kapanır. Sen seçip onaylamadan GitHub'da hiçbir şey değişmez."), soluk: true));
        var depo = Kutu(Dil.C("Depo, sahip/ad"));
        depo.Text = Depo;
        var anahtar = GizliKutu(Dil.C("GitHub erişim anahtarı"));
        var kart = Dikey(Yazi(Dil.C("Depo")), Ipuclu(depo, "sahip/depo"));
        if (_anahtar.Var) kart.Children.Add(Uzun(Dil.C("Erişim anahtarı kayıtlı, bu bilgisayarda şifreli duruyor.")));
        else
        {
            kart.Children.Add(Uzun(Dil.C("Erişim anahtarını GitHub'da kendin oluştur: yalnızca bu depoyu seç ve yalnızca Issues için okuma ve yazma izni ver. Anahtar bu bilgisayarda şifreli durur.")));
            kart.Children.Add(anahtar);
        }
        var dugmeler = Sarmal(Dugme(Dil.C("Farkları getir"), () =>
        {
            if (GithubIsleri.DepoAdi(depo.Text) is not { } d) { _durum.Text = Dil.C("Depoyu sahip/ad biçiminde yaz."); return; }
            var a = anahtar.Password;
            anahtar.Clear();
            if (!_anahtar.Var && !_anahtar.Yaz(a)) { _durum.Text = Dil.C("Bu metin erişim anahtarına benzemiyor. Baştan sona kopyalayıp yapıştır."); return; }
            if (d != Depo) _b.Ayarlar.Degistir(x => x.KanbanDeposu = d);
            Yaz();
            _ = Getir();
        }));
        if (_anahtar.Var) dugmeler.Children.Add(Dugme(Dil.C("Anahtarı sil"), () => { _anahtar.Sil(); _durum.Text = Dil.C("Anahtar bu bilgisayardan silindi. GitHub'dan da iptal edebilirsin."); Yaz(); }));
        else dugmeler.Children.Add(Dugme(Dil.C("GitHub anahtar sayfasını aç"), () => NotionPenceresi.Ac("https://github.com/settings/personal-access-tokens/new")));
        kart.Children.Add(dugmeler);
        Liste.Children.Add(Kart(kart));
        Liste.Children.Add(_durum);
        Liste.Children.Add(_farklar);
    }

    private static string Hata(int kod) => kod switch
    {
        -1 => Dil.C("Anahtar okunamadı, silip yeniden ekle."),
        0 => Dil.C("GitHub'a ulaşılamadı. Bağlantını denetle."),
        401 => Dil.C("GitHub anahtarı kabul etmedi. Süresi dolmuş olabilir."),
        403 or 429 => Dil.C("Anahtarın bu iş için izni yok veya istek sınırı doldu."),
        404 or 410 => Dil.C("Depo bulunamadı, anahtarın bu depoya izni yok veya depoda issue kapalı."),
        _ => Dil.B($"GitHub beklenmedik bir yanıt verdi ({kod})."),
    };

    private async Task Getir()
    {
        if (_mesgul) return;
        _mesgul = true;
        try
        {
            _farklar.Children.Clear();
            _durum.Text = Dil.C("GitHub'a bakılıyor...");
            var (depo, hepsi) = (Depo, new List<GithubKaydi>());
            for (var s = 1; s <= GithubTahta.EnFazlaSayfa; s++)
            {
                var (kod, metin) = await _anahtar.Gonder(HttpMethod.Get, GithubTahta.Adres(depo, s), null, Basliklar);
                if (kod != 200 || GithubTahta.Oku(metin, out var ham) is not { } l) { _durum.Text = Hata(kod); return; }
                hepsi.AddRange(l);
                if (ham < GithubTahta.SayfaBoyu) break;
            }
            FarkYaz(GithubTahta.Karsilastir(_b.Yan.Veri.Kanban, [.. hepsi.DistinctBy(x => x.No)], depo), depo);
        }
        finally { _mesgul = false; }
    }

    private static string Metin(TahtaFarki f) => f.Is switch
    {
        TahtaIsi.KartEkle => Dil.B($"Kart ekle: {f.Kayit!.Baslik}"),
        TahtaIsi.KartBitir => Dil.B($"Kartı Bitti'ye taşı: {f.Kayit!.Baslik}"),
        TahtaIsi.KartGeriAc => Dil.B($"Kartı Yapılacak'a taşı: {f.Kayit!.Baslik}"),
        TahtaIsi.KartAdi => Dil.B($"Kartın adını değiştir: {f.Kayit!.Baslik}"),
        TahtaIsi.KayitAc => Dil.B($"GitHub'da issue aç: {GithubTahta.Baslik(f.Kart!.Metin)}"),
        TahtaIsi.KayitKapat => Dil.B($"GitHub'da kapat: #{f.Kayit!.No} {f.Kayit.Baslik}"),
        TahtaIsi.KayitGeriAc => Dil.B($"GitHub'da yeniden aç: #{f.Kayit!.No} {f.Kayit.Baslik}"),
        _ => Dil.B($"GitHub'daki başlığı değiştir: #{f.Kayit!.No} {GithubTahta.Baslik(f.Kart!.Metin)}"),
    };

    private void FarkYaz(IReadOnlyList<TahtaFarki> l, string depo)
    {
        _durum.Text = l.Count == 0 ? Dil.C("Tahta ve GitHub aynı, yapılacak bir şey yok.") : Dil.C("Uygulanacakları seç. GitHub'da hiç olmayan kartların seçili gelmez, çünkü depo herkese açık olabilir.");
        if (l.Count == 0) return;
        var kutular = new List<(CheckBox Kutu, TahtaFarki Fark)>();
        foreach (var gonderir in (bool[])[false, true])
        {
            var bolum = l.Where(f => f.Gonderir == gonderir).ToList();
            if (bolum.Count == 0) continue;
            _farklar.Children.Add(Baslik(gonderir ? Dil.B($"GitHub'da değişecekler ({depo})") : Dil.C("Tahtanda değişecekler")));
            foreach (var f in bolum)
            {
                var m = Arayuz.Uzun(Metin(f), 13);
                m.Margin = default;
                var k = new CheckBox { IsChecked = f.Secili, Content = m, Margin = new Thickness(4, 4, 0, 4), VerticalContentAlignment = VerticalAlignment.Center };
                k.SetResourceReference(ForegroundProperty, "Metin");
                AutomationProperties.SetName(k, Metin(f));
                kutular.Add((k, f));
                _farklar.Children.Add(k);
            }
        }
        var uygula = Dugme(Dil.C("Seçilenleri uygula"), () => _ = Uygula([.. kutular.Where(k => k.Kutu.IsChecked == true).Select(k => k.Fark)], depo));
        (uygula.HorizontalAlignment, uygula.Margin) = (HorizontalAlignment.Left, new Thickness(0, 10, 0, 0));
        _farklar.Children.Add(uygula);
    }

    private async Task Uygula(List<TahtaFarki> l, string depo)
    {
        if (_mesgul || l.Count == 0) return;
        var gonderilen = l.Count(f => f.Gonderir);
        if (gonderilen > 0 && MessageBox.Show(this, Dil.B($"{depo} deposunda {gonderilen} değişiklik yapılsın mı? Depo herkese açıksa bunları herkes görür."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        _mesgul = true;
        var (tamam, hata) = (0, "");
        try
        {
            _farklar.IsEnabled = false;
            foreach (var f in l)
            {
                GithubKaydi? yanit = null;
                if (GithubTahta.Istek(f, depo) is { } i)
                {
                    _durum.Text = Dil.B($"Gönderiliyor: {tamam + 1} / {l.Count}");
                    var (kod, metin) = await _anahtar.Gonder(i.Yontem, i.Adres, i.Govde, Basliklar);
                    if (kod is not (200 or 201) || (yanit = GithubTahta.TekOku(metin)) is null) { hata = Hata(kod); break; }
                }
                var oldu = false;
                _b.Yan.Degistir(v => oldu = GithubTahta.Isle(v.Kanban, f, depo, yanit));
                if (oldu) tamam++;
            }
        }
        finally { _mesgul = false; _farklar.IsEnabled = true; }
        _b.VerilerYenilendiBildir();
        _farklar.Children.Clear();
        _durum.Text = hata.Length == 0 ? Dil.B($"{tamam} değişiklik uygulandı.") : Dil.B($"{tamam} değişiklik uygulandı, sonra durdu. {hata}");
    }
}
