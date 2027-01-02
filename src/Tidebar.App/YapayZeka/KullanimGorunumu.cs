using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.YapayZeka;

internal enum KullanimSekmesi { Oturumlar, Limit, Bugun, Hafta, Ay }

/// <summary>Yapay zekâ araçlarının satırları: simge, durum ve sağda kalan limit veya harcanan token.</summary>
internal sealed class KullanimGorunumu : StackPanel
{
    private const double HalkaBoyu = 40, HalkaKalinlik = 3, GrafikBoyu = 56;
    private readonly PanelModeli _model;
    private KullanimSekmesi _sekme = KullanimSekmesi.Limit;

    public KullanimGorunumu(PanelModeli model)
    {
        _model = model;
        Loaded += (_, _) => { _model.PropertyChanged += Degisti; Yaz(); };
        Unloaded += (_, _) => _model.PropertyChanged -= Degisti;
    }

    public KullanimSekmesi Sekme
    {
        get => _sekme;
        set
        {
            _sekme = value;
            Yaz();
            if (value is KullanimSekmesi.Hafta or KullanimSekmesi.Ay) _ = _model.GunleriYukle();
        }
    }

    private void Degisti(object? s, System.ComponentModel.PropertyChangedEventArgs e) => Yaz();

    private void Yaz()
    {
        Children.Clear();
        switch (_sekme)
        {
            case KullanimSekmesi.Oturumlar: Oturumlar(); break;
            case KullanimSekmesi.Limit: Limitler(); break;
            default: Kullanim(_sekme switch { KullanimSekmesi.Bugun => 1, KullanimSekmesi.Hafta => 7, _ => 30 }); break;
        }
    }

