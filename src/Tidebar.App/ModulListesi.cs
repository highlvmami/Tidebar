using Tidebar.App.Moduller;
using Tidebar.Core.Modul;

namespace Tidebar.App;

internal static class ModulListesi
{
    public static IReadOnlyList<ModulTanimi> Olustur(BekciBaglantisi bekci) =>
    [
        new("gorev-cubugu", "Görev çubuğunu gizle",
            "Windows görev çubuğunu gizler. Tidebar kapanınca kendiliğinden geri gelir.",
            VarsayilanAcik: false, ModulEtiketi.Yok, () => new GorevCubuguModulu(bekci)),
    ];
}
