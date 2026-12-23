using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.DockAlani;
using Tidebar.App.Yan;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Gizlilik;

internal sealed class SunucuPenceresi() : AgPenceresi(true);

/// <summary>İnternete bağlı uygulamalar ve bu bilgisayarda çalışan sunucular.</summary>
internal class AgPenceresi : AracPenceresi
{
    private readonly DispatcherTimer _tik = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
    private readonly bool _sunucular;
    private string _son = "";

    public AgPenceresi(bool sunucular) : base(sunucular ? Dil.C("Tidebar çalışan sunucular") : Dil.C("Tidebar bağlantılar"), 560, 640)
    {
        _sunucular = sunucular;
        _tik.Tick += (_, _) => { if (WindowState != WindowState.Minimized) Yaz(); };
        _tik.Start();
        Closed += (_, _) => _tik.Stop();
        Yaz();
    }

    private void Yaz()
    {
        var l = Ag.Listele();
        var adlar = new Dictionary<uint, string>();
        foreach (var p in Process.GetProcesses()) using (p) adlar[(uint)p.Id] = p.ProcessName;
        string Ad(uint pid) => adlar.GetValueOrDefault(pid, Dil.C("Kapanan uygulama"));
        var satirlar = _sunucular
            ? l.Where(b => b.Dinliyor).GroupBy(b => (b.YerelKapi, b.Pid)).OrderBy(g => g.Key.YerelKapi).Select(g => (Ad: $"{g.Key.YerelKapi}", Alt: $"{Ad(g.Key.Pid)}, {(g.All(b => IPAddress.IsLoopback(b.Yerel)) ? Dil.C("yalnızca bu bilgisayar") : Dil.C("ağdan ulaşılabilir"))}", Kapi: g.Key.YerelKapi, g.Key.Pid)).ToList()
            : l.Where(b => !b.Dinliyor && !IPAddress.IsLoopback(b.Uzak)).GroupBy(b => Ad(b.Pid)).OrderByDescending(g => g.Count()).Select(g => (Ad: g.Key, Alt: Dil.B($"{g.Count()} bağlantı: {string.Join(", ", g.Select(b => b.Uzak.ToString()).Distinct().Take(3))}"), Kapi: 0, g.First().Pid)).ToList();
        // Değişiklik yoksa liste yeniden kurulmaz, kaydırma yeri bozulmaz.
        var ozet = string.Join('\n', satirlar);
        if (ozet == _son) return;
        _son = ozet;
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(_sunucular ? Dil.C("Çalışan sunucular") : Dil.C("İnternete bağlı uygulamalar"), 20, kalin: true));
        Liste.Children.Add(Uzun(_sunucular ? Dil.C("Bu bilgisayarda bağlantı bekleyen programlar ve kapı numaraları.") : Dil.C("Şu an açık TCP bağlantıları. Tidebar trafiğin içine bakmaz."), soluk: true));
        foreach (var s in satirlar)
        {
            UIElement[] sagda = _sunucular ? [Dugme(Dil.C("Tarayıcıda aç"), () => DockEkleri.Ac($"http://localhost:{s.Kapi}")), .. Durdurulabilir(s.Pid) ? (UIElement[])[Dugme(Dil.C("Durdur"), () => Durdur(s.Pid, s.Kapi))] : []] : [];
            Liste.Children.Add(Kart(Satir(s.Ad, s.Alt, null, null, sagda)));
        }
        if (satirlar.Count == 0) Liste.Children.Add(new Gorsel.Bos(_sunucular ? "\uE943" : "\uE701", _sunucular ? Dil.C("Bekleyen sunucu yok. Bir geliştirme sunucusu başlatınca burada görünür.") : Dil.C("Açık bağlantı yok.")));
    }

    /// <summary>Windows'un kendi hizmetleri ve erişilemeyen süreçler durdurulmaz.</summary>
    private static bool Durdurulabilir(uint pid)
    {
        if (pid <= 4 || pid == Environment.ProcessId) return false;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            return p.MainModule?.FileName is { } y && !y.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception h) when (h is ArgumentException or Win32Exception or InvalidOperationException) { return false; }
    }

    private void Durdur(uint pid, int kapi)
    {
        try
        {
            using var p = Process.GetProcessById((int)pid);
            if (MessageBox.Show(this, Dil.B($"{kapi} numaralı kapıyı kullanan {p.ProcessName} kapatılsın mı? Kaydedilmemiş işi varsa kaybolur."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes) p.Kill();
        }
        catch (Exception h) when (h is ArgumentException or Win32Exception or InvalidOperationException) { MessageBox.Show(this, Dil.C("Program kapatılamadı."), "Tidebar"); }
        Yaz();
    }
}
