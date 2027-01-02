using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.YapayZeka;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Kutular;

/// <summary>Claude, Gemini ve Codex'ten limiti bilinenlerin kalanı. En az kalan pencere gösterilir; bilinmeyen araç hiç yazılmaz.</summary>
internal sealed class LimitKutusu : KutuPenceresi
{
    private readonly Grid _serbest = new(), _kose = new(), _kenar = new();
    // Sıfırlanmaya kalan süre kendiliğinden eskir.
    private readonly DispatcherTimer _dakika = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
    private PanelModeli? _model;
    private int _adet;

    public LimitKutusu(Ekran ekran, Baglam baglam) : base(ekran, baglam, "limit", Dil.C("Tidebar sabitlenen limit"), Dil.C("Claude ve Gemini limiti"))
    {
        _dakika.Tick += (_, _) => Yaz();
        Kur(_serbest, _kose, _kenar);
        baglam.YapayZekaDegisti += ModeleBak;
        Palet.Tek.Degisti += Yaz;
        ModeleBak();
    }

    protected override KutuYeri IlkYer => new() { Bicim = KutuBicimi.SolAlt };
    protected override bool Istenen => _adet > 0;
    protected override (double En, double Boy) Olcu(KutuIci ic) => ic switch { KutuIci.Kose => (92, 92), KutuIci.Kenar => (50, 12 + 52 * Math.Max(1, _adet)), _ => (24 + 116 * Math.Max(1, _adet), 54) };
    protected override void Tiklandi(DependencyObject? neresi) => Baglam.YapayZekaAc?.Invoke(Ekran);
    protected override void Kapat() => Baglam.KutuCevir("kutu-limit");
    protected override void GorunurlukDegisti() => _dakika.IsEnabled = Gorunur;

    protected override void OnClosed(EventArgs e)
    {
        _dakika.Stop();
        Baglam.YapayZekaDegisti -= ModeleBak;
        Palet.Tek.Degisti -= Yaz;
        if (_model is not null) _model.PropertyChanged -= Degisti;
        base.OnClosed(e);
        _dakika.Stop();
    }

    private void ModeleBak()
    {
        if (_model is not null) _model.PropertyChanged -= Degisti;
        _model = Baglam.YapayZeka;
        if (_model is not null) _model.PropertyChanged += Degisti;
        Yaz();
    }

    private void Degisti(object? s, PropertyChangedEventArgs e) => Yaz();

    private void Yaz()
    {
        // Önce hangisi dolacaksa iş orada durur, o yüzden en az kalan pencere yazılır.
        var l = (_model?.Hizmetler ?? []).Select(h => (Hizmet: h, Az: ((LimitPenceresi?[])[h.BesSaat, h.Hafta]).OfType<LimitPenceresi>().MinBy(p => p.Kalan))).Where(x => x.Az is not null).Select(x => (x.Hizmet, Az: x.Az!)).ToList();
        foreach (var g in (Grid[])[_serbest, _kose, _kenar]) g.Children.Clear();
        var (satir, sutun) = (new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        var simdi = DateTime.Now;
        for (var i = 0; i < l.Count; i++)
        {
            var (h, az) = l[i];
            var yazi = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Width = 70, Margin = new Thickness(8, 0, 0, 0), Children = { Yazi($"%{az.Kalan:0}", 15, kalin: true), Yazi(az.KalanSure(simdi), 11, soluk: true) } };
            satir.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Width = 116, ToolTip = Ipucu(h, simdi), Children = { Halkali(h, az, 36), yazi } });
            var dik = Halkali(h, az, 40);
            (dik.Margin, dik.ToolTip) = (new Thickness(0, 6, 0, 6), Ipucu(h, simdi));
            sutun.Children.Add(dik);
            // Köşede halkalar iç içe durur, dıştaki ilk araçtır.
            _kose.Children.Add(new Halka(74 - i * 16, 6) { Oran = az.Kalan / 100, Renk = KullanimGorunumu.Renk(h.Tur), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        }
        _serbest.Children.Add(satir);
        _kenar.Children.Add(sutun);
        if (l.Count > 0)
        {
            var (ilk, hepsi) = (l[0], string.Join("\n\n", l.Select(x => Ipucu(x.Hizmet, simdi))));
            var orta = Yazi($"%{ilk.Az.Kalan:0}", l.Count > 2 ? 9.5 : l.Count > 1 ? 11.5 : 15, kalin: true);
            (orta.HorizontalAlignment, orta.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
            _kose.Children.Add(orta);
            _kose.ToolTip = hepsi;
            UcYaz(ilk.Az.Kalan / 100, hepsi);
        }
        var degisti = _adet != l.Count;
        _adet = l.Count;
        if (degisti) YereBak();
        Gorun();
    }

    private static Grid Halkali(Hizmet h, LimitPenceresi az, double boy) => new()
    {
        Width = boy, Height = boy,
        Children = { new Halka(boy, 4) { Oran = az.Kalan / 100, Renk = KullanimGorunumu.Renk(h.Tur) }, KullanimGorunumu.Isaret(h.Tur, 14) },
    };

    private static string Ipucu(Hizmet h, DateTime simdi) => string.Join("\n", ((string?[])
    [
        h.Ad,
        h.BesSaat is { } b ? Dil.B($"5 saatlik limit: %{b.Kalan:0} kaldı, {b.KalanSure(simdi)} sonra sıfırlanır") : null,
        h.Hafta is { } w ? Dil.B($"Haftalık limit: %{w.Kalan:0} kaldı, {w.KalanSure(simdi)} sonra sıfırlanır") : null,
    ]).Where(x => x is not null));
}
