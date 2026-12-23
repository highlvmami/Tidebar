using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Tidebar.Render;
using Tidebar.App.Gorsel;

namespace Tidebar.App.Ada;

/// <summary>Değişen her karakteri yukarı kaydırarak değiştiren yazı. Yalnızca değişen karakter oynar.</summary>
internal sealed class DonenYazi : StackPanel
{
    private const double Yukseklik = 22;
    private static readonly Duration Sure = TimeSpan.FromMilliseconds(260);
    private string _metin = "";

    public DonenYazi()
    {
        Orientation = Orientation.Horizontal;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        Height = Yukseklik;
    }

    public string Metin
    {
        get => _metin;
        set
        {
            if (_metin == value) return;
            // Boyu değişen yazı başka bir iştir; harfleri tek tek döndürmek anlamsız olur.
            var don = _metin.Length == value.Length && IsVisible && !AnimasyonMotoru.HareketAzalt;
            if (_metin.Length != value.Length)
            {
                Children.Clear();
                foreach (var _ in value) Children.Add(new Grid { ClipToBounds = true });
            }
            for (var i = 0; i < value.Length; i++)
            {
                if (_metin.Length == value.Length && _metin[i] == value[i]) continue;
                Yaz((Grid)Children[i], value[i], don);
            }
            _metin = value;
            AutomationProperties.SetName(this, value);
        }
    }

    private static void Yaz(Grid hucre, char c, bool don)
    {
        var yeni = new TextBlock { Text = c == ' ' ? "\u00A0" : c.ToString(), Boy = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var eski = hucre.Children.Count > 0 ? (TextBlock)hucre.Children[^1] : null;
        hucre.Children.Clear();
        hucre.Children.Add(yeni);
        if (!don || eski is null) return;
        hucre.Children.Insert(0, eski);
        var yumusak = new CubicEase { EasingMode = EasingMode.EaseOut };
        var gelen = new TranslateTransform();
        var giden = new TranslateTransform();
        (yeni.RenderTransform, eski.RenderTransform) = (gelen, giden);
        var git = new DoubleAnimation(0, -Yukseklik, Sure) { EasingFunction = yumusak };
        git.Completed += (_, _) => hucre.Children.Remove(eski);
        giden.BeginAnimation(TranslateTransform.YProperty, git);
        gelen.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Yukseklik, 0, Sure) { EasingFunction = yumusak });
    }
}
