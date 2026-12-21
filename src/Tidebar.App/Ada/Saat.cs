using System.Windows.Threading;

namespace Tidebar.App.Ada;

/// <summary>Yalnızca dakika değiştiğinde uyanan ortak saat.</summary>
internal static class Saat
{
    private static readonly DispatcherTimer Zamanlayici = new(DispatcherPriority.Background);
    private static Action? s_aboneler;

    static Saat() => Zamanlayici.Tick += (_, _) => { Kur(); s_aboneler?.Invoke(); };

    public static event Action Dakika
    {
        add { s_aboneler += value; Kur(); Zamanlayici.Start(); value(); }
        remove { s_aboneler -= value; if (s_aboneler is null) Zamanlayici.Stop(); }
    }

    private static void Kur()
    {
        var n = DateTime.Now;
        Zamanlayici.Interval = TimeSpan.FromMilliseconds(60_050 - n.Second * 1000 - n.Millisecond);
    }
}
