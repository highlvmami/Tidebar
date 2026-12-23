using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core.YapayZeka;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Ada;

/// <summary>Adaya bırakılan metinle ne yapılacağını sorar. Hiçbir şey kendiliğinden yapılmaz veya gönderilmez.</summary>
internal sealed class MetinBirakma : DockPanel
{
    public const int EnUzun = 4000;

    public MetinBirakma(Baglam b, string metin, Action kapat)
    {
        Margin = new Thickness(20, 14, 20, 4);
        var durum = Yazi(Dil.C("Bu metinle ne yapayım?"), 12, soluk: true);
        var yazi = Uzun(metin, 13);
        var icerik = new Grid { Margin = new Thickness(0, 6, 0, 8), Children = { Kaydir(yazi) } };
        var dugmeler = Sarmal(
            Dugme(Dil.C("Yapılacaklara ekle"), () => { if (b.Notlar.IsEkle(TekSatir(metin))) { kapat(); b.AdadaGoster(Dil.C("Yapılacaklara eklendi")); } else durum.Text = Dil.C("Eklenemedi, liste dolu olabilir"); }),
            Dugme(Dil.C("Nota ekle"), () => { if (b.Notlar.NotYaz(b.Notlar.Not.Length == 0 ? metin : b.Notlar.Not + "\n" + metin)) { kapat(); b.AdadaGoster(Dil.C("Nota eklendi")); } else durum.Text = Dil.C("Not kaydedilemedi"); }),
            Dugme(Dil.C("QR yap"), () =>
            {
                try { icerik.Children.Clear(); icerik.Children.Add(new Image { Source = QrIcerik.Ciz(metin) }); durum.Text = Dil.C("Telefonunla okut"); }
                catch (QRCoder.Exceptions.DataTooLongException) { icerik.Children.Add(Kaydir(yazi)); durum.Text = Dil.C("Metin QR kod için çok uzun"); }
            }));
        if (b.Gemini.AnahtarVar)
        {
            dugmeler.Children.Add(Dugme(Dil.C("Türkçeye çevir"), () => _ = Cevir(GeminiProtokolu.Turkceye)));
            dugmeler.Children.Add(Dugme(Dil.C("İngilizceye çevir"), () => _ = Cevir(GeminiProtokolu.Ingilizceye)));
        }
        dugmeler.Children.Add(Dugme(Dil.C("Vazgeç"), kapat));
        SetDock(durum, Dock.Top);
        SetDock(dugmeler, Dock.Bottom);
        Children.Add(durum);
        Children.Add(dugmeler);
        Children.Add(icerik);

        async Task Cevir(GeminiIsi i)
        {
            dugmeler.IsEnabled = false;
            durum.Text = Dil.C("Gemini çeviriyor...");
            var (tamam, sonuc) = await b.Gemini.Calistir(i, metin, Dil.C("Ada"));
            dugmeler.IsEnabled = true;
            if (!tamam) { durum.Text = sonuc; return; }
            metin = yazi.Text = sonuc;
            durum.Text = Dil.C("Çevrildi. Düğmeler artık çeviriyi kullanır.");
        }
    }

    private static string TekSatir(string s) { var t = string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); return t.Length > Core.Notlar.EnUzunIs ? t[..Core.Notlar.EnUzunIs] : t; }
}
