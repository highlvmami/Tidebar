using System.IO;
using System.Windows;
using System.Windows.Controls;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Otomasyon;

/// <summary>İndirilenler klasörünü türlere ayırır. Önce ne olacağını gösterir, düğmeye basılmadan taşımaz.</summary>
internal class IndirilenPenceresi : AracPenceresi
{
    private readonly IndirilenDuzenleyici _d;
    private readonly Baglam _b;
    private readonly string _baslik, _aciklama, _klasor;

    public IndirilenPenceresi(Baglam b) : this(b, new(Windows.Storage.UserDataPaths.GetDefault().Downloads, Yollar.Varsayilan.IndirilenKaydi), Dil.C("Tidebar indirilenleri düzenle"),
        Dil.C("İndirilenleri düzenle"), Dil.C("Dosyalar türüne göre alt klasörlere taşınır, hiçbiri silinmez. İşaretini kaldırdığın dosya yerinde kalır."), Dil.C("İndirilenler")) { }

    protected IndirilenPenceresi(Baglam b, IndirilenDuzenleyici d, string pencere, string baslik, string aciklama, string klasor) : base(pencere, 640, 640)
    {
        (_b, _d, _baslik, _aciklama, _klasor) = (b, d, baslik, aciklama, klasor);
        Yaz("");
    }

    private void Yaz(string sonuc)
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(_baslik, 20, kalin: true));
        Liste.Children.Add(Uzun(_aciklama, soluk: true));
        if (sonuc.Length > 0) Liste.Children.Add(Kart(Uzun(sonuc, 13)));
        var plan = _d.Planla();
        var secili = plan.ToHashSet();
        var tasi = Dugme("", () => { });
        void Say() { tasi.Content = Dil.B($"{secili.Count} dosyayı taşı"); tasi.IsEnabled = secili.Count > 0; }
        tasi.Click += (_, _) =>
        {
            if (MessageBox.Show(this, Dil.B($"{secili.Count} dosya {_klasor} içindeki alt klasörlere taşınsın mı? Bunu sonradan geri alabilirsin."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            var (t, k) = _d.Uygula(plan.Where(secili.Contains));
            _b.OlayBildir("duzen");
            Yaz(Dil.B($"{t} dosya taşındı.") + (k > 0 ? Dil.B($" {k} dosya açık olduğu için yerinde kaldı.") : ""));
        };
        Say();
        var geri = Dugme(Dil.B($"Son taşımayı geri al ({_d.GeriAlinabilir})"), () => { var (n, k) = _d.GeriAl(); Yaz(Dil.B($"{n} dosya eski yerine döndü.") + (k > 0 ? Dil.B($" {k} dosyanın eski yeri dolu veya dosya açık.") : "")); });
        geri.IsEnabled = _d.GeriAlinabilir > 0;
        Liste.Children.Add(Sarmal(tasi, geri));
        if (plan.Count == 0) Liste.Children.Add(new Gorsel.Bos("\uE73E", Dil.C("Taşınacak dosya yok, klasör zaten düzenli.")));
        foreach (var g in plan.GroupBy(p => Path.GetFileName(Path.GetDirectoryName(p.Hedef)!)).OrderBy(g => g.Key))
        {
            Liste.Children.Add(Baslik($"{g.Key} ({g.Count()})"));
            foreach (var p in g)
            {
                var c = new CheckBox { IsChecked = true, Content = Path.GetFileName(p.Kaynak), Margin = new Thickness(4, 3, 0, 3) };
                c.SetResourceReference(ForegroundProperty, "Metin");
                c.Checked += (_, _) => { secili.Add(p); Say(); };
                c.Unchecked += (_, _) => { secili.Remove(p); Say(); };
                Liste.Children.Add(c);
            }
        }
    }
}

/// <summary>Masaüstündeki dosyaları türlerine ayırır. Kısayollar ve klasörler yerinde kalır.</summary>
internal sealed class MasaustuDuzenPenceresi(Baglam b) : IndirilenPenceresi(b,
    new(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Yollar.Varsayilan.MasaustuTasima, d => Path.GetExtension(d).ToLowerInvariant() is ".lnk" or ".url" or ".appref-ms"),
    Dil.C("Tidebar masaüstünü düzenle"), Dil.C("Masaüstünü düzenle"), Dil.C("Dosyalar masaüstünde türüne göre klasörlere taşınır, hiçbiri silinmez. Kısayollar ve klasörler yerinde kalır."), Dil.C("Masaüstü"));
