using System.Windows;

namespace Tidebar.App.Ada;

/// <summary>Adadaki bir sekme. İçerik yalnızca sekme ilk kez açılınca oluşturulur.</summary>
/// <param name="Simge">Windows'un kendi simge yazı tipindeki karakter.</param>
public sealed record AdaSekmesi(string Kimlik, string Ad, string Simge, Func<FrameworkElement> Olustur);
