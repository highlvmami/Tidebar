using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Kutular;

/// <summary>Küçülttüğün yapışkan not. Notun kendi renginde durur, tıklayınca not yerinde açılır.</summary>
internal sealed class NotKutusu : KutuPenceresi
{
    private const int MenudekiNot = 8;
    private readonly List<Border> _renkler = [];
    private readonly TextBlock _serbest = Metin(13.5, 4), _kose = Metin(13, 6), _kenar = Metin(12.5, 1);

    public NotKutusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, "not", Dil.C("Tidebar küçültülen not"), Dil.C("Küçültülen not"))
    {
        (_serbest.Margin, _kose.Margin) = (new Thickness(14, 10, 14, 10), new Thickness(13, 12, 13, 12));
        // Kenarda notun ilk satırı aşağıdan yukarı yazar.
        (_kenar.LayoutTransform, _kenar.HorizontalAlignment, _kenar.VerticalAlignment, _kenar.MaxWidth) = (new RotateTransform(-90), HorizontalAlignment.Center, VerticalAlignment.Center, 104);
        Kur(Yuz(KutuIci.Serbest, _serbest), Yuz(KutuIci.Kose, _kose), Yuz(KutuIci.Kenar, _kenar));
        baglam.Yan.Degisti += Yaz;
        baglam.VerilerYenilendi += Yaz;
        baglam.BayrakDegisti += Yaz;
        baglam.Ayarlar.Degisti += Yaz;
        Yaz();
    }

    private static TextBlock Metin(double boy, int satir) => new() { Boy = boy, TextWrapping = satir > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = new SolidColorBrush(Color.FromRgb(40, 40, 40)) };

    private Grid Yuz(KutuIci ic, TextBlock yazi)
    {
        var b = Zemin(new Border(), ic);
        _renkler.Add(b);
        return new Grid { Children = { b, yazi } };
    }

    private YapiskanNot? Secili => Baglam.Ayarlar.Simdiki.KutuNotu is { } k ? Baglam.Yan.Veri.YapiskanNotlar.Find(n => n.Kimlik == k) : null;
    protected override KutuYeri IlkYer => new() { Bicim = KutuBicimi.SagAlt };
    // Ekran paylaşılırken notlar görünmesin.
    protected override bool Istenen => Secili is not null && Baglam.Bayrak("sag-not") && !Baglam.Bayrak("gizle");
    protected override (double En, double Boy) Olcu(KutuIci ic) => ic switch { KutuIci.Kose => (156, 120), KutuIci.Kenar => (36, 128), _ => (220, 92) };

    protected override void Tiklandi(DependencyObject? neresi)
    {
        if (Secili is not { } n) return;
        Baglam.Ayarlar.Degistir(a => a.KutuNotu = null);
        Baglam.YapiskanGoster?.Invoke(n);
    }

    protected override void Kapat() => Baglam.KutuCevir("kutu-not");

    protected override void MenuyeEkle(ContextMenu m)
    {
        var alt = new MenuItem { Header = Dil.C("Hangi not") };
        foreach (var n in Baglam.Yan.Veri.YapiskanNotlar.Take(MenudekiNot)) Isaretli(alt, IlkSatir(n, 32), n == Secili, () => Baglam.Ayarlar.Degistir(a => a.KutuNotu = n.Kimlik));
        m.Items.Add(alt);
    }

    protected override void OnClosed(EventArgs e)
    {
        Baglam.Yan.Degisti -= Yaz;
        Baglam.VerilerYenilendi -= Yaz;
        Baglam.BayrakDegisti -= Yaz;
        Baglam.Ayarlar.Degisti -= Yaz;
        base.OnClosed(e);
    }

    private static string IlkSatir(YapiskanNot n, int enUzun)
    {
        var s = n.Metin.Trim().Split('\n')[0].Trim();
        return s.Length == 0 ? Dil.C("Boş not") : s.Length > enUzun ? s[..(enUzun - 1)] + "…" : s;
    }

    private void Yaz()
    {
        if (Secili is { } n)
        {
            var metin = n.Metin.Trim();
            _serbest.Text = _kose.Text = metin.Length == 0 ? Dil.C("Boş not") : metin;
            _kenar.Text = IlkSatir(n, 60);
            UcYaz(1, _kenar.Text);
            var renk = new SolidColorBrush(YapiskanPencere.Renkler[Math.Abs(n.Renk % YapiskanPencere.Renkler.Length)]);
            foreach (var b in _renkler) b.Background = renk;
        }
        Gorun();
    }
}
