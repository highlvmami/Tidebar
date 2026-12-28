using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.DockAlani;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Native;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Bakim;

/// <summary>Yer kaplayan dosyaları gösterir. Seçilenler onaydan sonra çöp kutusuna gider, oradan geri alınabilir.</summary>
internal sealed class DiskPenceresi : AracPenceresi
{
    private readonly CancellationTokenSource _iptal = new();
    private readonly HashSet<TemizlikOgesi> _secili = [];
    private readonly Button _tasi;

    public DiskPenceresi() : base(Dil.C("Tidebar disk temizliği"), 680, 680)
    {
        _tasi = Dugme("", () => { });
        _tasi.Click += async (_, _) => await Tasi();
        Closed += (_, _) => _iptal.Cancel();
        Loaded += async (_, _) => await Tara("");
    }

    private static DiskTemizligi Tarayici()
    {
        var k = Windows.Storage.UserDataPaths.GetDefault();
        // TEMP değişkeni başka yeri gösterebilir; yalnızca Windows'un bilinen geçici klasörüne bakılır.
        var gecici = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp");
        return new(gecici, k.Downloads, [.. new[] { k.Downloads, k.Desktop, k.Documents, k.Videos, k.Pictures, k.Music }.Where(y => y.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)], DateTime.Now);
    }

    private async Task Tara(string sonuc)
    {
        Bas(sonuc);
        Liste.Children.Add(Uzun(Dil.C("Taranıyor, bir dakika kadar sürebilir..."), 13));
        try
        {
            var l = await Task.Run(() => Tarayici().Tara(_iptal.Token), _iptal.Token);
            Yaz(l, sonuc);
        }
        catch (OperationCanceledException) { }
    }

