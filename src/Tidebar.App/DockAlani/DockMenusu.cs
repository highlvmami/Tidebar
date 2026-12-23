using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'un boş yerine sağ tıklayınca çıkan menü: profil, yer ve görünüş.</summary>
internal static class DockMenusu
{
    public static readonly IReadOnlyList<string> Kenarlar = ["Altta", "Solda", "Sağda"], Zeminler = ["Cam", "Tek hap", "Ayrı baloncuklar", "Zeminsiz"],
        Gostergeler = ["Nokta", "Çizgi", "Işıltı", "Pencere başına nokta"], Acilimlar = ["Liste", "Izgara", "Yelpaze"];

    public static ContextMenu Olustur(Baglam b)
    {
        var a = b.Ayarlar.Simdiki;
        var m = new ContextMenu();
        Secim("Dock profili", DockDuzeni.HazirProfiller, DockDuzeni.HazirProfiller.ToList().IndexOf(a.DockProfili.Length == 0 ? DockDuzeni.Genel : a.DockProfili), (x, i) => DockDuzeni.ProfilSec(x, DockDuzeni.HazirProfiller[i]));
        m.Items.Add(new Separator());
        Secim("Dock'un yeri", Kenarlar, (int)a.DockKenar, (x, i) => x.DockKenar = (DockKenar)i);
        Secim("Zemin", Zeminler, (int)a.DockZemini, (x, i) => x.DockZemini = (DockZemini)i);
        Secim("Açık uygulama işareti", Gostergeler, (int)a.DockGosterge, (x, i) => x.DockGosterge = (DockGosterge)i);
        Secim("Klasörler nasıl açılsın", Acilimlar, (int)a.DockAcilim, (x, i) => x.DockAcilim = (DockAcilim)i);
        m.Items.Add(new Separator());
        DockEkleri.Ekle(m, "Tidebar ayarları", b.AyarlariAc);
        return m;

        void Secim(string baslik, IReadOnlyList<string> adlar, int secili, Action<Ayarlar, int> yaz)
        {
            var u = new MenuItem { Header = baslik };
            for (var i = 0; i < adlar.Count; i++)
            {
                var n = i;
                var o = DockEkleri.Ekle(u, adlar[i], () => b.Ayarlar.Degistir(x => yaz(x, n)));
                if (i == secili) o.Icon = new TextBlock { Text = "\uE73E", Style = Yan.Arayuz.Kaynak<Style>("Simge"), FontSize = 12 };
            }
            m.Items.Add(u);
        }
    }
}
