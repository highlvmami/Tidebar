using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

/// <summary>Seçilen şehirlerde saat. Saat dilimleri Windows'tan gelir.</summary>
internal sealed class DunyaIcerik : DockPanel
{
    private const int EnCok = 12;
    private readonly Baglam _b;
    private readonly StackPanel _liste = new();
    private readonly TextBox _kutu;

    public DunyaIcerik(Baglam b)
    {
        _b = b;
        Margin = new Thickness(18, 12, 12, 2);
        _kutu = Kutu("Şehir ekle, örneğin Tokyo", k => { if (Dunya.Ara(k.Text) is [var s, ..]) Ekle(s); });
        _kutu.TextChanged += (_, _) => Yaz();
        var ust = Ipuclu(_kutu, "Şehir ekle, örneğin Tokyo");
        ust.Margin = new Thickness(0, 0, 6, 0);
        SetDock(ust, Dock.Top);
        Children.Add(ust);
        Children.Add(Kaydir(_liste));
        IsVisibleChanged += (_, _) => { Ada.Saat.Dakika -= Yaz; if (IsVisible) Ada.Saat.Dakika += Yaz; };
    }

    private void Ekle(DunyaSehri s)
    {
        _b.Ayarlar.Degistir(a => a.DunyaSehirleri = [.. a.DunyaSehirleri.Where(x => x != s.Ad).Take(EnCok - 1), s.Ad]);
        _kutu.Clear();
        Yaz();
    }

    private void Yaz()
    {
        _liste.Children.Clear();
        if (_kutu.Text.Trim().Length > 0)
        {
            var bulunan = Dunya.Ara(_kutu.Text);
            foreach (var s in bulunan) _liste.Children.Add(Satir(s.Ad, "Eklemek için tıkla", () => Ekle(s)));
            if (bulunan.Count == 0) _liste.Children.Add(Uzun("Bu adda şehir listede yok", soluk: true));
            return;
        }
        var (utc, sayi) = (DateTime.UtcNow, 0);
        foreach (var ad in _b.Ayarlar.Simdiki.DunyaSehirleri)
        {
            if (Dunya.Sehirler.FirstOrDefault(x => x.Ad == ad) is not { } s || Dunya.Bak(s, utc, TimeZoneInfo.Local) is not { } z) continue;
            sayi++;
            var gece = z.Saat.Hour is < 6 or >= 20;
            var simge = new TextBlock { Text = gece ? "\uE708" : "\uE706", Style = Kaynak<Style>("Simge"), FontSize = 14, Margin = new Thickness(0, 0, 10, 0), ToolTip = gece ? "Orada gece" : "Orada gündüz" };
            simge.SetResourceReference(TextBlock.ForegroundProperty, gece ? "Metin" : "Uyari");
            _liste.Children.Add(Satir(s.Ad, z.Fark, null, null, simge, Yazi(z.Saat.ToString("HH:mm"), 20, kalin: true),
                Simge("\uE711", $"Kaldır: {s.Ad}", () => { _b.Ayarlar.Degistir(a => a.DunyaSehirleri = [.. a.DunyaSehirleri.Where(x => x != ad)]); Yaz(); }, 26)));
        }
        if (sayi == 0) _liste.Children.Add(new Bos("\uE774", "Merak ettiğin şehirleri ekle", "Şehir ekle", () => _kutu.Focus()) { Sikisik = true });
    }
}
