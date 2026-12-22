using Tidebar.App.Ortam;
using Tidebar.App.YapayZeka;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Moduller;

internal sealed class YapayZekaModulu(Baglam baglam) : IModul
{
    private EkranPencereleri<KulpPenceresi>? _kulplar;
    private PanelModeli? _model;
    private PanelPenceresi? _panel;

    public void Baslat()
    {
        _model = new PanelModeli(baglam.Gemini, () => baglam.KomutuEslestir?.Invoke());
        _kulplar = new EkranPencereleri<KulpPenceresi>(baglam, e => new KulpPenceresi(e, baglam, AcKapat));
        _kulplar.Baslat();
    }

    public void Durdur()
    {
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
