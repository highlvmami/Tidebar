using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Tidebar.Native;

/// <summary>HKCU altındaki bir anahtar değişince haber verir. Windows bildirir, sürekli bakılmaz.</summary>
public sealed partial class KayitIzleyici : IDisposable
{
    private const uint AdVeDeger = 0x1 | 0x4, IsParcacigindanBagimsiz = 0x10000000;
    private readonly RegistryKey _anahtar;
    private readonly AutoResetEvent _olay = new(false);
    private readonly RegisteredWaitHandle _bekleme;
    private readonly Action _degisti;
    private readonly Lock _kilit = new();
    private bool _bitti;

    private KayitIzleyici(RegistryKey anahtar, Action degisti)
    {
        (_anahtar, _degisti) = (anahtar, degisti);
        _bekleme = ThreadPool.RegisterWaitForSingleObject(_olay, (_, _) => Geldi(), null, Timeout.Infinite, executeOnlyOnce: false);
        Kur();
    }

    /// <param name="degisti">Başka iş parçacığından çağrılır.</param>
    /// <returns>Anahtar yoksa null.</returns>
    public static KayitIzleyici? Baslat(string yol, Action degisti) =>
        Registry.CurrentUser.OpenSubKey(yol) is { } a ? new KayitIzleyici(a, degisti) : null;

    public void Dispose()
    {
        lock (_kilit)
        {
            if (_bitti) return;
            _bitti = true;
            _bekleme.Unregister(null);
            _anahtar.Dispose();
            _olay.Dispose();
        }
    }

    private void Geldi()
    {
        lock (_kilit)
        {
            if (_bitti) return;
            Kur(); // Bildirim tek seferliktir; okumadan önce yeniden kurulur ki aradaki değişiklik kaçmasın.
        }
        _degisti();
    }

    private void Kur() => _ = RegNotifyChangeKeyValue(_anahtar.Handle, true, AdVeDeger | IsParcacigindanBagimsiz, _olay.SafeWaitHandle, true);

    [LibraryImport("advapi32.dll")]
    private static partial int RegNotifyChangeKeyValue(SafeRegistryHandle anahtar, [MarshalAs(UnmanagedType.Bool)] bool altlar, uint suzgec, SafeWaitHandle olay, [MarshalAs(UnmanagedType.Bool)] bool eszamansiz);
}
