namespace Tidebar.Core;

/// <summary>Dock ikonlarının dalga biçiminde büyümesi. Saf hesap, arayüzden bağımsız test edilir.</summary>
public static class DockYerlesimi
{
    /// <summary>İkonun imlece uzaklığına göre boyutu: tam üstünde en büyük, yarıçapın dışında normal.</summary>
    public static double Boyut(double uzaklik, double normal, double enBuyuk, double yaricap)
    {
        var u = Math.Abs(uzaklik);
        return u >= yaricap ? normal : normal + (enBuyuk - normal) * (Math.Cos(u / yaricap * Math.PI) + 1) / 2;
    }

    /// <summary>Boyutları verilen ikonların sol kenarlarını, merkeze göre ortalanmış olarak döndürür.</summary>
    public static double[] SolKenarlar(IReadOnlyList<double> boyutlar, double aralik, double merkez)
    {
        var x = merkez - (boyutlar.Sum() + aralik * Math.Max(0, boyutlar.Count - 1)) / 2;
        var sonuc = new double[boyutlar.Count];
        for (var i = 0; i < boyutlar.Count; i++) { sonuc[i] = x; x += boyutlar[i] + aralik; }
        return sonuc;
    }
}
