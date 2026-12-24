using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Pencereler;

/// <summary>Genel kısayolların tuşlarını değiştirir. Tuşlar yalnızca bu pencere seçim beklerken ve pencerenin kendisinden okunur.</summary>
internal sealed class KisayolPenceresi : AracPenceresi
{
    private readonly Baglam _b;
    private string? _secilen, _hata, _hatali, _odak;

    public KisayolPenceresi(Baglam b) : base(Dil.C("Tidebar kısayolları"), 560, 560)
    {
        _b = b;
        PreviewKeyDown += Basildi;
        Deactivated += (_, _) => Bitir();
        Closed += (_, _) => GenelKisayol.Duraklat(false);
        Yaz();
    }

    private void Yaz()
    {
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Kısayollar"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Değiştirmek için tuşların yazdığı düğmeye bas, sonra yeni tuşlara birlikte bas. Vazgeçmek için Esc."), soluk: true));
        var ayar = _b.Ayarlar.Simdiki.Kisayollar;
        foreach (var k in Kisayol.Varsayilanlar.Keys)
        {
            var simdiki = Kisayol.Al(ayar, k);
            var bekliyor = _secilen == k;
            var d = Dugme(bekliyor ? Dil.C("Tuşlara bas...") : simdiki.Gorunen, () => Sec(k));
            (d.MinWidth, d.Margin, d.VerticalAlignment) = (170, new Thickness(0, 0, 6, 0), VerticalAlignment.Center);
            AutomationProperties.SetName(d, bekliyor ? Dil.C("Tuşlara bas...") : $"{GenelKisayol.Ad(k)}: {simdiki.Gorunen}");
            if (bekliyor) d.SetResourceReference(Control.BorderBrushProperty, "Vurgu");
            var geri = Simge("\uE777", Dil.B($"Varsayılana dön: {Kisayol.Varsayilanlar[k].Gorunen}"), () => Kaydet(k, Kisayol.Varsayilanlar[k]));
            geri.IsEnabled = simdiki != Kisayol.Varsayilanlar[k];
            geri.VerticalAlignment = VerticalAlignment.Center;
            var ic = Dikey(Satir(GenelKisayol.Ad(k), null, null, null, d, geri));
            if (_hatali == k)
            {
                var h = Uzun(_hata!);
                h.SetResourceReference(TextBlock.ForegroundProperty, "Uyari");
                AutomationProperties.SetLiveSetting(h, AutomationLiveSetting.Assertive);
                ic.Children.Add(h);
            }
            Liste.Children.Add(Kart(ic));
            if (_odak == k) Dispatcher.InvokeAsync(d.Focus, System.Windows.Threading.DispatcherPriority.Loaded);
        }
        Liste.Children.Add(Kart(Satir("Ctrl+Alt+Shift+1..9", Dil.C("Kaydettiğin sahneyi kurar, değişmez."), null)));
        Liste.Children.Add(Kart(Satir("Ctrl+Alt+Shift+Q", Dil.C("Acil çıkış her zaman çalışsın diye değişmez."), null)));
    }

    private void Sec(string kimlik)
    {
        (_secilen, _odak, _hata, _hatali) = (kimlik, kimlik, null, null);
        GenelKisayol.Duraklat(true);
        Yaz();
    }

    private void Bitir()
    {
        if (_secilen is null) return;
        _secilen = null;
        GenelKisayol.Duraklat(false);
        Yaz();
    }

    private void Basildi(object s, KeyEventArgs e)
    {
        if (_secilen is not { } kimlik) return;
        e.Handled = true;
        var tus = e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
        if (tus is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        if (tus == Key.Escape) { Bitir(); return; }
        uint d = 0;
        var m = Keyboard.Modifiers;
        if (m.HasFlag(ModifierKeys.Alt)) d |= Kisayol.Alt;
        if (m.HasFlag(ModifierKeys.Control)) d |= Kisayol.Ctrl;
        if (m.HasFlag(ModifierKeys.Shift)) d |= Kisayol.Shift;
        if (m.HasFlag(ModifierKeys.Windows) || Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) d |= Kisayol.Win;
        Kaydet(kimlik, new Kisayol(d, (uint)KeyInterop.VirtualKeyFromKey(tus)));
    }

    private void Kaydet(string kimlik, Kisayol k)
    {
        var ayar = _b.Ayarlar.Simdiki.Kisayollar;
        GenelKisayol.Duraklat(true);
        var ayni = Kisayol.Varsayilanlar.Keys.FirstOrDefault(x => x != kimlik && Kisayol.Al(ayar, x) == k);
        _hata = k.Hatasi ?? (ayni is not null ? Dil.B($"Bu tuşlar zaten şunun için ayarlı: {GenelKisayol.Ad(ayni)}") : GenelKisayol.Bos(k) ? null : Dil.C("Bu tuşları Windows veya başka bir uygulama kullanıyor."));
        (_hatali, _odak, _secilen) = (_hata is null ? null : kimlik, kimlik, null);
        if (_hata is null) _b.Ayarlar.Degistir(a => { if (k == Kisayol.Varsayilanlar[kimlik]) a.Kisayollar.Remove(kimlik); else a.Kisayollar[kimlik] = k.ToString(); });
        GenelKisayol.Duraklat(false);
        Yaz();
    }
}
