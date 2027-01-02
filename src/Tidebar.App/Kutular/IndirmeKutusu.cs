using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Kutular;

/// <summary>Süren indirme veya kopyalama. Kopyada yüzde, toplam boyunu bilmediğimiz indirmede inen kısım yazar.</summary>
internal sealed class IndirmeKutusu : KutuPenceresi
{
    private readonly Halka _halka = new(34, 4), _koseHalkasi = new(64, 5);
    private readonly DikCubuk _cubuk = new();
    private readonly TextBlock _simge = Simgesi(14), _koseSimgesi = Simgesi(14), _baslik = Yazi("", 13, kalin: true), _deger = Yazi("", 12, soluk: true), _koseDegeri = Yazi("", 12, kalin: true);
    private readonly Grid _kenar;
    // İş biter bitmez başka iş başlarsa kutu kaybolup yeniden belirmesin.
    private readonly DispatcherTimer _son = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private bool _var, _indirme;

    public IndirmeKutusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, "indirme", Dil.C("Tidebar sabitlenen indirme"), Dil.C("İndirme ve kopyalama"))
    {
        foreach (var h in (Halka[])[_halka, _koseHalkasi]) h.SetResourceReference(Halka.RenkProperty, "Vurgu");
        var sol = new Grid { Width = 34, Margin = new Thickness(10, 0, 10, 0), Children = { _halka, _simge } };
        DockPanel.SetDock(sol, Dock.Left);
        _koseDegeri.HorizontalAlignment = HorizontalAlignment.Center;
        _kenar = new Grid { Children = { _cubuk } };
        _son.Tick += (_, _) => { _son.Stop(); _var = false; Gorun(); };
        Kur(new Grid { Children = { new DockPanel { Children = { sol, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Children = { _baslik, _deger } } } } } },
            new Grid { Children = { _koseHalkasi, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _koseSimgesi, _koseDegeri } } } }, _kenar);
        baglam.HapDegisti += Yaz;
        Yaz();
    }

    private static TextBlock Simgesi(double boy) => new() { Style = Kaynak<Style>("Simge"), FontSize = boy, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    protected override KutuYeri IlkYer => new() { Bicim = KutuBicimi.SagAlt };
    protected override bool Istenen => _var;
    protected override (double En, double Boy) Olcu(KutuIci ic) => ic switch { KutuIci.Kose => (82, 82), KutuIci.Kenar => (26, 120), _ => (210, 52) };
    protected override void Tiklandi(DependencyObject? neresi) { if (_indirme) DockEkleri.Ac("explorer.exe", "shell:Downloads"); }
    protected override void Kapat() => Baglam.KutuCevir("kutu-indirme");

    protected override void OnClosed(EventArgs e)
    {
        _son.Stop();
        Baglam.HapDegisti -= Yaz;
        base.OnClosed(e);
    }

    private void Yaz()
    {
        var (kopya, indirme) = (Baglam.HapAl("kopya"), Baglam.HapAl("indirme"));
        if ((kopya ?? indirme) is not { } yazi)
        {
            if (_var && !_son.IsEnabled) _son.Start();
            return;
        }
        _son.Stop();
        (_var, _indirme) = (true, kopya is null);
        int? yuzde = kopya is null ? null : Core.PencereIsleri.YuzdeOku(kopya);
        double? oran = yuzde / 100.0;
        var deger = yuzde is { } y ? $"%{y}" : yazi.TrimStart('↓', ' ');
        _simge.Text = _koseSimgesi.Text = _indirme ? "\uE896" : "\uE8C8";
        (_baslik.Text, _deger.Text, _koseDegeri.Text) = (_indirme ? Dil.C("İndiriliyor") : yazi, _indirme ? deger : indirme ?? "", deger);
        _deger.Visibility = _deger.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _koseDegeri.FontSize = deger.Length > 6 ? 10.5 : 13;
        (_halka.Oran, _koseHalkasi.Oran, _cubuk.Oran) = (oran, oran, oran);
        _kenar.ToolTip = yazi;
        UcYaz(oran ?? 1, yazi);
        Gorun();
    }
}
