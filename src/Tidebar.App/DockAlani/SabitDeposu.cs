using System.IO;
using Tidebar.Core.Ayar;
using Tidebar.Native;

namespace Tidebar.App.DockAlani;

/// <summary>Dock'a sabitlenen uygulamalar. İlk açılışta görev çubuğundaki sabitler okunur, onlara dokunulmaz.</summary>
internal static class SabitDeposu
{
    private static readonly string Sabitler = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");

    public static IReadOnlyList<SabitUygulama> Al(AyarDeposu ayarlar)
    {
        if (ayarlar.Simdiki.DockSabitleri is null) ayarlar.Degistir(a => a.DockSabitleri = Ilk());
        return ayarlar.Simdiki.DockSabitleri!;
    }

    private static List<SabitUygulama> Ilk()
    {
        var gezgin = new SabitUygulama(Dil.C("Dosya Gezgini"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
        var liste = new List<SabitUygulama> { gezgin };
        if (!Directory.Exists(Sabitler)) return liste;
        foreach (var lnk in Directory.EnumerateFiles(Sabitler, "*.lnk"))
            if (Kabuk.KisayolCoz(lnk) is var (hedef, arguman) && File.Exists(hedef)
                && !liste.Exists(s => s.Yol.Equals(hedef, StringComparison.OrdinalIgnoreCase)))
                liste.Add(new SabitUygulama(Path.GetFileNameWithoutExtension(lnk), hedef, arguman));
        return liste;
    }
}
