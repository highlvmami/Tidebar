using Tidebar.App.Ortam;
using Tidebar.App.YapayZeka;
using Tidebar.Core.Modul;
using Tidebar.Native;
using System.Windows.Threading;

namespace Tidebar.App.Moduller;

internal sealed class YapayZekaModulu(Baglam baglam) : IModul
{
    private EkranPencereleri<KulpPenceresi>? _kulplar;
    private PanelModeli? _model;
    private PanelPenceresi? _panel;
    // Limit yalnızca Claude Code kullanılırken değişir; boştayken komut çalıştırılmaz.
    private readonly DispatcherTimer _tazele = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(10) };
    private DateTime _sonTazeleme;

    public void Baslat()
    {
        _model = new PanelModeli(baglam.Gemini, () => baglam.KomutuEslestir?.Invoke());
        _kulplar = new EkranPencereleri<KulpPenceresi>(baglam, e => new KulpPenceresi(e, baglam, _model, AcKapat));
        _kulplar.Baslat();
        baglam.SohbetAc = () => { _panel?.Kapan(); Ac(Ekran.Hepsi().First(e => e.Ana), sohbet: true); };
        baglam.YapayZekaAc = AcKapat;
        baglam.YapayZeka = _model;
        _tazele.Tick += (_, _) => Tazele();
        _tazele.Start();
        Tazele();
    }

    private async void Tazele()
    {
        if (baglam.Izleyici.OyunVar || !await _model!.ClaudeCalisti(_sonTazeleme)) return;
        _sonTazeleme = DateTime.Now;
        await _model.LimitYenile();
    }

    public void Durdur()
    {
        _tazele.Stop();
        (baglam.SohbetAc, baglam.YapayZekaAc, baglam.YapayZeka) = (null, null, null);
        _panel?.Kapan();
        _kulplar?.Dispose();
    }

    private void AcKapat(Ekran ekran)
    {
        if (_panel is not null) _panel.Kapan(); else Ac(ekran, sohbet: false);
    }

    private void Ac(Ekran ekran, bool sohbet)
    {
        var p = _panel = new PanelPenceresi(ekran, baglam, _model!, sohbet);
        p.Closed += (_, _) => { if (_panel == p) _panel = null; };
        _panel.Goster();
        _ = _model!.Yenile();
    }
}
