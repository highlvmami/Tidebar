using System.Windows;

namespace Tidebar.App.Ada;

/// <summary>Adadaki bir sekme. İçerik yalnızca sekme ilk kez açılınca oluşturulur.</summary>
/// <param name="Simge">Windows'un kendi simge yazı tipindeki karakter.</param>
public sealed record AdaSekmesi(string Kimlik, string Ad, string Simge, Func<FrameworkElement> Olustur)
{
    /// <summary>Adaya dosya bırakılınca çağrılır. Dosya kabul etmeyen sekmede null.</summary>
    public Action<IReadOnlyList<string>>? DosyaAl { get; init; }
}
