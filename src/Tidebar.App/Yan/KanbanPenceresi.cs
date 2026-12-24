using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Üç sütunlu iş tahtası. Kartlar sürüklenir veya sağ tık menüsünden taşınır.</summary>
internal sealed class KanbanPenceresi : AracPenceresi
{
    private const string Suruklenen = "tidebar-kanban";
    private readonly Baglam _b;
    private readonly Grid _alan = new() { Margin = new Thickness(18, 14, 18, 18) };
    private Point? _basilan;

    public KanbanPenceresi(Baglam b) : base(Dil.C("Tidebar kanban"), 920, 620)
    {
        _b = b;
        for (var i = 0; i < 3; i++) _alan.ColumnDefinitions.Add(new ColumnDefinition());
        var github = Dugme(Dil.C("GitHub ile eşle"), () => Goster(() => new GithubTahtaPenceresi(b)));
        (github.HorizontalAlignment, github.Margin) = (HorizontalAlignment.Right, new Thickness(0, 10, 18, 0));
        DockPanel.SetDock(github, Dock.Top);
        Content = new DockPanel { Children = { github, _alan } };
        Yaz();
        // Yazılan kart veya kutu yarıda kesilmesin.
        void Yenile() { if (Keyboard.FocusedElement is not TextBox { Text.Length: > 0 } t || !IsAncestorOf(t)) Yaz(); }
        b.VerilerYenilendi += Yenile;
        Closed += (_, _) => b.VerilerYenilendi -= Yenile;
    }

    private List<KanbanKarti> Kartlar => _b.Yan.Veri.Kanban;
    private void Degistir(Action<List<KanbanKarti>> i) { _b.Yan.Degistir(v => i(v.Kanban)); Yaz(); }

