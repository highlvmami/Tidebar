using System.Windows.Threading;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>
/// İmlecin yerini isteyen modüllere tek zamanlayıcıyla haber verir. Dinleyen yoksa durur, imleç kıpırdamıyorsa seyrekleşir.
/// Fare dinlenmez, yalnızca Windows'a imlecin yeri sorulur.
/// </summary>
internal static class ImlecNabzi
{
    private const int DurgunTik = 40;
    private static readonly TimeSpan Sik = TimeSpan.FromMilliseconds(120), Seyrek = TimeSpan.FromMilliseconds(240);
    private static DispatcherTimer? s_tik;
    private static Action<(int X, int Y)>? s_dinleyen;
    private static (int X, int Y) s_son;
    private static int s_durgun;

    /// <summary>İmleç yer değiştirdi.</summary>
    public static event Action<(int X, int Y)> Kipirdadi
    {
        add
        {
            s_dinleyen += value;
            if (s_tik is null) (s_tik = new DispatcherTimer(DispatcherPriority.Background) { Interval = Sik }).Tick += (_, _) => Bak();
            s_tik.Start();
        }
        remove
        {
            s_dinleyen -= value;
            if (s_dinleyen is null) s_tik?.Stop();
        }
    }

    private static void Bak()
    {
        var n = Pencere.Imlec();
        if (n == s_son)
        {
            if (++s_durgun == DurgunTik) s_tik!.Interval = Seyrek;
            return;
        }
        if (s_durgun >= DurgunTik) s_tik!.Interval = Sik;
        (s_son, s_durgun) = (n, 0);
        s_dinleyen?.Invoke(n);
    }
}
