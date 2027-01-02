using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.App.Yan;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using Tidebar.Core.Modul;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Pencereler;

/// <summary>
/// Neyin nerede görüneceğinin tek ekranı. Üstteki küçük ekrandan bir yer seçilir; altta o yerdeki öğeler sürüklenip sıralanır,
/// iki yer arasında taşınır, açılır veya kapatılır. Her değişiklik geri alınabilir.
/// </summary>
internal sealed class YerlesimSayfasi : AyarSayfasi
{
    private const string Suruklenen = "tidebar-yerlesim";
    private const double En = 460, Boy = 259;

    private sealed record Oge(string Kimlik, string Ad, string Simge, bool Acik, Action<bool> Yaz);

    /// <summary>Alttaki sütun: başlığı, öğeleri ve bir öğe bırakılınca yapılacak iş.</summary>
    private sealed record Sutun(string Ad, IReadOnlyList<Oge> Ogeler, Action<string, string?> Koy);

    private readonly Baglam _b;
    private readonly ModulYoneticisi _m;
    private readonly IReadOnlyList<YanSekme> _panelSekmeleri;
    private readonly Canvas _ekran = new() { Width = En, Height = Boy };
    private readonly StackPanel _secenekler = new();
    private readonly Grid _sutunlar = new();
    private readonly Stack<YerlesimDurumu> _geri = new();
    private readonly Button _geriDugmesi;
    private string _bolge = "ada";
    private string? _odak;
    private Point? _basilan;
    private bool _bekliyor, _kapandi, _surgude, _bicimde;

