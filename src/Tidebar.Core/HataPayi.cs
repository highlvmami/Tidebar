namespace Tidebar.Core;

/// <summary>Kendiliğinden geçen bir hatanın kaç kez hoş görüleceğini sayar. Süre içinde sınır aşılırsa hata gerçek sayılır.</summary>
public sealed class HataPayi(int sinir, TimeSpan sure)
{
    private readonly Queue<DateTime> _anlar = [];

    /// <summary>Süre içindeki hataların sayısı, bu dâhil. Sınır aşıldıysa 0.</summary>
    public int Say(DateTime simdi)
    {
        while (_anlar.TryPeek(out var ilk) && simdi - ilk > sure) _anlar.Dequeue();
        if (_anlar.Count >= sinir) return 0;
        _anlar.Enqueue(simdi);
        return _anlar.Count;
    }
}
