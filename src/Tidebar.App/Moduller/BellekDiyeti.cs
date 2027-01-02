using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.Core.Modul;
using Tidebar.Native;
using Tidebar.Render;

namespace Tidebar.App.Moduller;

/// <summary>
/// Panelleri ekran kartı yerine işlemciyle çizer. Saydam pencereler zaten her karede ana belleğe kopyalandığı için
/// ekran kartı burada hız kazandırmaz, yalnızca sürücünün belleğini tutar. İş bitince boş kalan bellek de geri verilir.
/// </summary>
internal sealed class BellekDiyeti : IModul
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
    private bool _cizdi, _kirli = true;

    private static bool s_diyet, s_kart;

    /// <summary>Saydam olmayan, ekranı kaplayan ve sürekli oynayan pencere açıkken çizim ekran kartına geçer; orada kart işlemciyi çok hafifletir.</summary>
    public static void KartIste(bool iste) { s_kart = iste; Sec(); }

    private static void Sec() => RenderOptions.ProcessRenderMode = s_diyet && !s_kart ? RenderMode.SoftwareOnly : RenderMode.Default;

    public void Baslat()
    {
        s_diyet = true;
        Sec();
        AnimasyonMotoru.KareCizildi += Cizildi;
        _tik.Tick += Bak;
        _tik.Start();
    }

    public void Durdur()
    {
        s_diyet = false;
        Sec();
        AnimasyonMotoru.KareCizildi -= Cizildi;
        _tik.Tick -= Bak;
        _tik.Stop();
    }

    private void Cizildi(double ms) => _cizdi = _kirli = true;

    private void Bak(object? s, EventArgs e)
    {
        // Son bir dakikada bir şey çizildiyse kullanıcı Tidebar'ı kullanıyordur; temizlik takılma yapmasın diye beklenir.
        if (_cizdi || !_kirli) { _cizdi = false; return; }
        _kirli = false;
        GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        SurecBellegi.YiginlariKucult();
    }
}
