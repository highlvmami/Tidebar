using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidebar.App.Ada;
using Tidebar.App.DockAlani;
using Tidebar.App.Masaustu;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Modul;
using Tidebar.Native;

namespace Tidebar.App.Istatistik;

/// <summary>Pomodoronun odak süresinde öndeki uygulamayı izler: rapor tutar ve seçilen uygulamalarda adadan hafifçe uyarır. Odak yokken hiç çalışmaz.</summary>
internal sealed class OdakTakibi(Baglam baglam) : IModul
{
    private readonly DispatcherTimer _birikme = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private AcikPencereler? _izleyici;
    private OdakSayaci? _sayac;

    public void Baslat()
    {
        _birikme.Tick += Bak;
        baglam.OdakDegisti += Degisti;
        baglam.BayrakYaz("odak-rapor", true);
        if (baglam.OdakVar) Degisti(false);
    }

    public void Durdur()
    {
        baglam.OdakDegisti -= Degisti;
        baglam.BayrakYaz("odak-rapor", false);
        Bitir(false);
        _birikme.Tick -= Bak;
    }

    /// <summary>Uygulamanın dikkat dağıtanlar listesindeki adı. Sürüm klasörü değişse de aynı kalsın diye yalnızca dosya adıdır.</summary>
    public static string Anahtar(string yol) => (yol.StartsWith(Kabuk.UygulamaOneki, StringComparison.OrdinalIgnoreCase) ? yol : System.IO.Path.GetFileName(yol)).ToLowerInvariant();

    public static void Menu(Baglam b, ItemsControl m, string yol)
    {
        var a = Anahtar(yol);
        var var_ = b.Ayarlar.Simdiki.DikkatDagitan.Contains(a);
        var o = new MenuItem { Header = Dil.C("Odakta uyar"), IsChecked = var_, ToolTip = Dil.C("Pomodoro sürerken bu uygulamayı açarsan ada hafifçe hatırlatır") };
        o.Click += (_, _) => b.Ayarlar.Degistir(x => x.DikkatDagitan = var_ ? [.. x.DikkatDagitan.Where(d => d != a)] : [.. x.DikkatDagitan, a]);
        m.Items.Add(o);
    }

    private void Degisti(bool tamam)
    {
        Bitir(tamam);
        if (!baglam.OdakVar) return;
        _sayac = new OdakSayaci(DateTime.Now);
        _izleyici = new AcikPencereler(() => Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar));
        _izleyici.Degisti += Planla;
        Bak(null, EventArgs.Empty);
    }

    private void Planla() { _birikme.Stop(); _birikme.Start(); }

    private void Bak(object? s, EventArgs e)
    {
        _birikme.Stop();
        if (_sayac is null || _izleyici is null) return;
        var onde = AcikPencereler.Ondeki();
        var p = _izleyici.Listele().Find(x => x.Tutamac == onde);
        var ad = p is null ? null : SureModulu.UygulamaAdi(p);
        var dagitan = p is not null && baglam.Ayarlar.Simdiki.DikkatDagitan.Contains(Anahtar(p.Yol));
        if (_sayac.Onde(ad, dagitan, DateTime.Now) && baglam.Bayrak("odak-bekci"))
            baglam.AdadaGoster(new AdaIletisi(Dil.B($"Odak sürüyor. {ad} biraz bekleyebilir mi?"), "\uE823"));
    }

    private void Bitir(bool tamam)
    {
        _birikme.Stop();
        _izleyici?.Dispose();
        _izleyici = null;
        if (_sayac?.Bitir(DateTime.Now, tamam) is { } k)
        {
            baglam.Odak.Degistir(v => v.Ekle(k));
            if (tamam) baglam.AdadaGoster(new AdaIletisi(Dil.B($"{Mesafe.Sure(k.Sure)} odaklandın, puanın {k.Puan}"), "\uE9D2", Eylem: () => AracPenceresi.Goster(() => new IstatistikPenceresi(baglam, IstatistikPenceresi.OdakSekmesi))));
        }
        _sayac = null;
    }
}
