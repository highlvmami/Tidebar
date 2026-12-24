using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Aynı #etiketi taşıyan görev, not, kart ve dosyalar tek yerde. Dosyalar yerinde kalır, yalnızca yolları tutulur.</summary>
internal sealed class EtiketPenceresi : AracPenceresi
{
    private readonly Baglam _b;
    private readonly StackPanel _sol = new(), _sag = new();
    private string? _secili;

    public EtiketPenceresi(Baglam b) : base(Dil.C("Tidebar etiketleri"), 820, 600)
    {
        _b = b;
        var yeni = Kutu(Dil.C("Yeni etiket"), k =>
        {
            var e = Etiketler.Sade(k.Text);
            if (!Etiketler.Gecerli(e)) { b.AdadaGoster(Dil.C("Etiket boşluksuz tek sözcük olmalı")); return; }
            k.Clear();
            _secili = e;
            b.Yan.Degistir(v => v.EtiketDosyalari.TryAdd(e, []));
        });
        var ust = Ipuclu(yeni, Dil.C("Yeni etiket, Enter"));
        DockPanel.SetDock(ust, Dock.Top);
        var sol = new Border { Width = 220, Kose = 16, Padding = new Thickness(12), Margin = new Thickness(0, 0, 14, 0), Background = Palet.OrtuFircasi(16), Child = new DockPanel { Children = { ust, Kaydir(_sol) } } };
        DockPanel.SetDock(sol, Dock.Left);
        var kap = new Border { Kose = 16, Background = Brushes.Transparent, BorderThickness = new Thickness(1.5), BorderBrush = Brushes.Transparent, Padding = new Thickness(10), AllowDrop = true, Child = Kaydir(_sag) };
        kap.DragOver += (_, e) => { e.Handled = true; e.Effects = _secili is not null && e.Data.GetDataPresent(DataFormats.FileDrop) ? e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.Copy & e.AllowedEffects : DragDropEffects.None; if (e.Effects != 0) kap.SetResourceReference(Border.BorderBrushProperty, "Vurgu"); };
        kap.DragLeave += (_, _) => kap.BorderBrush = Brushes.Transparent;
        kap.Drop += (_, e) =>
        {
            kap.BorderBrush = Brushes.Transparent;
            e.Handled = true;
            if (_secili is { } s && e.Data.GetData(DataFormats.FileDrop) is string[] d)
                b.Yan.Degistir(v => { if (!v.EtiketDosyalari.TryGetValue(s, out var l)) v.EtiketDosyalari[s] = l = []; l.AddRange(d.Except(l, StringComparer.OrdinalIgnoreCase).ToList()); });
        };
        Content = new DockPanel { Margin = new Thickness(20, 16, 20, 18), Children = { sol, kap } };
        b.Yan.Degisti += Yaz;
        b.Notlar.Degisti += Yaz;
        Closed += (_, _) => { b.Yan.Degisti -= Yaz; b.Notlar.Degisti -= Yaz; };
        Yaz();
    }

    private IEnumerable<EtiketliOge> Ogeler()
    {
        foreach (var i in _b.Notlar.Isler) yield return new(EtiketTuru.Gorev, i.Metin, i);
        foreach (var k in _b.Yan.Veri.Kanban) yield return new(EtiketTuru.Kart, k.Metin, k);
        foreach (var n in _b.Yan.Veri.YapiskanNotlar) yield return new(EtiketTuru.Yapiskan, n.Metin, n);
        foreach (var s in _b.Notlar.Not.Split('\n')) yield return new(EtiketTuru.Not, s.Trim());
        foreach (var g in _b.Notlar.Gunler) yield return new(EtiketTuru.Gun, g.Ad, g);
        foreach (var l in _b.Yan.Veri.Listem) yield return new(EtiketTuru.Liste, l.Ad, l);
    }