    public YerlesimSayfasi(Baglam b)
    {
        (_b, _m) = (b, b.Moduller!);
        _panelSekmeleri = new YanSekmeler(b, () => null).Hepsi;

        _geriDugmesi = Dugme(Dil.C("Geri al"), GeriAl);
        var kaydet = Kutu(Dil.C("Yerleşimi adıyla kaydet"), t => { if (t.Text.Trim() is { Length: > 0 } ad) { Kaydet(ad); t.Clear(); } });
        (kaydet.Width, kaydet.MaxLength) = (210, 40);
        var ust = Sarmal(YerlesimDugmesi(), _geriDugmesi, Dugme(Dil.C("Varsayılana dön"), () => Uygula(Varsayilan())), Ipuclu(kaydet, Dil.C("Adını yaz, Enter ile kaydet")),
            Dugme(Dil.C("Kendiliğinden değiştir"), () => b.KomutCalistir("yerlesim-kurallari")));
        ((FrameworkElement)ust.Children[3]).Margin = new Thickness(0, 0, 6, 6);
        ust.Margin = new Thickness(0, 0, 0, 10);
        DockPanel.SetDock(ust, Dock.Top);

        var alt = Sarmal(Dugme(Dil.C("Widget galerisi"), () => b.KomutCalistir("widget-galerisi")), Dugme(Dil.C("Kurallar ve profiller"), () => b.KomutCalistir("kurallar")));
        alt.Margin = new Thickness(0, 10, 0, 10);
        DockPanel.SetDock(alt, Dock.Bottom);

        var cerceve = new Border { Child = _ekran, Kose = 14, ClipToBounds = true, BorderThickness = new Thickness(1), Background = Palet.OrtuFircasi(14), VerticalAlignment = VerticalAlignment.Top };
        cerceve.SetResourceReference(Border.BorderBrushProperty, "Kenar");
        DockPanel.SetDock(cerceve, Dock.Left);
        _secenekler.Margin = new Thickness(18, 0, 0, 0);
        var orta = new DockPanel { Margin = new Thickness(0, 0, 0, 12), Children = { cerceve, _secenekler } };
        DockPanel.SetDock(orta, Dock.Top);

        // Pencere daralınca küçük ekran ve seçenekler sıkışmaz, sayfa yana kayar.
        var ic = new DockPanel { Children = { ust, orta, alt, Kaydir(_sutunlar) } };
        var kaydir = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false,
            Content = ic,
        };
        kaydir.SizeChanged += (_, e) => ic.Width = Math.Max(820, e.NewSize.Width - 8);
        Content = kaydir;
        b.Ayarlar.Degisti += Planla;
        _m.DurumDegisti += Planla;
        Yaz();
    }

    public override void Tus(KeyEventArgs e)
    {
        if (e.Key != Key.Z || Keyboard.Modifiers != ModifierKeys.Control || Keyboard.FocusedElement is TextBox) return;
        e.Handled = true;
        GeriAl();
    }

    public override void Birak()
    {
        _kapandi = true;
        _b.Ayarlar.Degisti -= Planla;
        _m.DurumDegisti -= Planla;
    }

    private Ayarlar A => _b.Ayarlar.Simdiki;

    /// <summary>Bir işte ayar birkaç kez değişebilir; ekran bir kez yenilenir.</summary>
    private void Planla()
    {
        // Sürgü kayarken ekran yenilenirse sürgü imlecin altından kaçar.
        if (_bekliyor || _surgude) return;
        _bekliyor = true;
        Dispatcher.InvokeAsync(() => { _bekliyor = false; if (!_kapandi) Yaz(); });
    }

    // Değişiklikler

    private ModulTanimi? Tanim(string kimlik) => _m.Tanimlar.FirstOrDefault(t => t.Kimlik == kimlik);
    private bool Acik(string kimlik) => Tanim(kimlik) is { } t && _m.AcikMi(t);

    private IEnumerable<string> Izlenen => YerlesimIsleri.Izlenen(_b);
    private YerlesimDurumu Durum() => YerlesimIsleri.Durum(_b);

    /// <summary>Yerleşimi değiştiren her iş buradan geçer ki geri alınabilsin.</summary>
    private void Yap(Action is_)
    {
        var once = Durum();
        is_();
        var sonra = Durum();
        if (once.Ayni(sonra)) return;
        _geri.Push(once);
        AdayiYenile(once, sonra);
        Planla();
    }

    private void Degistir(Action<Ayarlar> i) => Yap(() => _b.Ayarlar.Degistir(i));
    private void AcKapat(string kimlik, bool acik) => Yap(() => { if (Tanim(kimlik) is { } t) _m.AcKapat(t, acik); });
    private void Uygula(YerlesimDurumu d) => Degistir(a => Yerlesim.Uygula(a, d));

    private void GeriAl()
    {
        if (!_geri.TryPop(out var d)) return;
        var once = Durum();
        _b.Ayarlar.Degistir(a => Yerlesim.Uygula(a, d));
        AdayiYenile(once, d);
        Planla();
    }

    private void AdayiYenile(YerlesimDurumu once, YerlesimDurumu sonra) => YerlesimIsleri.AdayiYenile(_b, once, sonra);

    private YerlesimDurumu Varsayilan() => new()
    {
        PanelSol = [.. Yerlesim.VarsayilanSol], PanelSag = [.. Yerlesim.VarsayilanSag], DockBas = [.. Yerlesim.VarsayilanDockBas], DockSon = [.. Yerlesim.VarsayilanDockSon], DockKose = [.. Yerlesim.VarsayilanDockKose],
        Hizli = [.. Yerlesim.VarsayilanHizli], Koseler = [.. A.Koseler], Moduller = Izlenen.ToDictionary(k => k, k => Tanim(k)!.VarsayilanAcik),
    };

    private void Kaydet(string ad)
    {
        var d = Durum();
        _b.Ayarlar.Degistir(a => a.Yerlesimler = [.. a.Yerlesimler.Where(y => y.Ad != ad), new KayitliYerlesim { Ad = ad, Durum = d }]);
        _b.AdadaGoster(Dil.B($"{ad} yerleşimi kaydedildi"));
    }

    private Button YerlesimDugmesi()
    {
        Button d = null!;
        d = Dugme(Dil.C("Yerleşim seç"), () =>
        {
            var m = new ContextMenu { PlacementTarget = d, Placement = PlacementMode.Bottom };
            foreach (var (ad, aciklama, acik) in Yerlesim.Hazirlar)
                DockEkleri.Ekle(m, Dil.C(ad), () => { var s = Durum(); Uygula(Yerlesim.HazirKur(acik, YerlesimIsleri.Bolgeler, s)); }).ToolTip = Dil.C(aciklama);
            if (A.Yerlesimler.Count > 0) m.Items.Add(new Separator());
            foreach (var y in A.Yerlesimler)
            {
                var u = new MenuItem { Header = y.Ad };
                DockEkleri.Ekle(u, Dil.C("Uygula"), () => Uygula(y.Durum));
                DockEkleri.Ekle(u, Dil.C("Sil"), () =>
                {
                    if (MessageBox.Show(Pencere, Dil.B($"{y.Ad} yerleşimi silinsin mi?"), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                        _b.Ayarlar.Degistir(a => a.Yerlesimler = [.. a.Yerlesimler.Where(x => x.Ad != y.Ad)]);
                });
                m.Items.Add(u);
            }
            m.IsOpen = true;
        });
        return d;
    }

    // Öğeler

    private Oge ModulOgesi(string kimlik, string? ad = null, string? simge = null) =>
        new(kimlik, ad ?? Tanim(kimlik)?.Ad ?? kimlik, simge ?? ModulResmi.SimgeBul(kimlik), Acik(kimlik), a => AcKapat(kimlik, a));

    private Oge GizliOge(string kimlik, string ad, string simge, Func<Ayarlar, List<string>> al, Action<Ayarlar, List<string>> yaz) =>
        new(kimlik, ad, simge, !al(A).Contains(kimlik), acik => Degistir(a => yaz(a, [.. al(a).Where(k => k != kimlik), .. acik ? Array.Empty<string>() : [kimlik]])));

    private List<Oge> AdaOgeleri()
    {
        // Modülü olan sekme modülüyle açılır; saat, notlar ve eklenti sekmeleri yalnızca gizlenir.
        var bilinen = SekmeGruplari.Hepsi.SelectMany(g => g.Sekmeler).ToHashSet();
        var l = _m.Tanimlar.Where(t => bilinen.Contains(t.Kimlik)).Select(t => ModulOgesi(t.Kimlik)).ToList();
        Oge Temel(string kimlik, string ad, string simge) => GizliOge(kimlik, ad, simge, a => a.AdaGizli, (a, g) => a.AdaGizli = g);
        l.AddRange(_b.Sekmeler.Where(s => l.All(o => o.Kimlik != s.Kimlik)).Select(s => Temel(s.Kimlik, s.Ad, s.Simge)).ToList());
        l.Insert(l.FindIndex(o => o.Kimlik == "ozet") + 1, Temel("saat", Dil.C("Saat"), "\uE823"));
        var ozet = l.FindIndex(o => o.Kimlik == "ozet");
        if (ozet > 0) { var o = l[ozet]; var s = l[ozet + 1]; l.RemoveRange(ozet, 2); l.InsertRange(0, [o, s]); }
        if (!_b.NotlarPanelde) l.Add(Temel("notlar", Dil.C("Notlar"), "\uE70B"));
        return Siralama.Uygula(l, A.AdaSekmeSirasi, o => o.Kimlik);
    }

    private static readonly (string Kimlik, string Ad, string Simge)[] HizliBolumler =
    [
        ("baglanti", Dil.C("Wi-Fi ve Bluetooth"), "\uE701"), ("hafif", Dil.C("Hafif mod"), "\uE945"), ("ses", Dil.C("Ses ve parlaklık"), "\uE767"),
        ("kisayol", Dil.C("Windows kısayolları"), "\uE8FD"), ("pil", Dil.C("Pil"), "\uE83F"),
    ];

    private static readonly (string Kimlik, string Ad, string Simge)[] BaslatBolumleri =
    [
        ("sabit", Dil.C("Sabitlenenler"), "\uE718"), ("liste", Dil.C("Bütün uygulamalar"), "\uE8FD"), ("kisayol", Dil.C("Belgeler, İndirilenler ve ayarlar"), "\uE8B7"), ("guc", Dil.C("Güç düğmeleri"), "\uE7E8"),
    ];

    private IReadOnlyList<Oge> PanelOgeleri(IEnumerable<string> l) => [.. l.Select(k => _panelSekmeleri.First(s => s.Kimlik == k)).Select(s => ModulOgesi(s.Kimlik, s.Ad, s.Simge))];
    private IReadOnlyList<Oge> DockOgeleri(IEnumerable<string> l) => [.. l.Select(k => ModulOgesi(k, DockAdi(k)))];
    private string DockAdi(string kimlik) { var ad = (Tanim(kimlik)?.Ad ?? kimlik).Replace("Dock: ", ""); return char.ToUpper(ad[0], Dil.Kultur) + ad[1..]; }

    private IReadOnlyList<Sutun> Sutunlar()
    {
        switch (_bolge)
        {
            case "ada":
                var ada = AdaOgeleri();
                return [new(Dil.C("Adanın sekmeleri, soldan sağa"), ada, (k, o) => Degistir(a => a.AdaSekmeSirasi = Yerlesim.Koy(ada.Select(x => x.Kimlik), k, o)))];
            case "panel":
                var (sol, sag) = Yerlesim.Paneller(A);
                return
                [
                    new(Dil.C("Sol panel"), PanelOgeleri(sol), (k, o) => Degistir(a => (a.PanelSol, a.PanelSag) = (Yerlesim.Koy(sol, k, o), [.. sag.Where(x => x != k)]))),
                    new(Dil.C("Sağ panel"), PanelOgeleri(sag), (k, o) => Degistir(a => (a.PanelSol, a.PanelSag) = ([.. sol.Where(x => x != k)], Yerlesim.Koy(sag, k, o)))),
                ];
            case "dock":
                var (bas, son, kose) = Yerlesim.Dock(A);
                Action<string, string?> Tasi(int yer) => (k, o) =>
                {
                    List<string>[] l = [kose, bas, son];
                    var y = l.Select((x, i) => i == yer ? Yerlesim.Koy(x, k, o) : [.. x.Where(z => z != k)]).ToArray();
                    Degistir(a => (a.DockEkKose, a.DockEkBas, a.DockEkSon) = (y[0], y[1], y[2]));
                };
                return
                [
                    new(Dil.C("Sol alt köşe"), DockOgeleri(kose), Tasi(0)),
                    new(Dil.C("Uygulamalardan önce"), DockOgeleri(bas), Tasi(1)),
                    new(Dil.C("Uygulamalardan sonra"), DockOgeleri(son), Tasi(2)),
                ];
            case "hizli":
                var hizli = Yerlesim.Hizli(A);
                return [new(Dil.C("Hızlı ayarların bölümleri, yukarıdan aşağı"),
                    [.. hizli.Select(k => HizliBolumler.First(h => h.Kimlik == k)).Select(h => GizliOge(h.Kimlik, h.Ad, h.Simge, a => a.HizliGizli, (a, g) => a.HizliGizli = g))],
                    (k, o) => Degistir(a => a.HizliSirasi = Yerlesim.Koy(hizli, k, o)))];
            case "baslat":
                var baslat = Yerlesim.Baslat(A);
                return [new(Dil.C("Başlat menüsünün bölümleri, yukarıdan aşağı"),
                    [.. baslat.Select(k => BaslatBolumleri.First(h => h.Kimlik == k)).Select(h => GizliOge(h.Kimlik, h.Ad, h.Simge, a => a.BaslatGizli, (a, g) => a.BaslatGizli = g))],
                    (k, o) => Degistir(a => a.BaslatSirasi = Yerlesim.Koy(baslat, k, o)))];
            default: return [];
        }
    }

    // Çizim

    private void Yaz()
    {
        var odakli = _odak ?? (Keyboard.FocusedElement as FrameworkElement)?.Tag as string;
        _odak = null;
        _geriDugmesi.IsEnabled = _geri.Count > 0;
        var sutunlar = Sutunlar();
        EkraniCiz();
        SecenekleriYaz();
        _sutunlar.Children.Clear();
        _sutunlar.ColumnDefinitions.Clear();
        if (_bolge == "kose") { _sutunlar.Children.Add(KoseSecimleri()); return; }
        for (var i = 0; i < sutunlar.Count; i++)
        {
            _sutunlar.ColumnDefinitions.Add(new ColumnDefinition());
            var s = SutunYap(sutunlar, i);
            Grid.SetColumn(s, i);
            _sutunlar.Children.Add(s);
        }
        if (odakli is null) return;
        Dispatcher.InvokeAsync(() => _satirlar.GetValueOrDefault(odakli)?.Focus(), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private readonly Dictionary<string, Border> _satirlar = [];

    private Border SutunYap(IReadOnlyList<Sutun> hepsi, int sira)
    {
        var s = hepsi[sira];
        if (sira == 0) _satirlar.Clear();
        // Tek sütunda çok sekme olunca iki sıra hâlinde dizilir.
        Panel liste = hepsi.Count == 1 ? new UniformGrid { Columns = 2, VerticalAlignment = VerticalAlignment.Top } : new StackPanel();
        foreach (var o in s.Ogeler) liste.Children.Add(_satirlar[o.Kimlik] = Satir(hepsi, sira, o));
        if (s.Ogeler.Count == 0) liste.Children.Add(Uzun(Dil.C("Buraya bir öğe sürükle."), soluk: true));
        var ad = Baslik(s.Ad);
        DockPanel.SetDock(ad, Dock.Top);
        var kap = new Border
        {
            Kose = 14, Padding = new Thickness(10, 0, 10, 10), Margin = new Thickness(sira == 0 ? 0 : 6, 0, sira == hepsi.Count - 1 ? 0 : 6, 0), Background = Palet.OrtuFircasi(14), AllowDrop = true,
            Child = new DockPanel { Children = { ad, liste } },
        };
        kap.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(Suruklenen) ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
        kap.Drop += (_, e) => Birak(e, s, null);
        return kap;
    }

    private void Birak(DragEventArgs e, Sutun s, string? onune)
    {
        e.Handled = true;
        if (e.Data.GetData(Suruklenen) is string k) Dispatcher.InvokeAsync(() => { _odak = k; s.Koy(k, onune); });
    }

    private Border Satir(IReadOnlyList<Sutun> hepsi, int sira, Oge o)
    {
        var s = hepsi[sira];
        var otekiler = Enumerable.Range(0, hepsi.Count).Where(i => i != sira).ToList();
        var ic = new DockPanel();
        var anahtar = new CheckBox { Style = Kaynak<Style>("Anahtar"), IsChecked = o.Acik, Focusable = true, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(anahtar, Dil.B($"{o.Ad} görünsün"));
        // Click değil: ekran okuyucu anahtarı tıklamadan çevirir.
        anahtar.Checked += (_, _) => { _odak = o.Kimlik; o.Yaz(true); };
        anahtar.Unchecked += (_, _) => { _odak = o.Kimlik; o.Yaz(false); };
        DockPanel.SetDock(anahtar, Dock.Right);
        ic.Children.Add(anahtar);
        void Oteki(int yeni) { _odak = o.Kimlik; hepsi[yeni].Koy(o.Kimlik, null); }
        // Üç sütunda nereye gideceği belirsiz kalır; orada menü ve sürükleme kullanılır.
        if (otekiler.Count == 1)
        {
            var t = Simge("\uE8AB", Dil.B($"Taşı: {hepsi[otekiler[0]].Ad}"), () => Oteki(otekiler[0]), 28);
            t.Margin = new Thickness(0, 0, 8, 0);
            DockPanel.SetDock(t, Dock.Right);
            ic.Children.Add(t);
        }
        var tutamac = SimgeYazisi("\uE76F", 13);
        (tutamac.Opacity, tutamac.Margin) = (0.45, new Thickness(0, 0, 10, 0));
        var simge = SimgeYazisi(o.Simge, 15);
        (simge.Width, simge.Margin) = (22, new Thickness(0, 0, 8, 0));
        if (o.Acik) simge.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
        ic.Children.Add(tutamac);
        ic.Children.Add(simge);
        var yazi = Yazi(o.Ad);
        yazi.Opacity = o.Acik ? 1 : 0.6;
        ic.Children.Add(yazi);

        var satir = Kart(ic);
        (satir.Margin, satir.Cursor, satir.Focusable, satir.AllowDrop, satir.Tag, satir.FocusVisualStyle) = (new Thickness(3), Cursors.SizeAll, true, true, o.Kimlik, Kaynak<Style>("OdakCizgisi"));
        AutomationProperties.SetName(satir, o.Ad);
        AutomationProperties.SetHelpText(satir, Dil.C("Ctrl ve ok tuşlarıyla taşınır"));
        satir.MouseLeftButtonDown += (_, e) => { _basilan = e.GetPosition(this); satir.Focus(); };
        satir.MouseLeftButtonUp += (_, _) => _basilan = null;
        satir.MouseMove += (_, e) =>
        {
            if (_basilan is not { } b || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - b).Length < 6) return;
            _basilan = null;
            satir.Opacity = 0.4;
            DragDrop.DoDragDrop(satir, new DataObject(Suruklenen, o.Kimlik), DragDropEffects.Move);
            satir.Opacity = 1;
        };
        satir.DragEnter += (_, e) => { if (e.Data.GetDataPresent(Suruklenen)) Isaretle(satir, true); };
        satir.DragLeave += (_, _) => Isaretle(satir, false);
        satir.Drop += (_, e) => { Isaretle(satir, false); Birak(e, s, o.Kimlik); };

        var sirada = s.Ogeler.Select(x => x.Kimlik).ToList();
        var yer = sirada.IndexOf(o.Kimlik);
        void Kaydir(int yon)
        {
            var y = yer + yon;
            if (y < 0 || y >= sirada.Count) return;
            _odak = o.Kimlik;
            s.Koy(o.Kimlik, yon < 0 ? sirada[y] : sirada.ElementAtOrDefault(y + 1));
        }
        satir.KeyDown += (_, e) =>
        {
            if (e.OriginalSource != satir) return;
            if (e.Key == Key.Space) { e.Handled = true; _odak = o.Kimlik; o.Yaz(!o.Acik); return; }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key is Key.Up or Key.Down) { e.Handled = true; Kaydir(e.Key == Key.Up ? -1 : 1); }
            else if (e.Key is Key.Left or Key.Right && otekiler.Contains(sira + (e.Key == Key.Right ? 1 : -1))) { e.Handled = true; Oteki(sira + (e.Key == Key.Right ? 1 : -1)); }
        };
        var m = new ContextMenu();
        if (yer > 0) DockEkleri.Ekle(m, Dil.C("Öne al"), () => Kaydir(-1));
        if (yer < sirada.Count - 1) DockEkleri.Ekle(m, Dil.C("Geriye al"), () => Kaydir(1));
        if (yer > 0) DockEkleri.Ekle(m, Dil.C("En başa al"), () => { _odak = o.Kimlik; s.Koy(o.Kimlik, sirada[0]); });
        foreach (var i in otekiler) DockEkleri.Ekle(m, Dil.B($"Taşı: {hepsi[i].Ad}"), () => Oteki(i));
        satir.ContextMenu = m;
        return satir;
    }

    /// <summary>Bırakılınca öğenin geleceği yeri gösterir.</summary>
    private static void Isaretle(Border b, bool acik)
    {
        b.BorderThickness = new Thickness(acik ? 2 : 0);
        b.SetResourceReference(Border.BorderBrushProperty, "Vurgu");
    }

    private static TextBlock SimgeYazisi(string simge, double boyut) => new() { Text = simge, Style = Kaynak<Style>("Simge"), FontSize = boyut, VerticalAlignment = VerticalAlignment.Center };

    private void SecenekleriYaz()
    {
        _secenekler.Children.Clear();
        var (ad, aciklama, ayar) = _bolge switch
        {
            "ada" => (Dil.C("Dinamik ada"), Dil.C("Sekmeleri sürükleyip sırala, istemediğini kapat. İlk sıradaki sekme ada açılınca görünür."), "ada"),
            "dock" => ("Dock", Dil.C("Müzik, saat, pil ve çöp kutusu gibi ekleri uygulamaların önüne veya arkasına koy."), "dock"),
            "panel" => (Dil.C("Yan paneller"), Dil.C("Her sekme iki panelden birinde durabilir. Öteki sütuna sürükleyerek taşı."), "panel"),
            "hizli" => (Dil.C("Hızlı ayarlar"), Dil.C("Dock'taki hızlı ayarlar düğmesiyle açılan kartın bölümleri."), "genel"),
            "baslat" => (Dil.C("Başlat menüsü"), Dil.C("Bölümleri sırala, istemediğini kapat. Kapalı liste arama yapınca yine çıkar."), "genel"),
            _ => (Dil.C("Köşe kısayolları"), Dil.C("İmleç köşede kısa süre durunca seçtiğin komut çalışır."), "pencere"),
        };
        var l = _secenekler.Children;
        l.Add(Yazi(ad, 18, kalin: true));
        if (_bolge != "kose")
        {
            var gecis = Dugme(_bicimde ? Dil.C("Ayarlara dön") : Dil.C("Boyut ve renk"), () => { _bicimde = !_bicimde; Yaz(); });
            (gecis.HorizontalAlignment, gecis.Margin) = (HorizontalAlignment.Left, new Thickness(0, 6, 0, 4));
            if (_bicimde) { l.Add(gecis); BicimYaz(l); return; }
            l.Add(Uzun(aciklama, soluk: true));
            l.Add(gecis);
        }
        else l.Add(Uzun(aciklama, soluk: true));
        switch (_bolge)
        {
            case "ada":
                l.Add(AnahtarSatiri("ada"));
                GorunumSecimi();
                l.Add(AnahtarSatiri("ada-grup", Dil.C("Gruplu sekmeler (sıra grubun içinde geçerli olur)")));
                l.Add(SecimSatiri(Dil.C("Saatin yanında"), Ada.HapEkleri.Secenekler.Select(s => s.Ad), Ada.HapEkleri.Secenekler.ToList().FindIndex(s => s.Kimlik == A.HapEki), (a, i) => a.HapEki = Ada.HapEkleri.Secenekler[i].Kimlik));
                break;
            case "dock":
                l.Add(AnahtarSatiri("dock"));
                l.Add(SecimSatiri(Dil.C("Dock'un yeri"), DockMenusu.Kenarlar, (int)A.DockKenar, (a, i) => a.DockKenar = (DockKenar)i));
                l.Add(SecimSatiri(Dil.C("Zemin"), DockMenusu.Zeminler, (int)A.DockZemini, (a, i) => a.DockZemini = (DockZemini)i));
                l.Add(SecimSatiri(Dil.C("Ne zaman gizlensin"), [Dil.C("Üstüne pencere gelince"), Dil.C("Her zaman"), Dil.C("Hiçbir zaman"), Dil.C("Hiçbir zaman, pencereler önünde bitsin")], (int)A.DockGizlenme, (a, i) => a.DockGizlenme = (DockGizlenme)i));
                break;
            case "panel":
                l.Add(AnahtarSatiri("sol-panel"));
                l.Add(AnahtarSatiri("sag-panel"));
                GorunumSecimi();
                l.Add(SecimSatiri(Dil.C("Açılması"), [Dil.C("Kenara yaklaşınca"), Dil.C("Tıklayınca")], A.PanelYaklasinca ? 0 : 1, (a, i) => a.PanelYaklasinca = i == 0));
                break;
            case "hizli": l.Add(AnahtarSatiri("hizli-ayarlar")); GorunumSecimi(); break;
            case "baslat":
                l.Add(AnahtarSatiri("baslat"));
                GorunumSecimi();
                l.Add(SecimSatiri(Dil.C("Görünümü"), [Dil.C("Liste"), Dil.C("Izgara"), Dil.C("Tam ekran")], (int)A.BaslatGorunumu, (a, i) => a.BaslatGorunumu = (BaslatGorunumu)i));
                break;
            default: l.Add(AnahtarSatiri("kose")); break;
        }
        void GorunumSecimi() => l.Add(SecimSatiri(Dil.C("Tasarımı"), [_bolge == "panel" ? Dil.C("Çekmece") : Dil.C("Adacıklar"), Dil.C("Tek parça (eski)")], A.EskiGorunum.Contains(_bolge) ? 1 : 0, (a, i) =>
        {
            a.EskiGorunum.Remove(_bolge);
            if (i == 1) a.EskiGorunum.Add(_bolge);
            // Ada hep açık durur, yeni tasarım için yeniden kurulur.
            if (_bolge == "ada") Dispatcher.InvokeAsync(_b.SekmeleriYenile);
        }));
        var git = Dugme(Dil.C("Bu bölümün bütün ayarları"), () => _b.AyarBolumuAc(ayar));
        (git.HorizontalAlignment, git.Margin) = (HorizontalAlignment.Left, new Thickness(0, 8, 0, 0));
        l.Add(git);
    }

    /// <summary>Seçili yerin boyu, köşesi ve rengi.</summary>
    private void BicimYaz(UIElementCollection l)
    {
        if (_bolge == "ada")
        {
            l.Add(SurguSatiri(Dil.C("Kapalı ada eni"), 110, 260, A.AdaHapEni, (a, d) => a.AdaHapEni = d));
            l.Add(SurguSatiri(Dil.C("Kapalı ada boyu"), 28, 46, A.AdaHapBoyu, (a, d) => a.AdaHapBoyu = d));
            l.Add(SurguSatiri(Dil.C("Açık ada eni"), 380, 620, A.AdaKartEni, (a, d) => a.AdaKartEni = d));
            l.Add(SurguSatiri(Dil.C("Köşe yuvarlaklığı"), 0, 100, A.AdaKose, (a, d) => a.AdaKose = d, "%"));
        }
        if (_bolge == "dock") l.Add(SurguSatiri(Dil.C("Dock boyu"), 28, 56, A.DockBoyu, (a, d) => a.DockBoyu = d));
        if (_bolge == "panel")
        {
            l.Add(SurguSatiri(Dil.C("Panel eni"), Ayarlar.EnAzPanelEni, Ayarlar.EnCokPanelEni, A.PanelEni, (a, d) => a.PanelEni = d));
            l.Add(SurguSatiri(Dil.C("Panel boyu"), Ayarlar.EnAzPanelBoyu, Ayarlar.EnCokPanelBoyu, A.PanelBoyu, (a, d) => a.PanelBoyu = d));
            l.Add(Uzun(Dil.C("Yeni ölçü panel bir sonraki açılışında görünür. Ekrana sığmayan boy kısalır."), 12, soluk: true));
        }
        if (_bolge is "hizli" or "baslat") l.Add(Uzun(Dil.C("Bu renk başlat menüsünde ve aramada da kullanılır."), 12, soluk: true));
        var parca = Parca;
        l.Add(RenkSatiri(parca));
        var dolu = (int)Math.Round((A.ParcaBicimleri.GetValueOrDefault(parca) ?? new()).Doluluk(Palet.Tek.Tema) * 100);
        l.Add(SurguSatiri(Dil.C("Zeminin doluluğu"), (int)(ParcaBicimi.EnAzCam * 100), 100, dolu, (a, d) => Bicim(a, parca, b => b.Cam = d / 100.0), "%"));
        l.Add(Uzun(Dil.C("Yazılar okunsun diye çok açık veya çok koyu renkler temaya yaklaştırılır, parlak zeminde doluluk kendiliğinden artar."), 12, soluk: true));
        var sifirla = Dugme(Dil.C("Bu yerin görünümünü sıfırla"), () =>
        {
            var ilk = new Ayarlar();
            _b.Ayarlar.Degistir(a =>
            {
                if (_bolge == "ada") (a.AdaHapEni, a.AdaHapBoyu, a.AdaKartEni, a.AdaKose) = (ilk.AdaHapEni, ilk.AdaHapBoyu, ilk.AdaKartEni, ilk.AdaKose);
                if (_bolge == "dock") a.DockBoyu = ilk.DockBoyu;
                if (_bolge == "panel") (a.PanelEni, a.PanelBoyu) = (ilk.PanelEni, ilk.PanelBoyu);
                a.ParcaBicimleri.Remove(parca);
            });
        });
        (sifirla.HorizontalAlignment, sifirla.Margin) = (HorizontalAlignment.Left, new Thickness(0, 8, 0, 0));
        l.Add(sifirla);
    }

    private string Parca => _bolge is "hizli" or "baslat" ? "menu" : _bolge;

    private static void Bicim(Ayarlar a, string parca, Action<ParcaBicimi> yaz)
    {
        if (!a.ParcaBicimleri.TryGetValue(parca, out var b)) a.ParcaBicimleri[parca] = b = new();
        yaz(b);
        if (b.Bos) a.ParcaBicimleri.Remove(parca);
    }

    private static readonly (string Renk, string Ad)[] Renkler =
    [
        ("", Dil.C("Temanın rengi")), ("#1E5FD0", Dil.C("Mavi")), ("#0E8F8A", Dil.C("Turkuaz")), ("#2E8B45", Dil.C("Yeşil")), ("#B07A10", Dil.C("Amber")),
        ("#C0392B", Dil.C("Kırmızı")), ("#C2388A", Dil.C("Pembe")), ("#6C3FC5", Dil.C("Mor")), ("#5A6570", Dil.C("Gri")),
    ];

    /// <summary>Hazır renkler ekranda görünecekleri tonla, yanında kendi rengin için kutu.</summary>
    private FrameworkElement RenkSatiri(string parca)
    {
        var simdiki = A.ParcaBicimleri.GetValueOrDefault(parca)?.Renk ?? "";
        void Sec(string renk) { _b.Ayarlar.Degistir(a => Bicim(a, parca, b => b.Renk = renk)); }
        var p = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var (renk, ad) in Renkler)
        {
            var (r, g, b) = new ParcaBicimi { Renk = renk }.Zemin(Palet.Tek.Tema);
            var daire = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = new SolidColorBrush(Color.FromRgb(r, g, b)), BorderThickness = new Thickness(renk == simdiki ? 2.5 : 1) };
            daire.SetResourceReference(Border.BorderBrushProperty, renk == simdiki ? "Vurgu" : "Kenar");
            if (renk.Length == 0) daire.Child = new TextBlock { Text = "\uE777", Style = Kaynak<Style>("Simge"), FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var d = Simge("", renk == simdiki ? Dil.B($"{ad}, seçili") : ad, () => Sec(renk), 32);
            d.Content = daire;
            p.Children.Add(d);
        }
        var kutu = Kutu(Dil.C("Kendi rengin"), t => { if (Tema.Renk(t.Text.Trim()) is not null) Sec(t.Text.Trim().ToUpperInvariant()); });
        (kutu.Width, kutu.MaxLength) = (110, 7);
        if (Renkler.All(x => x.Renk != simdiki)) kutu.Text = simdiki;
        p.Children.Add(Ipuclu(kutu, "#1E5FD0"));
        return p;
    }

    /// <summary>Sürgü durunca kaydeder; her adımda dosyaya yazmaz.</summary>
    private DockPanel SurguSatiri(string ad, int enAz, int enCok, int deger, Action<Ayarlar, int> yaz, string birim = "")
    {
        string Metin(double d) => birim == "%" ? Dil.B($"%{d:0}") : $"{d:0}";
        var sayi = Yazi(Metin(deger), soluk: true);
        (sayi.Width, sayi.TextAlignment, sayi.VerticalAlignment) = (40, TextAlignment.Right, VerticalAlignment.Center);
        var s = new Slider { Minimum = enAz, Maximum = enCok, Value = deger, SmallChange = 1, LargeChange = Math.Max(1, (enCok - enAz) / 10), Width = 190, IsSnapToTickEnabled = true, TickFrequency = 1, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(s, ad);
        var bekle = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        void Kaydet()
        {
            if (!bekle.IsEnabled) return;
            bekle.Stop();
            _surgude = true;
            try { _b.Ayarlar.Degistir(a => yaz(a, (int)s.Value)); }
            finally { _surgude = false; }
        }
        bekle.Tick += (_, _) => Kaydet();
        s.ValueChanged += (_, _) => { sayi.Text = Metin(s.Value); bekle.Stop(); bekle.Start(); };
        s.Unloaded += (_, _) => Kaydet();
        DockPanel.SetDock(sayi, Dock.Right);
        DockPanel.SetDock(s, Dock.Right);
        var y = Yazi(ad);
        y.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Margin = new Thickness(0, 4, 0, 4), Children = { sayi, s, y } };
    }

    private DockPanel AnahtarSatiri(string modul, string? ad = null)
    {
        ad ??= Tanim(modul)?.Ad ?? modul;
        var c = new CheckBox { Style = Kaynak<Style>("Anahtar"), IsChecked = Acik(modul), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(c, ad);
        c.Checked += (_, _) => AcKapat(modul, true);
        c.Unchecked += (_, _) => AcKapat(modul, false);
        DockPanel.SetDock(c, Dock.Right);
        var y = Arayuz.Uzun(ad, 13);
        y.VerticalAlignment = VerticalAlignment.Center;
        return new DockPanel { Margin = new Thickness(0, 4, 0, 4), Children = { c, y } };
    }

    private DockPanel SecimSatiri(string ad, IEnumerable<string> secenekler, int secili, Action<Ayarlar, int> yaz)
    {
        var c = AracPenceresi.Secim(secenekler, ad, 190);
        (c.SelectedIndex, c.Margin) = (Math.Max(0, secili), new Thickness(0));
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) Degistir(a => yaz(a, c.SelectedIndex)); };
        DockPanel.SetDock(c, Dock.Right);
        return new DockPanel { Margin = new Thickness(0, 4, 0, 4), Children = { c, Yazi(ad) } };
    }

    private StackPanel KoseSecimleri()
    {
        var p = new StackPanel();
        List<(string Kimlik, string Ad)> komutlar = [("", Dil.C("Kapalı")), .. _b.Komutlar.Select(k => (k.Kimlik, k.Ad))];
        string[] adlar = [Dil.C("Sol üst"), Dil.C("Sağ üst"), Dil.C("Sol alt"), Dil.C("Sağ alt")];
        for (var i = 0; i < 4; i++)
        {
            var n = i;
            var simdiki = A.Koseler.ElementAtOrDefault(i) ?? "";
            // Modülü kapalı olduğu için listede olmayan komut kaybolmasın.
            if (komutlar.All(k => k.Kimlik != simdiki)) komutlar.Add((simdiki, simdiki));
            var s = SecimSatiri(adlar[i], komutlar.Select(k => k.Ad), komutlar.FindIndex(k => k.Kimlik == simdiki), (a, x) =>
                a.Koseler = [.. a.Koseler.Concat(Enumerable.Repeat("", 4)).Take(4).Select((k, y) => y == n ? komutlar[x].Kimlik : k)]);
            ((ComboBox)s.Children[0]).Width = 320;
            var kart = Kart(s);
            kart.Margin = new Thickness(0, 0, 0, 6);
            p.Children.Add(kart);
        }
        return p;
    }

    // Küçük ekran

    private static readonly ControlTemplate BolgeBicimi = (ControlTemplate)XamlReader.Parse("""
        <ControlTemplate TargetType='RadioButton' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
            <Border x:Name='B' Background='{DynamicResource Ortu1A}' BorderBrush='{DynamicResource Kenar}' BorderThickness='1.5' CornerRadius='{DynamicResource KoseOrta}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' /></Border>
            <ControlTemplate.Triggers>
                <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='{DynamicResource Ortu2E}' /></Trigger>
                <Trigger Property='IsChecked' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='{DynamicResource Vurgu}' /><Setter TargetName='B' Property='Background' Value='{DynamicResource Ortu26}' /></Trigger>
            </ControlTemplate.Triggers>
        </ControlTemplate>
        """);

    /// <summary>Ekranın küçüğü: her yer gerçekte durduğu kenarda, içinde açık öğelerin simgeleriyle.</summary>
    private void EkraniCiz()
    {
        _ekran.Children.Clear();
        var (sol, sag) = Yerlesim.Paneller(A);
        var (bas, son, kose) = Yerlesim.Dock(A);
        IEnumerable<string> Simgeler(IEnumerable<Oge> l) => l.Where(o => o.Acik).Select(o => o.Simge);

        var ada = Simgeler(AdaOgeleri()).ToList();
        const double AdaEn = 176;
        var adaSol = Math.Clamp((A.AdaYatay ?? 0.5) * En - AdaEn / 2, 34, En - AdaEn - 34);
        var adaUst = 6.0;
        if (A.AdaBicimi != KutuBicimi.Serbest)
        {
            adaSol = Core.Kutu.Solda(A.AdaBicimi) ? 34 : En - AdaEn - 34;
            if (Core.Kutu.Altta(A.AdaBicimi) || Core.Kutu.Kenarli(A.AdaBicimi) && A.AdaDikey > 0.5) adaUst = Boy - 84;
        }
        Bolge("ada", Dil.C("Dinamik ada"), Acik("ada"), adaSol, adaUst, AdaEn, 40, Dizi(ada, 9, yatay: true));

        const double PanelEn = 74, PanelUst = 54, PanelBoy = 140;
        var solPay = A.DockKenar == DockKenar.Sol ? 44 : 8;
        var sagPay = A.DockKenar == DockKenar.Sag ? 44 : 8;
        Bolge("panel", Dil.C("Sol panel"), Acik("sol-panel"), solPay, PanelUst, PanelEn, PanelBoy, Dizi(Simgeler(PanelOgeleri(sol)), 14, yatay: true, en: PanelEn - 12));
        Bolge("panel", Dil.C("Sağ panel"), Acik("sag-panel"), En - PanelEn - sagPay, PanelUst, PanelEn, PanelBoy, Dizi(Simgeler(PanelOgeleri(sag)), 14, yatay: true, en: PanelEn - 12));

        // Ortadaki noktalar uygulamaları anlatır.
        var yatay = A.DockKenar == DockKenar.Alt;
        var dock = Dizi([.. Simgeler(DockOgeleri(bas)), "\uECCC", "\uECCC", "\uECCC", .. Simgeler(DockOgeleri(son))], 12, yatay, yatay ? double.NaN : 24);
        if (yatay && kose.Any(Acik)) Bolge("dock", Dil.C("Sol alt köşe"), Acik("dock"), 32, Boy - 38, 88, 30, Dizi(Simgeler(DockOgeleri(kose)), 12, true, double.NaN));
        if (yatay) Bolge("dock", "Dock", Acik("dock"), En / 2 - 111, Boy - 38, 222, 30, dock);
        else Bolge("dock", "Dock", Acik("dock"), A.DockKenar == DockKenar.Sol ? 6 : En - 38, 32, 32, 196, dock);

        var hizli = Simgeler(Yerlesim.Hizli(A).Select(k => HizliBolumler.First(h => h.Kimlik == k)).Select(h => new Oge(h.Kimlik, h.Ad, h.Simge, !A.HizliGizli.Contains(h.Kimlik), _ => { })));
        Bolge("hizli", Dil.C("Hızlı ayarlar"), Acik("hizli-ayarlar"), En / 2 + 8, 116, 96, 78, Dizi(hizli, 5, yatay: true, en: 72));
        var baslat = Simgeler(Yerlesim.Baslat(A).Select(k => BaslatBolumleri.First(h => h.Kimlik == k)).Select(h => new Oge(h.Kimlik, h.Ad, h.Simge, !A.BaslatGizli.Contains(h.Kimlik), _ => { })));
        Bolge("baslat", Dil.C("Başlat menüsü"), Acik("baslat"), En / 2 - 104, 116, 96, 78, Dizi(baslat, 5, yatay: true, en: 72));

        (double X, double Y)[] koseler = [(4, 4), (En - 28, 4), (4, Boy - 28), (En - 28, Boy - 28)];
        string[] adlar = [Dil.C("Sol üst"), Dil.C("Sağ üst"), Dil.C("Sol alt"), Dil.C("Sağ alt")];
        for (var i = 0; i < 4; i++)
        {
            var dolu = A.Koseler.ElementAtOrDefault(i) is { Length: > 0 };
            Bolge("kose", Dil.B($"Köşe kısayolları: {adlar[i]}"), Acik("kose"), koseler[i].X, koseler[i].Y, 24, 24, SimgeYazisi(dolu ? "\uE73E" : "\uE710", 10));
        }

        void Bolge(string kimlik, string ad, bool acik, double x, double y, double en, double boy, FrameworkElement ic)
        {
            var d = new RadioButton { Template = BolgeBicimi, Content = ic, Width = en, Height = boy, Opacity = acik ? 1 : 0.4, IsChecked = _bolge == kimlik, ToolTip = ad, Cursor = Cursors.Hand, GroupName = "bolge" + _ekran.Children.Count, FocusVisualStyle = Kaynak<Style>("OdakCizgisi") };
            d.SetResourceReference(ForegroundProperty, "Metin");
            AutomationProperties.SetName(d, acik ? ad : Dil.B($"{ad}, kapalı"));
            d.Checked += (_, _) => { _bolge = kimlik; Dispatcher.InvokeAsync(Yaz); };
            Canvas.SetLeft(d, x);
            Canvas.SetTop(d, y);
            _ekran.Children.Add(d);
        }
    }

    private static WrapPanel Dizi(IEnumerable<string> simgeler, int enCok, bool yatay, double en = double.NaN)
    {
        var p = new WrapPanel { Orientation = yatay || !double.IsNaN(en) ? Orientation.Horizontal : Orientation.Vertical, Width = en, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var s in simgeler.Take(enCok))
        {
            var t = SimgeYazisi(s, 11);
            (t.Width, t.TextAlignment, t.Margin) = (15, TextAlignment.Center, new Thickness(1.5, 3, 1.5, 3));
            p.Children.Add(t);
        }
        return p;
    }
}
