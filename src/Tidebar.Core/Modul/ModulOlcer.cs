namespace Tidebar.Core.Modul;

/// <summary>Modüllerin arayüz iş parçacığında harcadığı süreyi toplar ve bütçeyi aşanı bildirir.</summary>
public sealed class ModulOlcer(double enFazlaPay = ModulOlcer.VarsayilanPay)
{
    public const double VarsayilanPay = 0.2;
    /// <summary>Son kapanan dönemde modüllerin payı, 0-1.</summary>
    public IReadOnlyDictionary<string, double> SonDonem { get; private set; } = new Dictionary<string, double>();

    private readonly Dictionary<string, double> _sureler = [];

    public void Ekle(string kimlik, double milisaniye) =>
        _sureler[kimlik] = _sureler.GetValueOrDefault(kimlik) + milisaniye;

    /// <summary>Son dönemi kapatır ve payı bütçeyi aşan modülleri döndürür.</summary>
    public IReadOnlyList<string> DonemiKapat(TimeSpan donem)
    {
        var asanlar = _sureler.Where(s => s.Value > donem.TotalMilliseconds * enFazlaPay).Select(s => s.Key).ToList();
        SonDonem = _sureler.ToDictionary(s => s.Key, s => s.Value / donem.TotalMilliseconds);
        _sureler.Clear();
        return asanlar;
    }
}
