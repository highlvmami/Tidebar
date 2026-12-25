using System.Windows.Threading;
using Tidebar.Native;

namespace Tidebar.App.Ortam;

/// <summary>
/// Katman pencereleri öne geçmediği için WPF, başka uygulamaya yapılan tıklamayı görmez ve açılan kutu ekranda kalır.
/// Kutu açıkken fare düğmesine ve öndeki pencereye bakılır; kutu kapanınca bakış da biter.
/// </summary>
internal static class DisariTik
{
    /// <returns>Kutu kapanınca bırakılır.</returns>
    public static IDisposable Izle(Action kapat)
    {
        Pencere.DisariTiklandi();
        var onde = Pencere.Ondeki();
        var tik = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(60) };
        tik.Tick += (_, _) =>
        {
            var simdi = Pencere.Ondeki();
            var degisti = simdi != onde && simdi != 0 && !Pencere.Bizim(simdi);
            if (!Pencere.DisariTiklandi() && !degisti) return;
            tik.Stop();
            kapat();
        };
        tik.Start();
        return new Birak(tik);
    }

    private sealed class Birak(DispatcherTimer tik) : IDisposable { public void Dispose() => tik.Stop(); }
}
