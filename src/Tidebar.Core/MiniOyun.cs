namespace Tidebar.Core;

public enum Yon { Yukari, Sag, Asagi, Sol }

/// <summary>Yılan oyunu. Duvardan geçer, kendine çarpınca biter.</summary>
public sealed class YilanOyunu
{
    private readonly Random _r;
    private readonly LinkedList<(int X, int Y)> _govde = [];
    private readonly Queue<Yon> _donusler = [];

    public YilanOyunu(int en, int boy, int? tohum = null)
    {
        (En, Boy, _r) = (en, boy, tohum is { } t ? new Random(t) : new Random());
        for (var i = 0; i < 3; i++) _govde.AddLast((en / 2 - i, boy / 2));
        Yem = YeniYem();
    }

    public int En { get; }
    public int Boy { get; }
    public IReadOnlyCollection<(int X, int Y)> Govde => _govde;
    public (int X, int Y) Yem { get; private set; }
    public Yon Yon { get; private set; } = Yon.Sag;
    public bool Bitti { get; private set; }
    public int Puan => _govde.Count - 3;

    /// <summary>Hızlı basılan iki tuş sıraya girer. Tam geri dönüş yok sayılır.</summary>
    public void Don(Yon y)
    {
        var son = _donusler.Count > 0 ? _donusler.Last() : Yon;
        if (_donusler.Count < 2 && y != son && ((int)y + 2) % 4 != (int)son) _donusler.Enqueue(y);
    }

    public void Adim()
    {
        if (Bitti) return;
        if (_donusler.TryDequeue(out var y)) Yon = y;
        var (dx, dy) = Yon switch { Yon.Yukari => (0, -1), Yon.Asagi => (0, 1), Yon.Sag => (1, 0), _ => (-1, 0) };
        var b = _govde.First!.Value;
        var n = (X: (b.X + dx + En) % En, Y: (b.Y + dy + Boy) % Boy);
        var yedi = n == Yem;
        if (!yedi) _govde.RemoveLast();
        if (_govde.Contains(n)) { Bitti = true; return; }
        _govde.AddFirst(n);
        if (!yedi) return;
        if (_govde.Count == En * Boy) Bitti = true; else Yem = YeniYem();
    }

    private (int, int) YeniYem()
    {
        var bos = new List<(int, int)>();
        for (var x = 0; x < En; x++) for (var y = 0; y < Boy; y++) if (!_govde.Contains((x, y))) bos.Add((x, y));
        return bos[_r.Next(bos.Count)];
    }
}

public sealed class Oyun2048
{
    private readonly Random _r;

    public Oyun2048(int? tohum = null, int[]? kareler = null)
    {
        _r = tohum is { } t ? new Random(t) : new Random();
        if (kareler is not null) Kareler = [.. kareler];
        else { Ekle(); Ekle(); }
    }

    /// <summary>Soldan sağa, yukarıdan aşağıya on altı kare. Boş kare 0.</summary>
    public int[] Kareler { get; } = new int[16];
    public int Puan { get; private set; }
    public int EnBuyuk => Kareler.Max();

    public bool Bitti
    {
        get
        {
            if (Kareler.Contains(0)) return false;
            for (var i = 0; i < 16; i++)
                if (i % 4 < 3 && Kareler[i] == Kareler[i + 1] || i < 12 && Kareler[i] == Kareler[i + 4]) return false;
            return true;
        }
    }

    /// <returns>Bir kare bile oynadıysa true.</returns>
    public bool Kaydir(Yon yon)
    {
        var oynadi = false;
        for (var s = 0; s < 4; s++)
        {
            var yer = Enumerable.Range(0, 4).Select(i => yon switch { Yon.Sol => s * 4 + i, Yon.Sag => s * 4 + 3 - i, Yon.Yukari => i * 4 + s, _ => (3 - i) * 4 + s }).ToArray();
            var dolu = yer.Select(i => Kareler[i]).Where(k => k > 0).ToList();
            for (var i = 0; i + 1 < dolu.Count; i++)
                if (dolu[i] == dolu[i + 1]) { dolu[i] *= 2; Puan += dolu[i]; dolu.RemoveAt(i + 1); }
            for (var i = 0; i < 4; i++)
            {
                var d = i < dolu.Count ? dolu[i] : 0;
                oynadi |= Kareler[yer[i]] != d;
                Kareler[yer[i]] = d;
            }
        }
        if (oynadi) Ekle();
        return oynadi;
    }

    private void Ekle()
    {
        var bos = Enumerable.Range(0, 16).Where(i => Kareler[i] == 0).ToList();
        if (bos.Count > 0) Kareler[bos[_r.Next(bos.Count)]] = _r.Next(10) == 0 ? 4 : 2;
    }
}
