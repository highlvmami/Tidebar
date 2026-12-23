using System.Windows;

namespace Tidebar.App.Gorsel;

/// <summary>Simgeli sekme düğmesinin seçiliyken yanında yazan adı.</summary>
public static class Etiket
{
    public static readonly DependencyProperty MetinProperty = DependencyProperty.RegisterAttached("Metin", typeof(string), typeof(Etiket), new PropertyMetadata(""));
    public static string GetMetin(DependencyObject o) => (string)o.GetValue(MetinProperty);
    public static void SetMetin(DependencyObject o, string v) => o.SetValue(MetinProperty, v);
}
