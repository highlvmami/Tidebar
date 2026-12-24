using System.Diagnostics;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Haftalık ders programı. Derse tıklayınca klasörü açılır.</summary>
internal sealed class DersIcerik : DockPanel
{
    private readonly Baglam _b;
    private readonly StackPanel _liste = new();

    public DersIcerik(Baglam b)
    {
        _b = b;
        Margin = new System.Windows.Thickness(18, 8, 12, 2);
        var kutu = Kutu(Dil.C("Ders ekle"), k =>
        {
            if (DersProgrami.Oku(k.Text) is not { } d) { k.BorderBrush = Kaynak<Brush>("Uyari"); b.AdadaGoster(Dil.C("Örnek: Matematik pazartesi 09:00-10:30 B204")); return; }
            b.Yan.Degistir(v => v.Dersler.Add(d));
            k.Clear();
            Yaz();
        });
        var ust = Ipuclu(kutu, Dil.C("Matematik pazartesi 09:00-10:30 B204"));
        SetDock(ust, Dock.Top);
        Children.Add(ust);
        Children.Add(Kaydir(_liste));
        IsVisibleChanged += (_, _) => { if (IsVisible) Yaz(); };
    }

    private void Yaz()
    {
        _liste.Children.Clear();
        var simdi = DateTime.Now;
        if (DersProgrami.Siradaki(_b.Yan.Veri.Dersler, simdi) is { } s)
        {
            var kalan = s.Bas - simdi;
            var ne = s.Suruyor ? Dil.B($"Şu an sürüyor, {s.Ders.Bit:HH:mm} biter") : kalan.TotalHours < 24 ? Dil.B($"{(int)kalan.TotalHours} sa {kalan.Minutes} dk sonra") : s.Bas.ToString("dddd HH:mm", Dil.Kultur);
            _liste.Children.Add(Kart(Dikey(Yazi(s.Ders.Ad, 16, kalin: true), Yazi($"{ne} {s.Ders.Yer}".TrimEnd(), 12.5, soluk: true))));
        }
        foreach (var gun in _b.Yan.Veri.Dersler.GroupBy(d => ((int)d.Gun + 6) % 7).OrderBy(g => g.Key))
        {
            _liste.Children.Add(Baslik(Dil.Kultur.DateTimeFormat.DayNames[(gun.Key + 1) % 7]));
            foreach (var d in gun.OrderBy(d => d.Bas))
                _liste.Children.Add(Satir(d.Ad, $"{d.Bas:HH:mm}-{d.Bit:HH:mm} {d.Yer}", () => KlasorAc(d), null,
                    Simge("\uE8B7", Dil.B($"{d.Ad} klasörünü seç"), () => KlasorSec(d), 26),
                    Simge("\uE711", Dil.B($"Sil: {d.Ad}"), () => { _b.Yan.Degistir(v => v.Dersler.Remove(d)); Yaz(); }, 26)));
        }
        if (_b.Yan.Veri.Dersler.Count == 0) _liste.Children.Add(Uzun(Dil.C("Dersini gün ve saatiyle yaz, Enter ekler. Ders yaklaşınca ada haber verir."), soluk: true));
    }

    private void KlasorSec(Ders d)
    {
        var p = new OpenFolderDialog { Title = Dil.B($"{d.Ad} klasörü") };
        if (p.ShowDialog() != true) return;
        _b.Yan.Degistir(v => { for (var i = 0; i < v.Dersler.Count; i++) if (v.Dersler[i].Ad == d.Ad) v.Dersler[i] = v.Dersler[i] with { Klasor = p.FolderName }; });
        Yaz();
    }

    private void KlasorAc(Ders d)
    {
        if (!Directory.Exists(d.Klasor)) { _b.AdadaGoster(Dil.C("Yanındaki klasör simgesinden bu dersin klasörünü seç")); return; }
        try { Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { d.Klasor } })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }
}
