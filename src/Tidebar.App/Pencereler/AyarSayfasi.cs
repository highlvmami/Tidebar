using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Yan;

namespace Tidebar.App.Pencereler;

/// <summary>Ayar penceresinin kendi düzeni olan bir sayfası. Menüden seçilince kurulur, başka bölüme geçince veya pencere kapanınca bırakılır.</summary>
internal abstract class AyarSayfasi : ContentControl
{
    /// <summary>Pencere büyüyünce satırlar okunmayacak kadar uzamasın.</summary>
    public const double EnGenis = 860;

    protected StackPanel Liste { get; } = new() { Margin = new Thickness(0, 0, 8, 20) };

    protected AyarSayfasi()
    {
        Focusable = false;
        Gorsel.Hareket.SiraylaGetir(Liste);
        Liste.HorizontalAlignment = HorizontalAlignment.Left;
        SizeChanged += (_, e) => Liste.Width = Math.Min(EnGenis, Math.Max(0, e.NewSize.Width - (Content == Liste ? 0 : 22)));
    }

    /// <summary>Soru ve dosya pencerelerinin sahibi.</summary>
    protected Window Pencere => Window.GetWindow(this)!;

    /// <summary>Pencerede basılan tuş, odak nerede olursa olsun önce sayfaya sorulur.</summary>
    public virtual void Tus(KeyEventArgs e) { }
    /// <summary>Pencere arkada kaldı.</summary>
    public virtual void OdakGitti() { }
    /// <summary>Sayfa bırakılıyor; dinlediği olaylardan çıkar.</summary>
    public virtual void Birak() { }

    /// <summary>Açıklama ile altındaki kart arasında boşluk bırakır.</summary>
    protected static TextBlock Uzun(string metin, double boyut = 12.5, bool soluk = false) => AracPenceresi.Uzun(metin, boyut, soluk);
}
