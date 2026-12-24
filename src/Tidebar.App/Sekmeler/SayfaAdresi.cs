using System.IO;
using System.Windows.Automation;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Native;

namespace Tidebar.App.Sekmeler;

/// <summary>Öndeki tarayıcıda açık sayfanın adresini, yalnızca kullanıcı isteyince, adres çubuğundan okur.</summary>
internal static class SayfaAdresi
{
    private static readonly HashSet<string> Tarayicilar = new(StringComparer.OrdinalIgnoreCase) { "chrome", "msedge", "opera", "firefox", "brave", "vivaldi" };

    public static async void TelefonaAktar(Baglam b)
    {
        using var pencereler = new AcikPencereler(() => Oyunlar.Liste(b.Ayarlar.Simdiki.EkOyunlar), dinle: false);
        // Pencereler öndekinden arkadakine sıralı gelir.
        var p = pencereler.Listele().FirstOrDefault(x => Tarayicilar.Contains(Path.GetFileNameWithoutExtension(x.Yol)));
        var adres = p is null ? null : await Task.Run(() => Oku(p.Tutamac));
        // Adres çubuğu okunamazsa kopyalanmış bağlantı da olur.
        adres ??= Pano.Oku(parolaAtla: true) is { } m ? Duzelt(m) : null;
        if (adres is null) { b.AdadaGoster(Dil.C("Açık sayfa bulunamadı. Adresi kopyalayıp yeniden dene.")); return; }
        QrIcerik.Bekleyen = adres;
        b.SekmeIste("qr");
    }

    private static string? Oku(nint pencere)
    {
        try
        {
            var kok = AutomationElement.FromHandle(pencere);
            var kutular = kok.FindAll(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit), new PropertyCondition(AutomationElement.IsValuePatternAvailableProperty, true)));
            foreach (AutomationElement k in kutular)
                if (((ValuePattern)k.GetCurrentPattern(ValuePattern.Pattern)).Current.Value is { } v && Duzelt(v) is { } a) return a;
        }
        catch (Exception h) when (h is ElementNotAvailableException or InvalidOperationException or System.Runtime.InteropServices.COMException or TimeoutException or ArgumentException) { }
        return null;
    }

    /// <summary>Tarayıcılar adresin başındaki https'i gizler.</summary>
    private static string? Duzelt(string s)
    {
        s = s.Trim();
        if (s.Length is 0 or > 1000 || s.Any(char.IsWhiteSpace)) return null;
        if (!s.Contains("://", StringComparison.Ordinal)) s = "https://" + s;
        return Uri.TryCreate(s, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.Host.Contains('.') && u.UserInfo.Length == 0 ? u.AbsoluteUri : null;
    }
}
