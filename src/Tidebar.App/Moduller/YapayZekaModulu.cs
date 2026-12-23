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
        _panel?.Kapan();
        _kulplar?.Dispose();
    }

    private void AcKapat(Ekran ekran)
    {
        if (_panel is not null) { _panel.Kapan(); return; }
        _panel = new PanelPenceresi(ekran, baglam, _model!);
        _panel.Closed += (_, _) => _panel = null;
        _panel.Goster();
        _ = _model!.Yenile();
    }
}
