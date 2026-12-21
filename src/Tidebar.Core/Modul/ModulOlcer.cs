namespace Tidebar.Core.Modul;

/// <summary>Modüllerin arayüz iş parçacığında harcadığı süreyi toplar ve bütçeyi aşanı bildirir.</summary>
public sealed class ModulOlcer(double enFazlaPay = 0.2)
{
    private readonly Dictionary<string, double> _sureler = [];

    public void Ekle(string kimlik, double milisaniye) =>
        _sureler[kimlik] = _sureler.GetValueOrDefault(kimlik) + milisaniye;

    /// <summary>Son dönemi kapatır ve payı bütçeyi aşan modülleri döndürür.</summary>
    public IReadOnlyList<string> DonemiKapat(TimeSpan donem)
    {
        var asanlar = _sureler.Where(s => s.Value > donem.TotalMilliseconds * enFazlaPay).Select(s => s.Key).ToList();
        _sureler.Clear();
        return asanlar;
    }
}
