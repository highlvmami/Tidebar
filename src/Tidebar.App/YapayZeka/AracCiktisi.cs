using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Tidebar.App.YapayZeka;

/// <summary>Kısa bir komut satırı aracını penceresiz çalıştırıp çıktısını alır.</summary>
internal static class AracCiktisi
{
    /// <returns>Araç açılamadıysa veya süresi dolduysa null.</returns>
    public static async Task<string?> Al(string arac, TimeSpan enUzun, params string[] secenekler)
    {
        var b = new ProcessStartInfo(arac)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Path.GetTempPath(),
        };
        foreach (var s in secenekler) b.ArgumentList.Add(s);
        try
        {
            using var p = Process.Start(b)!;
            p.StandardInput.Close();
            p.ErrorDataReceived += (_, _) => { };
            p.BeginErrorReadLine();
            using var sure = new CancellationTokenSource(enUzun);
            try
            {
                var cikti = await p.StandardOutput.ReadToEndAsync(sure.Token);
                await p.WaitForExitAsync(sure.Token);
                return cikti;
            }
            catch (OperationCanceledException) { p.Kill(entireProcessTree: true); return null; }
        }
        catch (Exception h) when (h is Win32Exception or IOException or InvalidOperationException) { return null; }
    }
}
