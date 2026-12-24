using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Render;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Ada;

/// <summary>Saat sekmesi. Saate tıklayınca sıradaki yüze geçer: rakam, ibre, yazı, ikili ve kum saati.</summary>
internal sealed class SaatIcerigi : StackPanel
{
    private static readonly CultureInfo Tr = Dil.Kultur;
    private static readonly string[] Adlar = [Dil.C("Rakamlı"), Dil.C("İbreli"), Dil.C("Yazıyla"), Dil.C("İkili"), Dil.C("Kum saati"), Dil.C("Halkalar"), Dil.C("Güneşin yolu"), Dil.C("Yapraklı")];
    private readonly Baglam _b;
    private readonly ContentControl _yer = new() { Height = 104, Focusable = false };
    private readonly TextBlock _tarih = Yazi("", 14, soluk: true);
    private readonly Button _dugme;
    private readonly DispatcherTimer _saniye = new();
    private Action _yaz = () => { };

    public SaatIcerigi(Baglam b)
    {
        _b = b;
        VerticalAlignment = VerticalAlignment.Center;
        _dugme = new Button { Content = _yer, Style = Kaynak<Style>("SatirDugmesi"), HorizontalAlignment = HorizontalAlignment.Center, ToolTip = Dil.C("Başka saat yüzü için tıkla") };
        _dugme.Click += (_, _) => b.Ayarlar.Degistir(a => a.SaatYuzu = (SaatYuzu)(((int)a.SaatYuzu + 1) % Adlar.Length));
        _tarih.HorizontalAlignment = HorizontalAlignment.Center;
        _tarih.Margin = new Thickness(0, 4, 0, 0);
        Children.Add(_dugme);
        Children.Add(_tarih);
        // Yalnızca ibreli ve kum saati saniyeyle ilerler; diğerleri dakikada bir uyanır.
        _saniye.Tick += (_, _) => { Kur(); _yaz(); };
        SaatYuzu? son = null;
        void Degisti() { if (son != b.Ayarlar.Simdiki.SaatYuzu) { son = b.Ayarlar.Simdiki.SaatYuzu; YuzKur(son.Value); } }
        IsVisibleChanged += (_, _) =>
        {
            b.Ayarlar.Degisti -= Degisti;
            Saat.Dakika -= Yenile;
            _saniye.Stop();
            if (!IsVisible) return;
            b.Ayarlar.Degisti += Degisti;
            Degisti();
            Saat.Dakika += Yenile;
            Kur();
        };
    }

    private void Kur()
    {
        _saniye.Interval = TimeSpan.FromMilliseconds(1005 - DateTime.Now.Millisecond);
        _saniye.IsEnabled = IsVisible && _b.Ayarlar.Simdiki.SaatYuzu is SaatYuzu.Ibreli or SaatYuzu.KumSaati or SaatYuzu.Halkalar;
    }

    private void Yenile()
    {
        var n = DateTime.Now;
        _tarih.Text = n.ToString("d MMMM yyyy, dddd", Tr);
        AutomationProperties.SetName(_dugme, Dil.B($"Saat {n:HH:mm}, {Adlar[(int)_b.Ayarlar.Simdiki.SaatYuzu]} yüz"));
        _yaz();
    }

