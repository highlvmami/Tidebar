using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.Ayar;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'un boş yerine sağ tıklayınca çıkan menü: profil, yer ve görünüş.</summary>
internal static class DockMenusu
{
    public static readonly IReadOnlyList<string> Kenarlar = [Dil.C("Altta"), Dil.C("Solda"), Dil.C("Sağda")], Zeminler = [Dil.C("Cam"), Dil.C("Tek hap"), Dil.C("Ayrı baloncuklar"), Dil.C("Zeminsiz"), Dil.C("Adacıklar")],
        Gostergeler = [Dil.C("Nokta"), Dil.C("Çizgi"), Dil.C("Işıltı"), Dil.C("Pencere başına nokta")], Acilimlar = [Dil.C("Liste"), Dil.C("Izgara"), Dil.C("Yelpaze")];

    public static ContextMenu Olustur(Baglam b)
    {
        var a = b.Ayarlar.Simdiki;
        var m = new ContextMenu();
        Secim(Dil.C("Dock profili"), [.. DockDuzeni.HazirProfiller.Select(p => Dil.C(p))], DockDuzeni.HazirProfiller.ToList().IndexOf(a.DockProfili.Length == 0 ? DockDuzeni.Genel : a.DockProfili), (x, i) => DockDuzeni.ProfilSec(x, DockDuzeni.HazirProfiller[i]));
        m.Items.Add(new Separator());
        Secim(Dil.C("Dock'un yeri"), Kenarlar, (int)a.DockKenar, (x, i) => x.DockKenar = (DockKenar)i);
        Secim(Dil.C("Zemin"), Zeminler, (int)a.DockZemini, (x, i) => x.DockZemini = (DockZemini)i);
        Secim(Dil.C("Açık uygulama işareti"), Gostergeler, (int)a.DockGosterge, (x, i) => x.DockGosterge = (DockGosterge)i);
        Secim(Dil.C("Klasörler nasıl açılsın"), Acilimlar, (int)a.DockAcilim, (x, i) => x.DockAcilim = (DockAcilim)i);
        m.Items.Add(new Separator());
        DockEkleri.Ekle(m, Dil.C("Yerleşimi yönet"), () => b.KomutCalistir("yonetim"));
        DockEkleri.Ekle(m, Dil.C("Tidebar ayarları"), b.AyarlariAc);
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
