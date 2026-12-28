using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Moduller;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

/// <summary>Anlık sistem kullanımı ve son bir dakikanın grafiği. Bellek ve ekran kartı yalnızca sekme görünürken ölçülür.</summary>
internal sealed partial class SistemIcerik : UserControl
{
    private static readonly CultureInfo Tr = Dil.Kultur;
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private SistemOlcer? _olcer;
    private bool _mesgul;

    private readonly SistemGecmisi _gecmis;

    public SistemIcerik(SistemGecmisi gecmis, Ortam.Baglam baglam)
    {
        InitializeComponent();
        _gecmis = gecmis;
        foreach (var d in (Button[])[Yoran, Disk, Programlar]) d.Click += (_, _) => baglam.KomutCalistir((string)d.Tag);
        _tik.Tick += async (_, _) => await Yenile();
        IsVisibleChanged += async (_, _) =>
        {
            _tik.IsEnabled = IsVisible;
            _gecmis.Degisti -= GrafikYaz;
            if (!IsVisible) return;
            _gecmis.Degisti += GrafikYaz;
            GrafikYaz();
            await Yenile();
            // İlk ölçüm kapalı kalınan sürenin ortalamasıdır; anlık değer hemen ardından gelir.
            await Task.Delay(400);
            if (IsVisible) await Yenile();
        };
        Unloaded += async (_, _) =>
        {
            _tik.Stop();
            _gecmis.Degisti -= GrafikYaz;
            while (_mesgul) await Task.Delay(50);
            _olcer?.Dispose();
            _olcer = null;
        };
    }

    private async Task Yenile()
    {
        if (_mesgul) return;
        _mesgul = true;
        try
        {
            var o = await Task.Run(() => (_olcer ??= new SistemOlcer()).Oku());
            Bellek.Value = 100.0 * o.BellekDolu / o.BellekToplam;
            BellekYazi.Text = string.Create(Tr, $"{o.BellekDolu / 1073741824.0:0.0} / {o.BellekToplam / 1073741824.0:0.0} GB");
            GpuSatiri.Visibility = o.Gpu is null ? Visibility.Collapsed : Visibility.Visible;
            Gpu.Value = o.Gpu ?? 0;
            GpuYazi.Text = Dil.B($"%{o.Gpu:0}");
        }
        finally { _mesgul = false; }
    }

    private void GrafikYaz()
    {
        if (_gecmis.Islemci.Count == 0) { CpuYazi.Text = AgYazi.Text = "..."; return; }
        CpuYazi.Text = Dil.B($"%{_gecmis.Islemci[^1]:0}");
        AgYazi.Text = $"↓ {Hiz(_gecmis.Inen[^1])}  ↑ {Hiz(_gecmis.Giden[^1])}";
        CpuGrafik.Yaz(_gecmis.Islemci, 100);
        // Boştaki birkaç bayt grafiği doldurmasın diye ölçek en az 100 KB/sn'dir.
        AgGrafik.Yaz(_gecmis.Inen, Math.Max(100 * 1024, Math.Max(_gecmis.Inen.Max(), _gecmis.Giden.Max())), _gecmis.Giden);
    }

    private static string Hiz(double bayt) => bayt >= 1048576
        ? Dil.B($"{bayt / 1048576:0.0} MB/sn")
        : Dil.B($"{bayt / 1024:0} KB/sn");
}
