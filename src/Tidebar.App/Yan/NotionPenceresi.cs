using System.Diagnostics;
using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Notu kullanıcının seçtiği Notion sayfasının altına yeni sayfa olarak ekler. Var olan sayfalara dokunmaz.</summary>
internal static class NotionHizmeti
{
    public static readonly GizliAnahtar Anahtar = new(Yollar.Varsayilan.NotionAnahtari);
    private static readonly (string, string)[] Basliklar = [("Notion-Version", NotionBicimi.Surum)];

    public static bool Hazir(Baglam b) => Anahtar.Var && b.Ayarlar.Simdiki.NotionSayfasi.Length > 0;

    private static string Hata(int kod) => kod switch
    {
        -1 => Dil.C("Anahtar okunamadı, silip yeniden ekle."),
        0 => Dil.C("Notion'a ulaşılamadı. Bağlantını denetle."),
        401 => Dil.C("Notion anahtarı kabul etmedi."),
        403 => Dil.C("Notion bağlantısının sayfa ekleme izni yok."),
        404 => Dil.C("Sayfa bulunamadı. Notion'da o sayfayı bağlantınla paylaştığından emin ol."),
        429 => Dil.C("Notion çok sık istek aldı, biraz sonra yeniden dene."),
        _ => Dil.B($"Notion beklenmedik bir yanıt verdi ({kod})."),
    };

    /// <returns>Başarılıysa sayfanın adresi (boş olabilir), değilse hata.</returns>
    public static async Task<(bool Tamam, string Sonuc)> Yolla(string ustSayfa, string metin, string baslik)
    {
        var istekler = NotionBicimi.Istekler(ustSayfa, metin, baslik);
        var (kod, yanit) = await Anahtar.Gonder(HttpMethod.Post, NotionBicimi.SayfaAdresi, istekler[0], Basliklar);
        if (kod != 200 || NotionBicimi.Yanit(yanit) is not { } s) return (false, Hata(kod));
        foreach (var i in istekler.Skip(1))
        {
            (kod, _) = await Anahtar.Gonder(HttpMethod.Patch, NotionBicimi.EkAdresi(s.Kimlik), i, Basliklar);
            if (kod != 200) return (false, Dil.B($"Sayfa açıldı ama notun devamı eklenemedi. {Hata(kod)}"));
        }
        return (true, s.Adres);
    }
}

/// <summary>Notion anahtarı ve notların altına ekleneceği sayfa.</summary>
internal sealed class NotionPenceresi : AracPenceresi
{
    private readonly Baglam _b;

    public NotionPenceresi(Baglam b) : base(Dil.C("Notion bağlantısı"), 580, 560)
    {
        _b = b;
        Yaz("");
    }

    public static void Ac(string adres)
    {
        try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private void Yaz(string not)
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Notlarını Notion'a yolla"), 18, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Not defterindeki \"Notion'a yolla\" düğmesi notu seçtiğin sayfanın altına yeni sayfa olarak ekler. Notion'daki hiçbir sayfayı değiştirmez veya silmez."), soluk: true));
        Liste.Children.Add(Kart(Dikey(
            Uzun(Dil.C("1. Notion'da kendine yeni bir iç bağlantı oluştur ve anahtarını kopyala.")),
            Uzun(Dil.C("2. Notların gideceği sayfanın menüsünden Bağlantılar bölümüne girip bu bağlantıyı ekle.")),
            Uzun(Dil.C("3. Aynı sayfanın bağlantısını kopyala ve ikisini buraya yapıştır.")),
            Dugme(Dil.C("Notion bağlantı sayfasını aç"), () => Ac("https://www.notion.so/profile/integrations")))));
        var sayfa = Kutu(Dil.C("Sayfa bağlantısı"));
        sayfa.Text = _b.Ayarlar.Simdiki.NotionSayfasi;
        var anahtar = GizliKutu(Dil.C("Notion anahtarı"));
        var durum = Uzun(not, soluk: true);
        var alan = Dikey(Baslik(Dil.C("Sayfa")), Ipuclu(sayfa, Dil.C("Sayfa bağlantısı")), Baslik(Dil.C("Anahtar")));
        alan.Children.Add(NotionHizmeti.Anahtar.Var ? Uzun(Dil.C("Anahtar kayıtlı, bu bilgisayarda şifreli duruyor.")) : anahtar);
        alan.Children.Add(Sarmal(
            Dugme(Dil.C("Kaydet"), () =>
            {
                if (NotionBicimi.SayfaKimligi(sayfa.Text) is not { } k) { durum.Text = Dil.C("Bu bir Notion sayfa bağlantısı değil."); return; }
                var a = anahtar.Password;
                anahtar.Clear();
                if (!NotionHizmeti.Anahtar.Var && !NotionHizmeti.Anahtar.Yaz(a)) { durum.Text = Dil.C("Bu metin erişim anahtarına benzemiyor. Baştan sona kopyalayıp yapıştır."); return; }
                _b.Ayarlar.Degistir(x => x.NotionSayfasi = k);
                Yaz(Dil.C("Hazır. Not defterinde \"Notion'a yolla\" düğmesine basabilirsin."));
            }),
            Dugme(Dil.C("Anahtarı sil"), () => { NotionHizmeti.Anahtar.Sil(); Yaz(Dil.C("Anahtar bu bilgisayardan silindi.")); })));
        Liste.Children.Add(alan);
        Liste.Children.Add(durum);
    }
}