    private void Bas(string sonuc)
    {
        // Düğme her yenilemede yeniden eklenir; önce eski yerinden çıkmalı.
        (_tasi.Parent as Panel)?.Children.Remove(_tasi);
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Disk temizliği"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Seçtiklerin çöp kutusuna taşınır, vazgeçersen oradan geri yükleyebilirsin. Sen seçmeden hiçbir dosya silinmez."), soluk: true));
        if (sonuc.Length > 0) Liste.Children.Add(Kart(Uzun(sonuc, 13)));
    }

    private void Yaz(IReadOnlyList<TemizlikOgesi> l, string sonuc)
    {
        Bas(sonuc);
        _secili.Clear();
        Liste.Children.Add(Sarmal(_tasi, Dugme(Dil.C("Yeniden tara"), async () => await Tara(""))));
        Say();
        Cop();
        var gecici = l.Where(o => o.Tur == TemizlikTuru.Gecici).ToList();
        if (gecici.Count > 0)
        {
            Liste.Children.Add(Baslik(Dil.C("Geçici dosyalar")));
            Liste.Children.Add(Secim(Dil.B($"Bir haftadır kullanılmayan {gecici.Count} öğe, {Indirme.Boyut(gecici.Sum(o => o.Boy))}"), Dil.C("Programların bıraktığı artıklar. Silmek güvenlidir."), gecici, null));
        }
        Bolum(TemizlikTuru.Ayni, Dil.C("Aynı dosyanın kopyaları"), o => Dil.B($"Kalacak olan: {o.Esi}"));
        Bolum(TemizlikTuru.Kurulum, Dil.C("Eski kurulum dosyaları"), o => Dil.B($"{o.Tarih:d MMMM yyyy} tarihli"));
        Bolum(TemizlikTuru.Buyuk, Dil.C("Büyük dosyalar"), o => Path.GetDirectoryName(o.Yol)!);
        if (l.Count == 0) Liste.Children.Add(new Gorsel.Bos("\uE73E", Dil.C("Temizlenecek bir şey bulunmadı.")));

        void Bolum(TemizlikTuru tur, string baslik, Func<TemizlikOgesi, string> alt)
        {
            var b = l.Where(o => o.Tur == tur).ToList();
            if (b.Count == 0) return;
            Liste.Children.Add(Baslik($"{baslik} ({b.Count}, {Indirme.Boyut(b.Sum(o => o.Boy))})"));
            foreach (var o in b) Liste.Children.Add(Secim($"{Path.GetFileName(o.Yol)}, {Indirme.Boyut(o.Boy)}", alt(o), [o], o.Yol));
        }
    }

    private void Cop()
    {
        if (CopKutusu.Bak() is not { Oge: > 0 } c) return;
        Liste.Children.Add(Baslik(Dil.C("Çöp kutusu")));
        var bosalt = Dugme(Dil.C("Boşalt"), async () => { if (CopKutusu.Bosalt()) await Tara(Dil.C("Çöp kutusu boşaltıldı.")); });
        DockPanel.SetDock(bosalt, Dock.Right);
        var y = Yazi(Dil.B($"{c.Oge} öğe, {Indirme.Boyut(c.Boy)}"));
        y.VerticalAlignment = VerticalAlignment.Center;
        y.Margin = new Thickness(4, 0, 0, 0);
        Liste.Children.Add(new DockPanel { Children = { bosalt, y } });
    }

    private DockPanel Secim(string ad, string alt, IReadOnlyList<TemizlikOgesi> ogeler, string? yol)
    {
        var (a, b) = (Yazi(ad), Yazi(alt, 11.5, soluk: true));
        a.TextTrimming = b.TextTrimming = TextTrimming.CharacterEllipsis;
        b.ToolTip = alt;
        var c = new CheckBox { Content = new StackPanel { Children = { a, b } }, Margin = new Thickness(4, 4, 0, 4), VerticalContentAlignment = VerticalAlignment.Center };
        c.SetResourceReference(ForegroundProperty, "Metin");
        AutomationProperties.SetName(c, ad);
        c.Checked += (_, _) => { _secili.UnionWith(ogeler); Say(); };
        c.Unchecked += (_, _) => { _secili.ExceptWith(ogeler); Say(); };
        var p = new DockPanel();
        if (yol is not null)
        {
            var g = Simge("\uE838", Dil.B($"Klasörde göster: {Path.GetFileName(yol)}"), () => Process.Start("explorer.exe", $"/select,\"{yol}\"")?.Dispose());
            DockPanel.SetDock(g, Dock.Right);
            p.Children.Add(g);
        }
        p.Children.Add(c);
        return p;
    }

    private void Say()
    {
        _tasi.Content = _secili.Count == 0 ? Dil.C("Silmek için seç") : Dil.B($"{_secili.Count} öğeyi çöp kutusuna taşı, {Indirme.Boyut(_secili.Sum(o => o.Boy))}");
        _tasi.IsEnabled = _secili.Count > 0;
    }

    private async Task Tasi()
    {
        var secili = _secili.ToList();
        if (MessageBox.Show(this, Dil.B($"{secili.Count} öğe çöp kutusuna taşınsın mı? Vazgeçersen çöp kutusundan geri yükleyebilirsin."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Liste.IsEnabled = false;
        _tasi.Content = Dil.C("Taşınıyor...");
        try
        {
            var giden = await IkonDeposu.KabukIsi(() =>
            {
                var uygun = secili.Where(DiskTemizligi.Silinebilir).ToList();
                CopKutusu.At(uygun.Select(o => o.Yol));
                return uygun.Where(o => !Path.Exists(o.Yol)).ToList();
            });
            var kalan = secili.Count - giden.Count;
            await Tara(Dil.B($"{giden.Count} öğe çöp kutusuna taşındı, {Indirme.Boyut(giden.Sum(o => o.Boy))}. Yer, çöp kutusu boşalınca açılır.") + (kalan > 0 ? Dil.B($" {kalan} öğe kullanıldığı veya değiştiği için yerinde kaldı.") : ""));
        }
        finally { Liste.IsEnabled = true; }
    }
}
