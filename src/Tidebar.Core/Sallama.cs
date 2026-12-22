namespace Tidebar.Core;

/// <summary>Kısa sürede üç kez yön değiştiren yatay hareketi tanır.</summary>
public sealed class Sallama(double enAzYol = 60, int donus = 3, int sureMs = 900)
{
    private readonly Queue<long> _donusler = [];
    private double _uc;
    private int _yon;
    private bool _basladi;

    /// <returns>Bu örnekle sallama tamamlandıysa true.</returns>
    public bool Ekle(double x, long ms)
    {
        if (!_basladi) { (_basladi, _uc) = (true, x); return false; }
        var fark = x - _uc;
        if (_yon == 0) { if (Math.Abs(fark) >= enAzYol) (_yon, _uc) = (Math.Sign(fark), x); return false; }
        if (Math.Sign(fark) == _yon || fark == 0) { _uc = x; return false; }
        if (Math.Abs(fark) < enAzYol) return false;
        (_yon, _uc) = (-_yon, x);
        _donusler.Enqueue(ms);
        while (_donusler.Count > 0 && ms - _donusler.Peek() > sureMs) _donusler.Dequeue();
        if (_donusler.Count < donus) return false;
        _donusler.Clear();
        return true;
    }
}