    private void Yaz()
    {
        var hepsi = Etiketler.Topla(Ogeler(), _b.Yan.Veri.EtiketDosyalari);
        if (_secili is null || !hepsi.ContainsKey(_secili)) _secili = hepsi.Keys.FirstOrDefault();
        _sol.Children.Clear();
        _sag.Children.Clear();
        foreach (var (e, l) in hepsi)
        {
            var s = Satir("#" + e, null, () => { _secili = e; Yaz(); }, null, Yazi(l.Count.ToString(), 12, soluk: true));
            var k = new Border { Child = s, Kose = 10, Padding = new Thickness(0, 0, 10, 0), Background = e == _secili ? Palet.OrtuFircasi(34) : Brushes.Transparent };
            _sol.Children.Add(k);
        }
        if (_secili is not { } secili)
        {
            _sag.Children.Add(new Bos("\uE8EC", Dil.C("Bir göreve, nota veya karta #ödev gibi bir etiket yaz, aynı etiketliler burada toplanır.")));
            return;
        }
        var ogeler = hepsi[secili];
        _sag.Children.Add(Yazi("#" + secili, 20, kalin: true));
        _sag.Children.Add(Uzun(Dil.C("Dosyaları buraya sürükleyip bu etikete ekleyebilirsin. Dosyalar yerinden oynamaz."), soluk: true));
        foreach (var g in ogeler.GroupBy(o => o.Tur).OrderBy(g => g.Key))
        {
            _sag.Children.Add(Baslik(Ad(g.Key)));
            foreach (var o in g) _sag.Children.Add(Kart(OgeYap(secili, o)));
        }
        if (_b.Yan.Veri.EtiketDosyalari.TryGetValue(secili, out var bos) && bos.Count == 0 && ogeler.Count == 0)
            _sag.Children.Add(Dugme(Dil.C("Boş etiketi sil"), () => _b.Yan.Degistir(v => v.EtiketDosyalari.Remove(secili))));
    }

    private FrameworkElement OgeYap(string etiket, EtiketliOge o)
    {
        if (o.Tur == EtiketTuru.Dosya)
        {
            var var_ = File.Exists(o.Metin) || Directory.Exists(o.Metin);
            var ad = Path.GetFileName(o.Metin.TrimEnd('\\')) is { Length: > 0 } a ? a : o.Metin;
            return Satir(ad, var_ ? Path.GetDirectoryName(o.Metin) : Dil.C("Dosya artık burada değil"), var_ ? () => DockEkleri.Ac(o.Metin, "") : null, IkonDeposu.Al(o.Metin),
                Simge("\uE711", Dil.B($"Etiketten çıkar: {ad}"), () => _b.Yan.Degistir(v => { if (v.EtiketDosyalari.TryGetValue(etiket, out var l)) l.Remove(o.Metin); }), 26));
        }
        Action ac = o.Asil switch
        {
            OnemliGun => () => _b.SekmeIste("takvim", "sinav"),
            YapilacakIs => () => _b.SekmeIste("notlar", "is"),
            KanbanKarti => () => _b.KomutCalistir("kanban"),
            YapiskanNot n => () => _b.YapiskanGoster?.Invoke(n),
            ListeOgesi => () => _b.PanelSekmesiAc("sol-liste"),
            _ => () => _b.SekmeIste("notlar", "not"),
        };
        var alt = o.Asil switch { YapilacakIs { Bitti: true } => Dil.C("Bitti"), KanbanKarti k => Kanban.Sutunlar[k.Sutun], OnemliGun g => g.Tarih.ToString("d MMMM", Dil.Kultur), _ => null };
        return Satir(o.Metin.Trim().Split('\n')[0], alt, ac);
    }

    private static string Ad(EtiketTuru t) => t switch
    {
        EtiketTuru.Gorev => Dil.C("Görevler"), EtiketTuru.Kart => "Kanban", EtiketTuru.Yapiskan => Dil.C("Yapışkan notlar"), EtiketTuru.Not => Dil.C("Not"),
        EtiketTuru.Gun => Dil.C("Sınavlar"), EtiketTuru.Liste => Dil.C("İzleme ve okuma listesi"), _ => Dil.C("Dosyalar"),
    };
}
