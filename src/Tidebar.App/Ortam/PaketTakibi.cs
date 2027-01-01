using System.Runtime.InteropServices;
using System.Windows.Threading;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace Tidebar.App.Ortam;

/// <summary>Mağaza biçimindeki uygulamalar güncellenince ayarlardaki yollarını yeni klasöre çevirir. Açılışta bir kez, sonra yalnızca Windows haber verince çalışır.</summary>
internal sealed class PaketTakibi : IDisposable
{
    private readonly AyarDeposu _ayarlar;
    private readonly Gunluk _gunluk;
    private readonly Dispatcher _arayuz = Dispatcher.CurrentDispatcher;
    private PackageCatalog? _katalog;

    public PaketTakibi(AyarDeposu ayarlar, Gunluk gunluk)
    {
        (_ayarlar, _gunluk) = (ayarlar, gunluk);
        try
        {
            _katalog = PackageCatalog.OpenForCurrentUser();
            _katalog.PackageUpdating += Guncellendi;
            _katalog.PackageInstalling += Kuruldu;
        }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException) { _gunluk.Yaz($"Uygulama güncellemeleri izlenemiyor: {h.Message}"); }
        _ = Bak();
    }

    public void Dispose()
    {
        if (_katalog is not { } k) return;
        k.PackageUpdating -= Guncellendi;
        k.PackageInstalling -= Kuruldu;
        _katalog = null;
    }

    private void Guncellendi(PackageCatalog s, PackageUpdatingEventArgs e) { if (e.IsComplete) _arayuz.InvokeAsync(Bak); }
    private void Kuruldu(PackageCatalog s, PackageInstallingEventArgs e) { if (e.IsComplete) _arayuz.InvokeAsync(Bak); }

    private async Task Bak()
    {
        var aileler = PaketYolu.Aileler(_ayarlar.DisaAktar());
        if (aileler.Count == 0) return;
        var kurulu = await Task.Run(() => Kurulu(aileler));
        // Arada ayar değişmiş olabilir, metin yeniden alınır.
        var eski = _ayarlar.DisaAktar();
        var yeni = PaketYolu.Yenile(eski, kurulu);
        if (yeni != eski) _ayarlar.IceAktar(yeni);
    }

    private Dictionary<string, string> Kurulu(IReadOnlyList<string> aileler)
    {
        var s = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var y = new PackageManager();
            foreach (var a in aileler)
                if (y.FindPackagesForUser("", a).MaxBy(p => (p.Id.Version.Major, p.Id.Version.Minor, p.Id.Version.Build, p.Id.Version.Revision)) is { } p) s[a] = p.Id.FullName;
        }
        catch (Exception h) when (h is COMException or UnauthorizedAccessException or ArgumentException) { _gunluk.Yaz($"Kurulu uygulama sürümü okunamadı: {h.Message}"); }
        return s;
    }
}
