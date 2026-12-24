using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.App.DockAlani;
using Tidebar.Core;
using Tidebar.Render;

namespace Tidebar.App.Gorsel;

/// <summary>Bütün Tidebar'ın ortak hareket dili: açılan yavaşlayarak durur, kapanan hızlanarak ve daha kısa sürede gider.</summary>
internal static class Hareket
{
    public static TimeSpan Acilis => Sure(240);
    public static TimeSpan Kapanis => Sure(150);
    public static TimeSpan Ara => Sure(35);
    /// <summary>Kullanıcının seçtiği hıza göre süre.</summary>
    public static TimeSpan Sure(double ms) => TimeSpan.FromMilliseconds(ms / AnimasyonMotoru.Hiz);
    private const int EnCokSira = 8;

    private static T Donuk<T>(T e) where T : Freezable { e.Freeze(); return e; }
    public static readonly IEasingFunction Gelis = Donuk(new CubicEase { EasingMode = EasingMode.EaseOut }), Gidis = Donuk(new CubicEase { EasingMode = EasingMode.EaseIn });
    private static readonly IEasingFunction Yaylan = Donuk(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.9 });

    /// <summary>Açılırken yumuşak, kapanırken sert ve salınımsız yay.</summary>
    public static void Ayarla(Yay y, bool aciliyor) => (y.Sertlik, y.Sonum) = aciliyor ? (320, 30) : (620, 48);

    /// <summary>İçeriğin satırları yukarıdan aşağı sırayla belirir.</summary>
    public static void SiraylaGetir(FrameworkElement icerik)
    {
        if (AnimasyonMotoru.HareketAzalt) return;
        if (!icerik.IsLoaded)
        {
            void Yuklendi(object s, RoutedEventArgs e) { icerik.Loaded -= Yuklendi; SiraylaGetir(icerik); }
            icerik.Loaded += Yuklendi;
            return;
        }
        var i = 0;
        foreach (var e in Satirlar(icerik).Take(EnCokSira))
        {
            var bekle = Ara * i++;
            Belirt(e, bekle);
            if (e.RenderTransform is not (MatrixTransform { Matrix.IsIdentity: true } or TranslateTransform)) continue;
            var k = new TranslateTransform();
            e.RenderTransform = k;
            k.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, Acilis) { BeginTime = bekle, EasingFunction = Gelis });
        }
    }

    private static void Belirt(UIElement e, TimeSpan sure)
    {
        var a = new DoubleAnimationUsingKeyFrames { Duration = sure + Acilis, FillBehavior = FillBehavior.Stop };
        // Animasyonsuz değeri: önceki geçiş sürüyorsa yarım saydamlıkta kalmasın.
        var son = (double)e.GetAnimationBaseValue(UIElement.OpacityProperty);
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(sure)));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(son, KeyTime.FromTimeSpan(sure + Acilis), Gelis));
        e.BeginAnimation(UIElement.OpacityProperty, a);
    }

    private static IEnumerable<FrameworkElement> Satirlar(DependencyObject kok)
    {
        var sira = new Queue<DependencyObject>([kok]);
        while (sira.TryDequeue(out var d))
        {
            var cocuklar = Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(d)).Select(i => VisualTreeHelper.GetChild(d, i)).ToList();
            var gorunen = cocuklar.OfType<FrameworkElement>().Where(c => c.IsVisible && c.ActualHeight > 0).ToList();
            if (d is Panel and not Canvas && gorunen.Count > 1) return gorunen;
            foreach (var c in cocuklar) sira.Enqueue(c);
        }
        return [];
    }

    /// <summary>Tidebar'daki her düğme basınca içeri çöker, bırakınca yaylanarak geri gelir.</summary>
    public static void BasmayiKur()
    {
        EventManager.RegisterClassHandler(typeof(ButtonBase), UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler((s, _) => Bas((ButtonBase)s, true)));
        EventManager.RegisterClassHandler(typeof(ButtonBase), UIElement.PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler((s, _) => Bas((ButtonBase)s, false)));
        EventManager.RegisterClassHandler(typeof(ButtonBase), Mouse.MouseLeaveEvent, new MouseEventHandler((s, _) => Bas((ButtonBase)s, false)));
    }

    private static void Bas(ButtonBase d, bool basili)
    {
        if (AnimasyonMotoru.HareketAzalt || d is RepeatButton or CheckBox) return;
        // Dock düğmesinin kendi zıplaması vardır; onda içerik çöker.
        var hedef = d is DockDugmesi { Content: FrameworkElement ic } ? ic : d;
        if (hedef.RenderTransform is not ScaleTransform o)
        {
            if (!basili || hedef.RenderTransform is not (MatrixTransform { Matrix.IsIdentity: true } or TranslateTransform { HasAnimatedProperties: false, X: 0, Y: 0 })) return;
            hedef.RenderTransformOrigin = new Point(0.5, 0.5);
            hedef.RenderTransform = o = new ScaleTransform(1, 1);
        }
        else if (!basili && o.ScaleX > 0.999 && !o.HasAnimatedProperties) return;
        // Küçük düğmede daha çok, geniş satırda daha az çöker.
        var en = Math.Max(1, hedef.ActualWidth);
        var a = new DoubleAnimation(basili ? Math.Clamp(1 - 5 / en, 0.88, 0.985) : 1, basili ? Sure(70) : Sure(300)) { EasingFunction = basili ? Gelis : Yaylan };
        if (!basili) a.Completed += (_, _) => { if (o.ScaleX is > 0.999 and < 1.001) { o.BeginAnimation(ScaleTransform.ScaleXProperty, null); o.BeginAnimation(ScaleTransform.ScaleYProperty, null); } };
        o.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        o.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }
}