    private void YuzKur(SaatYuzu yuz)
    {
        (_yer.Content, _yaz) = yuz switch
        {
            SaatYuzu.Ibreli => Ibreli(),
            SaatYuzu.Yazili => Yazili(),
            SaatYuzu.Ikili => Ikili(),
            SaatYuzu.KumSaati => KumSaati(),
            SaatYuzu.Halkalar => Halkalar(),
            SaatYuzu.Gunes => Gunes(),
            SaatYuzu.Yaprakli => Yaprakli(),
            _ => Dijital(),
        };
        Yenile();
        Kur();
        if (!AnimasyonMotoru.HareketAzalt) _yer.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Hareket.Acilis));
    }

    private static T Orta<T>(T e) where T : FrameworkElement { (e.HorizontalAlignment, e.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center); return e; }

    private static (FrameworkElement, Action) Dijital()
    {
        var y = Orta(Yazi("", 46, kalin: true));
        return (y, () => y.Text = DateTime.Now.ToString("HH:mm", Tr));
    }

    private static (FrameworkElement, Action) Yazili()
    {
        var y = Orta(Uzun("", 28));
        (y.TextAlignment, y.MaxWidth, y.FontWeight) = (TextAlignment.Center, 330, FontWeights.SemiBold);
        return (y, () => y.Text = SaatYazisi.Yazili(TimeOnly.FromDateTime(DateTime.Now)));
    }

    private static (FrameworkElement, Action) Ikili()
    {
        var sutunlar = Orta(new StackPanel { Orientation = Orientation.Horizontal });
        var kutular = new List<Border[]>();
        for (var s = 0; s < 4; s++)
        {
            var sutun = new StackPanel { Margin = new Thickness(s == 2 ? 18 : 5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Bottom };
            var k = new Border[s % 2 == 0 ? s == 0 ? 2 : 3 : 4];
            for (var i = k.Length - 1; i >= 0; i--) sutun.Children.Add(k[i] = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 0, 5) });
            kutular.Add(k);
            sutunlar.Children.Add(sutun);
        }
        return (sutunlar, () =>
        {
            var d = SaatYazisi.Ikili(TimeOnly.FromDateTime(DateTime.Now));
            for (var s = 0; s < 4; s++) for (var i = 0; i < kutular[s].Length; i++) kutular[s][i].SetResourceReference(Border.BackgroundProperty, (d[s] >> i & 1) == 1 ? "Vurgu" : "Ortu26");
        });
    }

    private static (FrameworkElement, Action) Ibreli()
    {
        const double r = 50;
        var t = Orta(new Canvas { Width = 2 * r, Height = 2 * r });
        for (var i = 0; i < 60; i++)
        {
            var saat = i % 5 == 0;
            var c = new Line { X1 = r, X2 = r, Y1 = 1, Y2 = saat ? 7 : 3, StrokeThickness = saat ? 2 : 1, Opacity = saat ? 0.9 : 0.35, RenderTransform = new RotateTransform(i * 6, r, r) };
            c.SetResourceReference(Shape.StrokeProperty, "Metin");
            t.Children.Add(c);
        }
        RotateTransform Ibre(double boy, double kalin, string renk)
        {
            var d = new RotateTransform(0, r, r);
            var l = new Line { X1 = r, X2 = r, Y1 = r + 6, Y2 = r - boy, StrokeThickness = kalin, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, RenderTransform = d };
            l.SetResourceReference(Shape.StrokeProperty, renk);
            t.Children.Add(l);
            return d;
        }
        var (saatI, dakika, saniye) = (Ibre(25, 4, "Metin"), Ibre(38, 3, "Metin"), Ibre(41, 1.4, "Vurgu"));
        var gobek = new Ellipse { Width = 7, Height = 7 };
        gobek.SetResourceReference(Shape.FillProperty, "Vurgu");
        Canvas.SetLeft(gobek, r - 3.5);
        Canvas.SetTop(gobek, r - 3.5);
        t.Children.Add(gobek);
        return (t, () =>
        {
            var n = DateTime.Now;
            (saatI.Angle, dakika.Angle, saniye.Angle) = (n.Hour % 12 * 30 + n.Minute * 0.5, n.Minute * 6 + n.Second * 0.1, n.Second * 6);
        });
    }

    /// <summary>İç içe üç halka: dıştan içe saat, dakika ve saniye.</summary>
    private static (FrameworkElement, Action) Halkalar()
    {
        const double boy = 100;
        var g = new Grid { Width = boy, Height = boy };
        Path Halka(double r, double kalin, string renk)
        {
            var iz = new Ellipse { Width = 2 * r + kalin, Height = 2 * r + kalin, StrokeThickness = kalin, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            iz.SetResourceReference(Shape.StrokeProperty, "Ortu26");
            var yay = new Path { StrokeThickness = kalin, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            yay.SetResourceReference(Shape.StrokeProperty, renk);
            g.Children.Add(iz);
            g.Children.Add(yay);
            return yay;
        }
        void Ciz(Path p, double r, double oran)
        {
            // Tam dolu yayın başı ve sonu aynı noktaya gelip kaybolmasın.
            var a = Math.Clamp(oran, 0.002, 0.999) * 2 * Math.PI;
            p.Data = new PathGeometry([new PathFigure(new Point(boy / 2, boy / 2 - r), [new ArcSegment(new Point(boy / 2 + r * Math.Sin(a), boy / 2 - r * Math.Cos(a)), new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true)], false)]);
        }
        var (s, d, sn) = (Halka(46, 7, "Vurgu"), Halka(36, 6, "Metin"), Halka(27, 4, "Uyari"));
        var yazi = Yazi("", 34, kalin: true);
        yazi.Margin = new Thickness(18, 0, 0, 0);
        yazi.VerticalAlignment = VerticalAlignment.Center;
        return (Orta(Yatay(g, yazi)), () =>
        {
            var n = DateTime.Now;
            Ciz(s, 46, (n.Hour % 12 + n.Minute / 60.0) / 12);
            Ciz(d, 36, (n.Minute + n.Second / 60.0) / 60);
            Ciz(sn, 27, n.Second / 60.0);
            yazi.Text = n.ToString("HH:mm", Tr);
        });
    }

    /// <summary>Gündüz güneş, gece ay ufkun üstünde soldan sağa ilerler. Gündüz 06:00 ile 20:00 arasıdır.</summary>
    private static (FrameworkElement, Action) Gunes()
    {
        const double en = 210, boy = 100, ufuk = 82, r = 80;
        var t = Orta(new Canvas { Width = en, Height = boy });
        var yol = new Path { StrokeThickness = 1.5, StrokeDashArray = [3, 4], Opacity = 0.6, Data = Geometry.Parse(FormattableString.Invariant($"M{en / 2 - r},{ufuk} A{r},{r * 0.9} 0 0 1 {en / 2 + r},{ufuk}")) };
        yol.SetResourceReference(Shape.StrokeProperty, "Metin");
        var cizgi = new Line { X1 = 4, X2 = en - 4, Y1 = ufuk, Y2 = ufuk, StrokeThickness = 1.5, Opacity = 0.7 };
        cizgi.SetResourceReference(Shape.StrokeProperty, "Metin");
        var gunes = new Ellipse { Width = 20, Height = 20 };
        gunes.SetResourceReference(Shape.FillProperty, "Uyari");
        // Hilal: dolu daireden kaydırılmış daire çıkarılır.
        var ay = new Path { Data = new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(10, 10), 10, 10), new EllipseGeometry(new Point(15, 7), 9, 9)) };
        ay.SetResourceReference(Shape.FillProperty, "Vurgu");
        var yazi = Yazi("", 26, kalin: true);
        (yazi.Width, yazi.TextAlignment) = (en, TextAlignment.Center);
        Canvas.SetTop(yazi, 40);
        foreach (var e in (UIElement[])[yol, cizgi, yazi, gunes, ay]) t.Children.Add(e);
        return (t, () =>
        {
            var n = DateTime.Now;
            var (gunduz, oran) = SaatYazisi.GokYolu(TimeOnly.FromDateTime(n));
            var a = Math.PI * (1 - oran);
            var (x, y) = (en / 2 + r * Math.Cos(a) - 10, ufuk - r * 0.9 * Math.Sin(a) - 10);
            (gunes.Visibility, ay.Visibility) = gunduz ? (Visibility.Visible, Visibility.Collapsed) : (Visibility.Collapsed, Visibility.Visible);
            foreach (var g in (UIElement[])[gunes, ay]) { Canvas.SetLeft(g, x); Canvas.SetTop(g, y); }
            yazi.Text = n.ToString("HH:mm", Tr);
        });
    }

    /// <summary>Eski istasyon saatleri gibi, değişen basamağın yaprağı düşer.</summary>
    private static (FrameworkElement, Action) Yaprakli()
    {
        var p = Orta(new StackPanel { Orientation = Orientation.Horizontal });
        var yapraklar = new (TextBlock Yazi, ScaleTransform Kat)[4];
        for (var i = 0; i < 4; i++)
        {
            var y = Orta(Yazi("", 44, kalin: true));
            var kat = new ScaleTransform(1, 1);
            var ic = new Grid { Children = { y }, RenderTransform = kat, RenderTransformOrigin = new Point(0.5, 0.5) };
            var orta = new Border { Height = 2, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.55 };
            orta.SetResourceReference(Border.BackgroundProperty, "Zemin");
            var k = new Border { Width = 46, Height = 68, Kose = 8, Margin = new Thickness(i == 2 ? 14 : 3, 0, 3, 0), Child = new Grid { Children = { ic, orta } } };
            k.SetResourceReference(Border.BackgroundProperty, "Ortu26");
            p.Children.Add(k);
            yapraklar[i] = (y, kat);
        }
        return (p, () =>
        {
            var m = DateTime.Now.ToString("HHmm", CultureInfo.InvariantCulture);
            for (var i = 0; i < 4; i++)
            {
                var (y, kat) = yapraklar[i];
                var yeni = m[i].ToString();
                if (y.Text == yeni) continue;
                if (y.Text.Length == 0 || AnimasyonMotoru.HareketAzalt) { y.Text = yeni; continue; }
                var kapan = new DoubleAnimation(1, 0, Hareket.Kapanis) { EasingFunction = Hareket.Gidis };
                kapan.Completed += (_, _) => { y.Text = yeni; kat.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0, 1, Hareket.Acilis) { EasingFunction = Hareket.Gelis }); };
                kat.BeginAnimation(ScaleTransform.ScaleYProperty, kapan);
            }
        });
    }

    /// <summary>Her saat başı ters döner; alttaki kum geçen dakikadır.</summary>
    private static (FrameworkElement, Action) KumSaati()
    {
        const double en = 62, boy = 92, orta = boy / 2;
        var cam = new Path { StrokeThickness = 2, Data = Geometry.Parse($"M4,2 H{en - 4} C{en - 4},{orta - 14} {en / 2 + 3},{orta - 8} {en / 2 + 3},{orta} C{en / 2 + 3},{orta + 8} {en - 4},{orta + 14} {en - 4},{boy - 2} H4 C4,{orta + 14} {en / 2 - 3},{orta + 8} {en / 2 - 3},{orta} C{en / 2 - 3},{orta - 8} 4,{orta - 14} 4,2 Z") };
        cam.SetResourceReference(Shape.StrokeProperty, "Metin");
        var (ust, alt) = (new Rectangle { Width = en }, new Rectangle { Width = en });
        var akan = new Rectangle { Width = 1.6 };
        foreach (var k in (Rectangle[])[ust, alt, akan]) k.SetResourceReference(Shape.FillProperty, "Vurgu");
        var kum = new Canvas { Width = en, Height = boy, Clip = cam.Data, Children = { ust, alt, akan } };
        Canvas.SetLeft(akan, en / 2 - 0.8);
        Canvas.SetTop(akan, orta - 4);
        var sise = new Grid { Width = en, Height = boy, Children = { kum, cam } };
        var yazi = Yazi("", 20, kalin: true);
        yazi.Margin = new Thickness(20, 0, 0, 0);
        return (Orta(Yatay(sise, yazi)), () =>
        {
            var n = DateTime.Now;
            var gecen = (n.Minute * 60 + n.Second) / 3600.0;
            // Koni biçimli camda yükseklik hacmin küpköküyle değişir.
            ust.Height = (orta - 6) * Math.Cbrt(1 - gecen);
            Canvas.SetTop(ust, orta - ust.Height);
            alt.Height = (orta - 6) * (1 - Math.Cbrt(1 - gecen));
            Canvas.SetTop(alt, boy - alt.Height);
            akan.Height = Math.Max(0, boy - alt.Height - orta + 4);
            akan.Opacity = n.Second % 2 == 0 ? 0.9 : 0.55;
            yazi.Text = n.ToString("HH:mm", Tr);
        });
    }
}
