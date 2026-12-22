using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

/// <summary>Anlık sistem kullanımı. Yalnızca sekme görünürken ölçer.</summary>
internal sealed partial class SistemIcerik : UserControl
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private readonly DispatcherTimer _tik = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private SistemOlcer? _olcer;
    private bool _mesgul;

    public SistemIcerik()
    {
        InitializeComponent();
        _tik.Tick += async (_, _) => await Yenile();
        IsVisibleChanged += async (_, _) =>
        {
            _tik.IsEnabled = IsVisible;
            if (!IsVisible) return;
            await Yenile();
            // İlk ölçüm kapalı kalınan sürenin ortalamasıdır; anlık değer hemen ardından gelir.
            await Task.Delay(400);
            if (IsVisible) await Yenile();
        };
        Unloaded += async (_, _) =>
        {
            _tik.Stop();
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
            Cpu.Value = o.Cpu ?? 0;
            CpuYazi.Text = o.Cpu is { } c ? $"%{c:0}" : "...";
            Bellek.Value = 100.0 * o.BellekDolu / o.BellekToplam;
            BellekYazi.Text = string.Create(Tr, $"{o.BellekDolu / 1073741824.0:0.0} / {o.BellekToplam / 1073741824.0:0.0} GB");
            GpuSatiri.Visibility = o.Gpu is null ? Visibility.Collapsed : Visibility.Visible;
            Gpu.Value = o.Gpu ?? 0;
            GpuYazi.Text = $"%{o.Gpu:0}";
            AgYazi.Text = $"İnen {Hiz(o.Inen)}   Giden {Hiz(o.Giden)}";
        }
        finally { _mesgul = false; }
    }

    private static string Hiz(double bayt) => bayt >= 1048576
        ? string.Create(Tr, $"{bayt / 1048576:0.0} MB/sn")
        : $"{bayt / 1024:0} KB/sn";
}
