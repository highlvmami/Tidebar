using System.Numerics;
using Windows.UI;
using Windows.UI.Composition;

namespace Tidebar.Render;

/// <summary>Bir noktadan bütün ekrana yayılan tek halka. Ekran kartında oynar, bitince kendini kapatır.</summary>
public static class DalgaKatmani
{
    public static void Yay(int x, int y, int genislik, int yukseklik, double ortaX, double ortaY, Color renk, Action? bitti = null)
    {
        if (!CamKatmani.Destekleniyor) { bitti?.Invoke(); return; }
        var k = CamKatmani.BosPencere(out var kok, out var hedef);
        var c = kok.Compositor;
        var cap = new Vector2((float)Math.Sqrt(Math.Pow(Math.Max(ortaX, genislik - ortaX), 2) + Math.Pow(Math.Max(ortaY, yukseklik - ortaY), 2)));
        var sekil = c.CreateShapeVisual();
        sekil.RelativeSizeAdjustment = Vector2.One;
        var sure = TimeSpan.FromMilliseconds(720);
        var yavasla = c.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0.6f), new Vector2(0.35f, 1));
        foreach (var (kalin, saydam, gecik) in ((float, byte, int)[])[(150, 34, 0), (60, 60, 30), (5, 190, 50)])
        {
            var e = c.CreateEllipseGeometry();
            e.Center = new Vector2((float)ortaX, (float)ortaY);
            var s = c.CreateSpriteShape(e);
            s.StrokeThickness = kalin;
            s.StrokeBrush = c.CreateColorBrush(Color.FromArgb(saydam, renk.R, renk.G, renk.B));
            sekil.Shapes.Add(s);
            var a = c.CreateVector2KeyFrameAnimation();
            a.InsertKeyFrame(0, Vector2.Zero);
            a.InsertKeyFrame(1, cap * 1.05f, yavasla);
            (a.Duration, a.DelayTime) = (sure, TimeSpan.FromMilliseconds(gecik));
            e.StartAnimation("Radius", a);
        }
        kok.Children.InsertAtTop(sekil);
        var toplu = c.CreateScopedBatch(CompositionBatchTypes.Animation);
        var sol = c.CreateScalarKeyFrameAnimation();
        sol.InsertKeyFrame(0, 1);
        sol.InsertKeyFrame(0.55f, 1);
        sol.InsertKeyFrame(1, 0);
        sol.Duration = sure + TimeSpan.FromMilliseconds(60);
        sekil.StartAnimation("Opacity", sol);
        toplu.Completed += (_, _) => { hedef.Dispose(); kok.Dispose(); CamKatmani.PencereyiKapat(k); bitti?.Invoke(); };
        toplu.End();
        CamKatmani.PencereyiGoster(k, x, y, genislik, yukseklik);
    }
}
