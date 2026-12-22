using System.Runtime.InteropServices;

namespace Tidebar.Native;

public static partial class Ses
{
    /// <summary>Varsayılan çıkışın o anki ses yüksekliğini verir. Sesi kaydetmez, yalnızca Windows'un ölçtüğü tek sayıyı okur.</summary>
    /// <returns>Ses çıkışı yoksa null. Varsayılan çıkış değişince yenisi alınmalıdır.</returns>
    public static TepeOlcer? TepeAc()
    {
        object? sayici = null, aygit = null;
        try
        {
            sayici = new MMDeviceEnumerator();
            if (((IMMDeviceEnumerator)sayici).GetDefaultAudioEndpoint(0, 1, out var a) != 0) return null;
            aygit = a;
            var iid = typeof(IAudioMeterInformation).GUID;
            return a.Activate(ref iid, 1, 0, out var ham) == 0 ? new TepeOlcer(ham) : null;
        }
        catch (COMException) { return null; }
        finally
        {
            foreach (var n in new[] { aygit, sayici })
                if (n is not null) Marshal.ReleaseComObject(n);
        }
    }

    public sealed class TepeOlcer : IDisposable
    {
        private readonly object _olcer;
        internal TepeOlcer(object olcer) => _olcer = olcer;

        /// <returns>0 ile 1 arası; aygıt çıkarıldıysa null.</returns>
        public double? Oku() => ((IAudioMeterInformation)_olcer).GetPeakValue(out var t) == 0 ? t : null;
        public void Dispose() => Marshal.ReleaseComObject(_olcer);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float tepe); }
}
