using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using Tidebar.Core.YapayZeka;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.YapayZeka;

/// <summary>Gemini ile konuşma. Özetleme ve çevirme gibi düğmeler kutudaki metinle, kutu boşsa panodakiyle çalışır.</summary>
internal sealed class SohbetIcerigi : StackPanel
{
    private readonly Baglam _b;
    private readonly StackPanel _liste = new();
    private readonly ScrollViewer _kaydir;
    private readonly TextBox _kutu;
    private readonly WrapPanel _isler = new() { Margin = new Thickness(0, 2, 0, 0) };
    private bool _mesgul;

    public SohbetIcerigi(Baglam b)
    {
        _b = b;
        _kaydir = Kaydir(_liste);
        _kaydir.MaxHeight = 400;
        _kutu = Kutu(Dil.C("Gemini'ye yaz"));
        (_kutu.AcceptsReturn, _kutu.TextWrapping, _kutu.MaxHeight, _kutu.VerticalScrollBarVisibility) = (true, TextWrapping.Wrap, 130, ScrollBarVisibility.Auto);
        // Enter gönderir, Shift+Enter alt satıra geçer.
        _kutu.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
            e.Handled = true;
            var soru = _kutu.Text.Trim();
            if (soru.Length > 0) _ = Gonder(GeminiProtokolu.Sor, soru, SohbetMetni.Kur(_b.Konusma, soru));
        };
        foreach (var i in GeminiProtokolu.Isler.Skip(1)) _isler.Children.Add(Dugme(i.Ad, () => IsVer(i)));
        _isler.Children.Add(Dugme(Dil.C("Konuşmayı temizle"), () => { _b.Konusma.Clear(); Yaz(); }));
        Children.Add(_kaydir);
        Children.Add(Ipuclu(_kutu, Dil.C("Bir şey sor, Enter gönderir")));
        Children.Add(_isler);
        IsVisibleChanged += (_, _) => { if (IsVisible) { Yaz(); _kutu.Focus(); } };
    }

    private void Yaz()
    {
        _liste.Children.Clear();
        if (_b.Konusma.Count == 0)
            _liste.Children.Add(Uzun(Dil.C("Yalnızca yazdığın ve düğmeyle yolladığın metin Google'a gider. Ücretsiz katmanda Google onu ürünlerini geliştirmek için kullanabilir, kişisel bilgi yazma. Konuşma diske yazılmaz."), soluk: true));
        foreach (var (ben, metin) in _b.Konusma)
        {
            var k = new TextBox { Text = metin, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Kaynak<Brush>("Metin"), Boy = 13 };
            var b = Kart(k);
            (b.HorizontalAlignment, b.MaxWidth) = (ben ? HorizontalAlignment.Right : HorizontalAlignment.Left, 340);
            if (ben) b.SetResourceReference(Border.BackgroundProperty, "Ortu38");
            _liste.Children.Add(b);
        }
        if (_mesgul) _liste.Children.Add(Yazi(Dil.C("Yazıyor..."), 12, soluk: true));
        _isler.IsEnabled = !_mesgul;
        _kaydir.ScrollToEnd();
    }

    private void IsVer(GeminiIsi i)
    {
        var m = _kutu.Text.Trim();
        if (m.Length == 0 && _b.Bayrak("pano-ai") && Clipboard.ContainsText()) m = Clipboard.GetText().Trim();
        if (m.Length == 0) { _b.AdadaGoster(_b.Bayrak("pano-ai") ? Dil.C("Kutuda ve panoda metin yok") : Dil.C("Önce kutuya metin yaz")); return; }
        _ = Gonder(i, $"{i.Ad}: {(m.Length > 200 ? m[..200] + "..." : m)}", m);
    }

    private async Task Gonder(GeminiIsi i, string gosterilen, string istek)
    {
        if (_mesgul) return;
        _mesgul = true;
        _kutu.Clear();
        _b.Konusma.Add((true, gosterilen));
        Yaz();
        var (_, yanit) = await _b.Gemini.Calistir(i, istek, "sohbet");
        _mesgul = false;
        _b.Konusma.Add((false, yanit));
        Yaz();
    }
}
