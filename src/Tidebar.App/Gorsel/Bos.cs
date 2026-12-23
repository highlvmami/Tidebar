using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Gorsel;

/// <summary>Boş liste yerine geçen küçük resim, açıklama ve ne yapılacağını söyleyen düğme.</summary>
public sealed class Bos : StackPanel
{
    private readonly TextBlock _simge = new() { FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly TextBlock _metin = Yazi("", 13);
    private readonly Grid _halka = new() { Width = 64, Height = 56, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button _dugme = Yan.Arayuz.Dugme("", () => { });

    public Bos()
    {
        (HorizontalAlignment, VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        _simge.Style = Kaynak<Style>("Simge");
        _simge.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
        (_metin.TextWrapping, _metin.TextAlignment, _metin.Margin, _metin.MaxWidth) = (TextWrapping.Wrap, TextAlignment.Center, new Thickness(0, 8, 0, 0), 300);
        (_dugme.HorizontalAlignment, _dugme.Margin, _dugme.Visibility) = (HorizontalAlignment.Center, new Thickness(0, 8, 0, 0), Visibility.Collapsed);
        _dugme.Click += (_, _) => Tikla?.Invoke(this, EventArgs.Empty);
        // Su damlasının halkaları: içten dışa solan üç daire.
        var halka = _halka;
        foreach (var (r, o) in ((double, double)[])[(56, 0.07), (44, 0.1), (34, 0.12)])
        {
            var d = new System.Windows.Shapes.Ellipse { Width = r, Height = r, Opacity = o };
            d.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Vurgu");
            halka.Children.Add(d);
        }
        halka.Children.Add(_simge);
        _simge.VerticalAlignment = VerticalAlignment.Center;
        Children.Add(halka);
        Children.Add(_metin);
        Children.Add(_dugme);
    }

    internal Bos(string simge, string metin, string? dugme = null, Action? yap = null) : this()
    {
        (Simge, Metin, Margin) = (simge, metin, new Thickness(0, 14, 0, 10));
        if (dugme is null) return;
        Dugme = dugme;
        Tikla += (_, _) => yap?.Invoke();
    }

    /// <summary>Adanın alçak sekmeleri için: tek halka ve dar boşluk.</summary>
    public bool Sikisik
    {
        set
        {
            if (!value) return;
            (_halka.Height, _simge.FontSize) = (34, 17);
            _halka.Children[0].Visibility = _halka.Children[1].Visibility = Visibility.Collapsed;
            (_metin.Margin, _dugme.Margin) = (new Thickness(0, 4, 0, 0), new Thickness(0, 5, 0, 0));
        }
    }

    public event EventHandler? Tikla;
    public string Simge { get => _simge.Text; set => _simge.Text = value; }
    public string Metin { get => _metin.Text; set => _metin.Text = value; }
    public string Dugme { get => (string)_dugme.Content; set { _dugme.Content = value; _dugme.Visibility = value.Length > 0 ? Visibility.Visible : Visibility.Collapsed; } }
}