    private void Yaz(int odak = -1)
    {
        _alan.Children.Clear();
        for (var s = 0; s < 3; s++)
        {
            var sutun = s;
            var kartlar = Kartlar.Where(k => k.Sutun == sutun).ToList();
            var liste = new StackPanel();
            foreach (var k in kartlar) liste.Children.Add(KartYap(k));
            if (kartlar.Count == 0) liste.Children.Add(Uzun(sutun switch { 0 => Dil.C("Yapacağın ilk işi aşağıya yaz."), 1 => Dil.C("Başladığın kartı buraya sürükle."), _ => Dil.C("Biten kartlar burada birikir.") }, soluk: true));
            var baslik = new DockPanel { Margin = new Thickness(4, 0, 0, 10) };
            var sayi = Yazi(kartlar.Count.ToString(), 12, soluk: true);
            DockPanel.SetDock(sayi, Dock.Right);
            baslik.Children.Add(sayi);
            if (sutun == 2 && kartlar.Count > 0)
            {
                var temizle = Simge("\uE74D", Dil.C("Biten kartları sil"), () =>
                {
                    if (MessageBox.Show(this, Dil.B($"{kartlar.Count} biten kart silinsin mi? Metinleri panoya kopyalanır."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    Sekmeler.Pano.Yaz(string.Join('\n', kartlar.Select(k => k.Metin)));
                    Degistir(l => l.RemoveAll(k => k.Sutun == 2));
                }, 26);
                DockPanel.SetDock(temizle, Dock.Right);
                baslik.Children.Add(temizle);
            }
            baslik.Children.Add(Yazi(Kanban.Sutunlar[sutun], 15, kalin: true));
            var kutu = Kutu(Dil.C("Kart ekle"), t => { if (t.Text.Trim().Length == 0) return; _b.Yan.Degistir(v => Kanban.Ekle(v.Kanban, t.Text, sutun)); Yaz(sutun); });
            var alt = Ipuclu(kutu, Dil.C("Kart ekle, Enter"));
            alt.Margin = new Thickness(0, 8, 0, 0);
            if (odak == sutun) kutu.Loaded += (_, _) => kutu.Focus();
            DockPanel.SetDock(baslik, Dock.Top);
            DockPanel.SetDock(alt, Dock.Bottom);
            var kap = new Border { Kose = 16, Padding = new Thickness(12), Margin = new Thickness(sutun == 0 ? 0 : 6, 0, sutun == 2 ? 0 : 6, 0), Background = Palet.OrtuFircasi(16), AllowDrop = true, Child = new DockPanel { Children = { baslik, alt, Kaydir(liste) } } };
            kap.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(Suruklenen) ? DragDropEffects.Move : Tasima.Metin(e.Data) ? Tasima.Etki(e) : DragDropEffects.None; kap.Background = Palet.OrtuFircasi(34); e.Handled = true; };
            kap.DragLeave += (_, _) => kap.Background = Palet.OrtuFircasi(16);
            kap.Drop += (_, e) => Birak(e, sutun, null);
            Grid.SetColumn(kap, sutun);
            _alan.Children.Add(kap);
        }
    }

    private void Birak(DragEventArgs e, int sutun, Guid? onune)
    {
        e.Handled = true;
        if (!e.Data.GetDataPresent(Suruklenen))
        {
            e.Effects = Tasima.Metin(e.Data) && Tasima.Al(e.Data) is { } m && Kartlar.Count < Kanban.EnFazla ? Tasima.Etki(e) : DragDropEffects.None;
            if (e.Effects != DragDropEffects.None) Degistir(l => { if (Kanban.Ekle(l, Tasima.Al(e.Data)!, sutun) is { } y && onune is { } o) Kanban.Tasi(l, y.Kimlik, sutun, o); });
            return;
        }
        // Tahtanın içinde yer değiştirdi; kaynak kartı silmesin.
        e.Effects = DragDropEffects.None;
        if (e.Data.GetData(Suruklenen) is string s && Guid.TryParse(s, out var k)) Dispatcher.InvokeAsync(() => Degistir(l => Kanban.Tasi(l, k, sutun, onune)));
    }

    private Border KartYap(KanbanKarti k)
    {
        var y = Arayuz.Uzun(k.Metin, 13);
        y.Margin = default;
        if (k.Sutun == 2) (y.TextDecorations, y.Opacity) = (TextDecorations.Strikethrough, 0.7);
        var serit = new Border { Width = 4, Kose = 2, Margin = new Thickness(0, 1, 10, 1), Background = new SolidColorBrush(YapiskanPencere.Renkler[k.Renk % YapiskanPencere.Renkler.Length]) };
        DockPanel.SetDock(serit, Dock.Left);
        var kart = Kart(new DockPanel { Children = { serit, y } });
        (kart.Cursor, kart.AllowDrop, kart.Focusable) = (Cursors.Hand, true, true);
        System.Windows.Automation.AutomationProperties.SetName(kart, k.Metin);
        kart.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { e.Handled = true; Duzenle(kart, k); return; }
            _basilan = e.GetPosition(this);
        };
        kart.MouseMove += (_, e) =>
        {
            if (_basilan is not { } b || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - b).Length < 6) return;
            _basilan = null;
            kart.Opacity = 0.4;
            var paket = Tasima.Paket(k.Metin);
            paket.SetData(Suruklenen, k.Kimlik.ToString());
            Tasima.Basla(kart, paket, () => Degistir(l => l.Remove(k)));
            kart.Opacity = 1;
        };
        kart.DragOver += (_, e) => { if (!Tasima.Metin(e.Data)) return; kart.BorderThickness = new Thickness(0, 2, 0, 0); kart.SetResourceReference(Border.BorderBrushProperty, "Vurgu"); };
        kart.DragLeave += (_, _) => kart.BorderThickness = default;
        kart.Drop += (_, e) => Birak(e, k.Sutun, k.Kimlik);
        var m = new ContextMenu();
        DockEkleri.Ekle(m, Dil.C("Düzenle"), () => Duzenle(kart, k));
        for (var s = 0; s < 3; s++) if (s != k.Sutun) { var h = s; DockEkleri.Ekle(m, Dil.B($"Taşı: {Kanban.Sutunlar[h]}"), () => Degistir(l => Kanban.Tasi(l, k.Kimlik, h, null))); }
        DockEkleri.Ekle(m, Dil.C("Rengini değiştir"), () => Degistir(_ => k.Renk = (k.Renk + 1) % YapiskanPencere.Renkler.Length));
        DockEkleri.Ekle(m, Dil.C("Sil, metnini kopyala"), () => { Sekmeler.Pano.Yaz(k.Metin); Degistir(l => l.Remove(k)); });
        kart.ContextMenu = m;
        // Klavyeyle: Enter düzenler, sol ve sağ ok sütun değiştirir.
        kart.KeyDown += (_, e) =>
        {
            if (e.OriginalSource != kart) return;
            var h = e.Key switch { Key.Left => k.Sutun - 1, Key.Right => k.Sutun + 1, _ => -1 };
            if (e.Key == Key.Enter) { e.Handled = true; Duzenle(kart, k); }
            else if (h is >= 0 and <= 2) { e.Handled = true; Degistir(l => Kanban.Tasi(l, k.Kimlik, h, null)); }
        };
        return kart;
    }

    private void Duzenle(Border kart, KanbanKarti k)
    {
        var bitti = false;
        var t = Kutu(Dil.C("Kartın metni"), cokSatir: true);
        t.Text = k.Metin;
        void Bitir(bool kaydet)
        {
            if (bitti) return;
            bitti = true;
            Dispatcher.InvokeAsync(() => Degistir(_ => { if (kaydet && t.Text.Trim() is { Length: > 0 } m) k.Metin = m; }));
        }
        t.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; Bitir(false); }
            else if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift) { e.Handled = true; Bitir(true); }
        };
        t.LostKeyboardFocus += (_, _) => Bitir(true);
        t.Loaded += (_, _) => { t.Focus(); t.CaretIndex = t.Text.Length; };
        kart.Child = t;
    }
}
