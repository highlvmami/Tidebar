using Tidebar.Core.Modul;

namespace Tidebar.App.Moduller;

internal sealed class GorevCubuguModulu(BekciBaglantisi bekci) : IModul
{
    public void Baslat()
    {
        if (!bekci.KisayolVar)
            throw new InvalidOperationException(Dil.C("Acil çıkış kısayolu hazır değil, bu yüzden görev çubuğu gizlenmedi."));
        bekci.CubuguGizle(true);
    }

    public void Durdur() => bekci.CubuguGizle(false);
}