    private void Limitler()
    {
        foreach (var h in _model.Hizmetler)
        {
            var pencereler = new (string Ad, string Uzun, LimitPenceresi? L)[] { (Dil.C("5 sa"), Dil.C("5 saatlik limit"), h.BesSaat), (Dil.C("Hafta"), Dil.C("Haftalık limit"), h.Hafta) }.Where(x => x.L is not null).ToList();
            var sag = new Grid { VerticalAlignment = VerticalAlignment.Center };
            sag.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sag.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 88 });
            for (var i = 0; i < pencereler.Count; i++)
            {
                var (ad, _, l) = pencereler[i];
                sag.RowDefinitions.Add(new RowDefinition());
                var kalan = Yazi($"{ad} {Dil.B($"%{l!.Kalan:0}")}", 13, kalin: true);
                if (l.Kalan <= PanelModeli.AzSinir) kalan.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
                var sure = Yazi(l.KalanSure(DateTime.Now), 13, soluk: true);
                (kalan.HorizontalAlignment, sure.HorizontalAlignment, kalan.Margin, sure.Margin) = (HorizontalAlignment.Right, HorizontalAlignment.Right, new Thickness(0, 1, 0, 1), new Thickness(12, 1, 0, 1));
                Grid.SetRow(kalan, i);
                Grid.SetRow(sure, i);
                Grid.SetColumn(sure, 1);
                sag.Children.Add(kalan);
                sag.Children.Add(sure);
            }
            if (pencereler.Count == 0)
            {
                var yok = Yazi(h.LimitYok, 13, soluk: true);
                yok.HorizontalAlignment = HorizontalAlignment.Right;
                Grid.SetColumnSpan(yok, 2);
                sag.Children.Add(yok);
            }
            var oku = pencereler.Count == 0 ? h.LimitYok : string.Join(", ", pencereler.Select(p => Dil.B($"{p.Uzun}: %{p.L!.Kalan:0} kaldı, {p.L.KalanSure(DateTime.Now)} sonra sıfırlanır")));
            Satir(h, h.Durum, (h.BesSaat ?? h.Hafta)?.Kalan / 100, sag, oku);
        }
        Not(_model.Hizmetler.Any(h => h.BesSaat is not null || h.Hafta is not null) ? $"{Dil.C("Yüzdeler kalan miktarı, süreler sıfırlanmaya kalan zamanı gösterir.")} {_model.LimitNotu}" : _model.LimitNotu);
    }

    private void Kullanim(int gun)
    {
        var l = _model.Hizmetler.Select(h => (H: h, T: _model.Toplam(h.Tur, gun))).ToList();
        if (l.Any(x => x.T is null)) { Not(Dil.C("Kayıtlar okunuyor...")); return; }
        var toplam = l.Sum(x => x.T!.Token);
        foreach (var (h, t) in l)
        {
            var bos = t!.Adet == 0;
            var token = Yazi(bos ? Dil.C("Kullanım yok") : Dil.B($"{PanelModeli.Kisa(t.Token)} token"), 13, kalin: !bos, soluk: bos);
            token.HorizontalAlignment = HorizontalAlignment.Right;
            var sag = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { token } };
            var ek = t.Onbellek > 0 ? Dil.B($"önbellekten {PanelModeli.Kisa(t.Onbellek)}") : "";
            if (ek.Length > 0) { var y = Yazi(ek, 12.5, soluk: true); y.HorizontalAlignment = HorizontalAlignment.Right; sag.Children.Add(y); }
            var adet = h.Tur == AracTuru.Gemini ? Dil.B($"{t.Adet} istek") : Dil.B($"{t.Adet} oturum");
            Satir(h, bos ? h.Durum : adet, toplam == 0 ? null : (double)t.Token / toplam, sag, bos ? token.Text : $"{adet}, {token.Text}, {ek}");
        }
        if (gun > 1 && toplam > 0) Grafik(gun);
        Not(gun == 1 ? Dil.C("Halka, bugünkü tokenların araçlara dağılımıdır.") : Dil.C("Sütunlar günlük toplam token sayısıdır. Yalnızca bu bilgisayardaki kayıtlar sayılır."));
    }

    private void Grafik(int gun)
    {
        var gunler = _model.GunlukToplam(gun);
        var enCok = Math.Max(1, gunler.Max(g => g.Token));
        var kap = new Grid { Height = GrafikBoyu, Margin = new Thickness(0, 14, 0, 0) };
        AutomationProperties.SetName(kap, Dil.B($"Günlük token, en çok {PanelModeli.Kisa(enCok)}"));
        for (var i = 0; i < gunler.Count; i++)
        {
            var (g, token) = gunler[i];
            kap.ColumnDefinitions.Add(new ColumnDefinition());
            var cubuk = new Border { Height = token == 0 ? 2 : Math.Max(4, GrafikBoyu * token / enCok), VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(gun == 7 ? 4 : 2, gun == 7 ? 4 : 2, 0, 0), MaxWidth = 34 };
            cubuk.SetResourceReference(Border.BackgroundProperty, token == 0 ? "Ortu33" : "Vurgu");
            // Boşluğun da üstüne gelince gün okunsun diye ipucu sütunun tamamındadır.
            var alan = new Grid { Background = Brushes.Transparent, Margin = new Thickness(gun == 7 ? 4 : 1, 0, gun == 7 ? 4 : 1, 0), Children = { cubuk }, ToolTip = Dil.B($"{g.ToString("d MMM", Dil.Kultur)}: {PanelModeli.Kisa(token)} token") };
            ToolTipService.SetInitialShowDelay(alan, 150);
            Grid.SetColumn(alan, i);
            kap.Children.Add(alan);
        }
        Children.Add(kap);
        var alt = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        for (var i = 0; i < gunler.Count; i++)
        {
            alt.ColumnDefinitions.Add(new ColumnDefinition());
            if (gun != 7 && i != 0 && i != gunler.Count - 1) continue;
            var y = Yazi(gunler[i].Gun.ToString(gun == 7 ? "ddd" : "d MMM", Dil.Kultur), 12, soluk: true);
            y.HorizontalAlignment = gun == 7 ? HorizontalAlignment.Center : i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            Grid.SetColumn(y, i == 0 || gun == 7 ? i : i - 5);
            if (gun != 7) Grid.SetColumnSpan(y, 6);
            alt.Children.Add(y);
        }
        Children.Add(alt);
    }

    private void Oturumlar()
    {
        if (_model.Gunluk.Count == 0) { Not(_model.GunlukBos ? Dil.C("Bugün oturum yok.") : Dil.C("Kayıtlar okunuyor...")); return; }
        foreach (var o in _model.Gunluk)
        {
            var simge = Isaret(o.Tur, 13);
            simge.Margin = new Thickness(0, 0, 12, 0);
            DockPanel.SetDock(simge, Dock.Left);
            var sag = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            foreach (var (yazi, soluk) in ((string, bool)[])[(o.Ayrinti, false), (o.Saat, true)])
            {
                var y = Yazi(yazi, 12.5, soluk);
                (y.HorizontalAlignment, y.MaxWidth) = (HorizontalAlignment.Right, 190);
                sag.Children.Add(y);
            }
            DockPanel.SetDock(sag, Dock.Right);
            var orta = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Yazi(o.Is), Yazi(o.Kim, 12.5, soluk: true) } };
            Children.Add(new DockPanel { Margin = new Thickness(4, 6, 0, 6), Children = { simge, sag, orta } });
        }
    }

    private void Satir(Hizmet h, string durum, double? oran, FrameworkElement sag, string oku)
    {
        var halka = Halka(h.Tur, oran);
        halka.Margin = new Thickness(0, 0, 14, 0);
        DockPanel.SetDock(halka, Dock.Left);
        DockPanel.SetDock(sag, Dock.Right);
        var ad = new StackPanel { Orientation = Orientation.Horizontal, Children = { Yazi(h.Ad, 15, kalin: true) } };
        if (h.Calisiyor) ad.Children.Add(new Ellipse { Width = 7, Height = 7, Margin = new Thickness(8, 2, 0, 0), Fill = Renk(h.Tur), VerticalAlignment = VerticalAlignment.Center });
        var satir = new DockPanel { Margin = new Thickness(0, 7, 0, 7), Children = { halka, sag, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { ad, Yazi(durum, 12.5, soluk: true) } } } };
        AutomationProperties.SetName(satir, $"{h.Ad}, {durum}. {oku}");
        Children.Add(satir);
    }

    private void Not(string metin)
    {
        if (metin.Length == 0) return;
        var y = Uzun(metin.Trim(), 12, soluk: true);
        y.Margin = new Thickness(0, 8, 0, 0);
        Children.Add(y);
    }

    /// <summary>Araçların kendi logoları değil; bu uygulama için çizilmiş yalın işaretler.</summary>
    private static readonly Dictionary<AracTuru, (Geometry Sekil, bool Dolu)> Isaretler = new()
    {
        [AracTuru.Claude] = (Dondur("M7,0 Q7.9,6.1 14,7 Q7.9,7.9 7,14 Q6.1,7.9 0,7 Q6.1,6.1 7,0 Z"), true),
        [AracTuru.Codex] = (Dondur("M1,3 L5.5,7 1,11 M7.5,11.5 L13,11.5"), false),
        [AracTuru.Gemini] = (Dondur("M7,1 L13,7 7,13 1,7 Z"), false),
    };

    private static Geometry Dondur(string yol) { var g = Geometry.Parse(yol); g.Freeze(); return g; }

    internal static Brush Renk(AracTuru tur)
    {
        var acik = Palet.Tek.Tema.AcikMi;
        return tur switch
        {
            AracTuru.Claude => new SolidColorBrush(acik ? Color.FromRgb(0xA8, 0x55, 0x08) : Color.FromRgb(0xF5, 0x9E, 0x42)),
            AracTuru.Gemini => new SolidColorBrush(acik ? Color.FromRgb(0x5B, 0x43, 0xC4) : Color.FromRgb(0xB3, 0x9D, 0xFF)),
            _ => Kaynak<Brush>("Metin"),
        };
    }

    internal static Path Isaret(AracTuru tur, double boy)
    {
        var (sekil, dolu) = Isaretler[tur];
        var p = new Path { Data = sekil, Width = boy, Height = boy, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (dolu) p.Fill = Renk(tur);
        else (p.Stroke, p.StrokeThickness, p.StrokeStartLineCap, p.StrokeEndLineCap, p.StrokeLineJoin) = (Renk(tur), 1.8, PenLineCap.Round, PenLineCap.Round, PenLineJoin.Round);
        return p;
    }

    private static Grid Halka(AracTuru tur, double? oran)
    {
        var iz = new Ellipse { StrokeThickness = HalkaKalinlik };
        iz.SetResourceReference(Shape.StrokeProperty, "Ortu33");
        var g = new Grid { Width = HalkaBoyu, Height = HalkaBoyu, Children = { iz, Isaret(tur, 14) } };
        if (oran is not > 0) return g;
        var r = (HalkaBoyu - HalkaKalinlik) / 2;
        Shape dolu;
        if (oran >= 0.995) dolu = new Ellipse();
        else
        {
            var aci = oran.Value * 2 * Math.PI;
            var (orta, s) = (HalkaBoyu / 2, new StreamGeometry());
            using (var c = s.Open())
            {
                c.BeginFigure(new Point(orta, orta - r), false, false);
                c.ArcTo(new Point(orta + r * Math.Sin(aci), orta - r * Math.Cos(aci)), new Size(r, r), 0, aci > Math.PI, SweepDirection.Clockwise, true, false);
            }
            s.Freeze();
            dolu = new Path { Data = s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        }
        (dolu.Stroke, dolu.StrokeThickness) = (Renk(tur), HalkaKalinlik);
        g.Children.Add(dolu);
        return g;
    }
}
