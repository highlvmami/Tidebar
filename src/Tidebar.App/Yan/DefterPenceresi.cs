using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Tidebar.App.Gorsel;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Başlık, madde, iş ve kod biçimli notlar. Yazdıkça kaydedilir, bütün notlarda aranır.</summary>
internal sealed class DefterPenceresi : AracPenceresi
{
    private static readonly FontFamily KodYazisi = new("Cascadia Mono, Consolas");
    private readonly Ortam.Baglam _b;
    private readonly Depo<DefterVerisi> _depo;
    private readonly TextBox _ara = Kutu(Dil.C("Notlarda ara")), _metin = new();
    private readonly StackPanel _liste = new(), _okuma = new() { Margin = new Thickness(6, 2, 14, 20) };
    private readonly ScrollViewer _okumaKap;
    private readonly DispatcherTimer _gecikme = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private readonly Button _bicim;
    private DefterNotu? _secili;
    private bool _yukleniyor, _okunuyor, _yollaniyor;
    private string _yuklenen = "";

    public DefterPenceresi(Ortam.Baglam b) : base(Dil.C("Tidebar not defteri"), 960, 660)
    {
        (_b, _depo) = (b, b.Defter);
        b.VerilerYenilendi += DisaridanDegisti;
        Closed += (_, _) => b.VerilerYenilendi -= DisaridanDegisti;
        (_metin.Style, _metin.AcceptsReturn, _metin.AcceptsTab, _metin.TextWrapping, _metin.VerticalContentAlignment, _metin.VerticalScrollBarVisibility, _metin.Padding) =
            (Kaynak<Style>("Kutu"), true, true, TextWrapping.Wrap, VerticalAlignment.Top, ScrollBarVisibility.Auto, new Thickness(12, 10, 10, 10));
        _metin.Boy = 14;
        System.Windows.Automation.AutomationProperties.SetName(_metin, Dil.C("Not"));
        _okumaKap = Kaydir(_okuma);
        _gecikme.Tick += (_, _) => Kaydet();
        _metin.TextChanged += (_, _) => { if (_yukleniyor) return; _gecikme.Stop(); _gecikme.Start(); };
        _metin.PreviewKeyDown += MaddeSurdur;
        _ara.TextChanged += (_, _) => ListeYaz();
        _bicim = Dugme(Dil.C("Oku"), () => BicimDegistir(!_okunuyor));
        Closing += (_, _) => Kaydet();

        var yeni = Dugme(Dil.C("Yeni not"), Yeni);
        var ara = Ipuclu(_ara, Dil.C("Notlarda ara"));
        DockPanel.SetDock(yeni, Dock.Top);
        DockPanel.SetDock(ara, Dock.Top);
        ara.Margin = new Thickness(0, 6, 0, 4);
        var sol = new DockPanel { Width = 250, Margin = new Thickness(0, 0, 16, 0), Children = { yeni, ara, Kaydir(_liste) } };
        DockPanel.SetDock(sol, Dock.Left);

        var arac = Sarmal(_bicim,
            Dugme(Dil.C("Başlık"), () => SatirBasi("# ")), Dugme(Dil.C("Madde"), () => SatirBasi("- ")), Dugme(Dil.C("İş"), () => SatirBasi("- [ ] ")), Dugme(Dil.C("Kalın"), () => Sar("**")), Dugme(Dil.C("Kod"), KodYap),
            Dugme(Dil.C("Başa sabitle"), () => { if (_secili is { } n) { _depo.Degistir(_ => n.Sabit = !n.Sabit); ListeYaz(); } }), Dugme(Dil.C("Notion'a yolla"), () => _ = NotionaYolla()), Dugme(Dil.C("Sil"), Sil));
        arac.Margin = new Thickness(0, 0, 0, 8);
        DockPanel.SetDock(arac, Dock.Top);
        Content = new DockPanel { Margin = new Thickness(18, 14, 18, 18), Children = { sol, new DockPanel { Children = { arac, new Grid { Children = { _metin, _okumaKap } } } } } };
        _okumaKap.Visibility = Visibility.Collapsed;
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.N) { e.Handled = true; Yeni(); }
            else if (e.Key == Key.F) { e.Handled = true; _ara.Focus(); }
            else if (e.Key == Key.E) { e.Handled = true; BicimDegistir(!_okunuyor); }
            else if (e.Key == Key.B && !_okunuyor) { e.Handled = true; Sar("**"); }
        };
        Sec(NotBicimi.Ara(_depo.Veri.Notlar, "").FirstOrDefault());
        if (_secili is null) Yeni();
    }

    private void Yeni()
    {
        Kaydet();
        // Boş not varken yenisi eklenmez.
        var n = _depo.Veri.Notlar.Find(x => x.Metin.Trim().Length == 0);
        if (n is null) _depo.Veri.Notlar.Add(n = new DefterNotu { Degisti = DateTime.Now });
        _ara.Text = "";
        Sec(n);
        BicimDegistir(false);
        _metin.Focus();
    }

    private void Sec(DefterNotu? n)
    {
        Kaydet();
        _secili = n;
        _yukleniyor = true;
        _metin.Text = _yuklenen = n?.Metin ?? "";
        _yukleniyor = false;
        _metin.IsUndoEnabled = false;
        _metin.IsUndoEnabled = true;
        if (_okunuyor) OkumaYaz();
        ListeYaz();
    }

    private void Kaydet()
    {
        _gecikme.Stop();
        if (_secili is not { } n || n.Metin == _metin.Text) return;
        _yuklenen = _metin.Text;
        if (!_depo.Degistir(_ => (n.Metin, n.Degisti) = (_metin.Text, DateTime.Now))) MessageBox.Show(this, Dil.C("Not diske yazılamadı. Metni kopyalayıp başka yere kaydet."), "Tidebar");
        ListeYaz();
    }

    /// <summary>Eşitleme notları değiştirdi. Yazılmakta olan metin ezilmez; bu sırada gelen hâl kopya not olur.</summary>
    private void DisaridanDegisti()
    {
        if (_secili is { } n && _depo.Veri.Notlar.Contains(n))
        {
            if (_gecikme.IsEnabled && n.Metin != _yuklenen) _depo.Veri.Notlar.Add(new DefterNotu { Metin = Dil.B($"# Eşitleme kopyası {DateTime.Now:d MMMM HH:mm}") + "\n" + n.Metin, Degisti = DateTime.Now });
            else if (!_gecikme.IsEnabled && n.Metin != _metin.Text)
            {
                var yer = _metin.CaretIndex;
                _yukleniyor = true;
                _metin.Text = _yuklenen = n.Metin;
                _yukleniyor = false;
                _metin.CaretIndex = Math.Min(yer, _metin.Text.Length);
                if (_okunuyor) OkumaYaz();
            }
        }
        else if (_secili is not null)
        {
            // Not öteki bilgisayarda silindi ama burada yazılıyor: metin yeni not olarak kalır.
            if (_gecikme.IsEnabled) _depo.Veri.Notlar.Add(_secili);
            else { _secili = null; Sec(NotBicimi.Ara(_depo.Veri.Notlar, "").FirstOrDefault()); }
        }
        ListeYaz();
    }

    private async Task NotionaYolla()
    {
        Kaydet();
        if (_yollaniyor || _secili is not { } n || n.Metin.Trim().Length == 0) return;
        if (!NotionHizmeti.Hazir(_b)) { Goster(() => new NotionPenceresi(_b)); return; }
        var soru = n.Notion is { } z ? Dil.B($"\"{n.Baslik}\" notu {z:d MMMM HH:mm} tarihinde yollanmıştı. Notion'da ikinci bir sayfa açılsın mı?") : Dil.B($"\"{n.Baslik}\" notu Notion'da yeni sayfa olarak açılsın mı?");
        if (MessageBox.Show(this, soru, "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _yollaniyor = true;
        try
        {
            var (tamam, sonuc) = await NotionHizmeti.Yolla(_b.Ayarlar.Simdiki.NotionSayfasi, n.Metin, n.Baslik);
            if (!tamam) { MessageBox.Show(this, sonuc, "Tidebar"); return; }
            _depo.Degistir(_ => n.Notion = DateTime.Now);
            _b.AdadaGoster(new Ada.AdaIletisi(Dil.C("Not Notion'a eklendi"), "\uE73E", Eylem: sonuc.Length > 0 ? () => NotionPenceresi.Ac(sonuc) : null, Basarili: true));
        }
        finally { _yollaniyor = false; }
    }

    private void ListeYaz()
    {
        _liste.Children.Clear();
        foreach (var n in NotBicimi.Ara(_depo.Veri.Notlar, _ara.Text))
        {
            var d = (Button)new Button { Style = Kaynak<Style>("SatirDugmesi"), Content = Dikey(Yazi((n.Sabit ? "★ " : "") + n.Baslik, 13.5, kalin: n == _secili), Yazi(n.Degisti.ToString("d MMM HH:mm"), 11.5, soluk: true)) };
            if (n == _secili) d.Background = Palet.OrtuFircasi(30);
            System.Windows.Automation.AutomationProperties.SetName(d, n.Baslik);
            d.Click += (_, _) => Sec(n);
            _liste.Children.Add(d);
        }
        if (_liste.Children.Count == 0) _liste.Children.Add(Arayuz.Uzun(_ara.Text.Length > 0 ? Dil.C("Bu sözcükleri içeren not yok.") : Dil.C("Henüz not yok."), soluk: true));
    }

    private void Sil()
    {
        if (_secili is not { } n) return;
        if (n.Metin.Trim().Length > 0)
        {
            if (MessageBox.Show(this, Dil.B($"\"{n.Baslik}\" silinsin mi? Metni panoya kopyalanır."), "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Sekmeler.Pano.Yaz(_metin.Text);
        }
        _gecikme.Stop();
        _secili = null;
        _depo.Degistir(v => v.Notlar.Remove(n));
        Sec(NotBicimi.Ara(_depo.Veri.Notlar, "").FirstOrDefault());
        if (_secili is null) Yeni();
    }

    private void BicimDegistir(bool oku)
    {
        _okunuyor = oku;
        _bicim.Content = oku ? Dil.C("Düzenle") : Dil.C("Oku");
        (_metin.Visibility, _okumaKap.Visibility) = oku ? (Visibility.Collapsed, Visibility.Visible) : (Visibility.Visible, Visibility.Collapsed);
        if (oku) { Kaydet(); OkumaYaz(); } else _metin.Focus();
    }

    private void OkumaYaz()
    {
        _okuma.Children.Clear();
        foreach (var b in NotBicimi.Coz(_metin.Text)) _okuma.Children.Add(Blok(b));
        if (_okuma.Children.Count == 0) _okuma.Children.Add(Arayuz.Uzun(Dil.C("Bu not boş. Düzenle düğmesine basıp yazmaya başla."), soluk: true));
    }

    private FrameworkElement Blok(NotBlogu b)
    {
        if (b.Tur == BlokTuru.Kod)
        {
            var kod = new TextBox { Text = b.Metin, IsReadOnly = true, FontFamily = KodYazisi, Boy = 12.5, Background = Brushes.Transparent, BorderThickness = default, Foreground = Kaynak<Brush>("Metin"), TextWrapping = TextWrapping.Wrap };
            var kopyala = Simge("\uE8C8", Dil.C("Kodu kopyala"), () => Sekmeler.Pano.Yaz(b.Metin), 28);
            (kopyala.HorizontalAlignment, kopyala.VerticalAlignment) = (HorizontalAlignment.Right, VerticalAlignment.Top);
            return new Border { Kose = 10, Background = Palet.OrtuFircasi(22), Padding = new Thickness(12, 8, 8, 8), Margin = new Thickness(0, 4, 0, 10), Child = new Grid { Children = { kod, kopyala } } };
        }
        var y = new TextBlock { TextWrapping = TextWrapping.Wrap, Boy = b.Tur switch { BlokTuru.Baslik => 22, BlokTuru.AltBaslik => 17, _ => 14 }, Margin = new Thickness(0, 0, 0, 6) };
        if (b.Tur is BlokTuru.Baslik or BlokTuru.AltBaslik) (y.FontWeight, y.Margin) = (FontWeights.SemiBold, new Thickness(0, 10, 0, 6));
        foreach (var (tur, metin) in NotBicimi.Parcala(b.Metin))
        {
            var r = new Run(metin);
            if (tur == ParcaTuru.Kalin) r.FontWeight = FontWeights.Bold;
            else if (tur == ParcaTuru.Egik) r.FontStyle = FontStyles.Italic;
            else if (tur == ParcaTuru.Kod) (r.FontFamily, r.Background) = (KodYazisi, Palet.OrtuFircasi(30));
            y.Inlines.Add(r);
        }
        switch (b.Tur)
        {
            case BlokTuru.Madde:
                var nokta = Yazi("•", 14);
                nokta.Margin = new Thickness(6, 0, 10, 0);
                DockPanel.SetDock(nokta, Dock.Left);
                return new DockPanel { Children = { nokta, y } };
            case BlokTuru.Is or BlokTuru.BitenIs:
                if (b.Tur == BlokTuru.BitenIs) (y.TextDecorations, y.Opacity) = (TextDecorations.Strikethrough, 0.7);
                y.Margin = default;
                var k = new CheckBox { IsChecked = b.Tur == BlokTuru.BitenIs, Content = y, Foreground = Kaynak<Brush>("Metin"), Margin = new Thickness(2, 0, 0, 7), VerticalContentAlignment = VerticalAlignment.Center };
                k.Click += (_, _) => { _metin.Text = NotBicimi.IsCevir(_metin.Text, b.Satir); Kaydet(); OkumaYaz(); };
                return k;
            case BlokTuru.Alinti:
                y.Margin = default;
                var a = new Border { BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(12, 2, 0, 2), Margin = new Thickness(2, 0, 0, 8), Child = y };
                a.SetResourceReference(Border.BorderBrushProperty, "Vurgu");
                return a;
            default: return y;
        }
    }

    private void SatirBasi(string ek)
    {
        if (_okunuyor) BicimDegistir(false);
        var i = _metin.GetLineIndexFromCharacterIndex(_metin.CaretIndex);
        var bas = _metin.GetCharacterIndexFromLineIndex(Math.Max(0, i));
        // Sarılmış uzun satırda görünen satır başı değil, gerçek satır başı.
        bas = bas == 0 ? 0 : _metin.Text.LastIndexOf('\n', Math.Max(0, Math.Min(_metin.CaretIndex, _metin.Text.Length) - 1)) + 1;
        _metin.Select(bas, 0);
        _metin.SelectedText = ek;
        _metin.CaretIndex = bas + ek.Length;
        _metin.Focus();
    }

    private void Sar(string im)
    {
        if (_okunuyor) BicimDegistir(false);
        var (bas, metin) = (_metin.SelectionStart, _metin.SelectedText);
        _metin.SelectedText = im + metin + im;
        _metin.Select(bas + im.Length, metin.Length);
        _metin.Focus();
    }

    private void KodYap() { if (_metin.SelectedText.Contains('\n')) Sar("\n```\n"); else Sar("`"); }

    /// <summary>Maddede Enter yeni madde açar, boş maddede Enter listeyi bitirir.</summary>
    private void MaddeSurdur(object s, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || _metin.SelectionLength > 0) return;
        var (m, i) = (_metin.Text, _metin.CaretIndex);
        var bas = i == 0 ? 0 : m.LastIndexOf('\n', i - 1) + 1;
        var satir = m[bas..i];
        var ek = satir.StartsWith("- [", StringComparison.Ordinal) && satir.Length >= 6 ? "- [ ] " : satir.StartsWith("- ", StringComparison.Ordinal) ? "- " : null;
        if (ek is null) return;
        e.Handled = true;
        if (satir.Trim().Length <= ek.Trim().Length) { _metin.Select(bas, i - bas); _metin.SelectedText = ""; return; }
        _metin.SelectedText = "\n" + ek;
        _metin.CaretIndex = i + 1 + ek.Length;
    }
}
