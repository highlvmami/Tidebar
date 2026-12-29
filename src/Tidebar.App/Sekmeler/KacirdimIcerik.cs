using System.Windows;
using System.Windows.Controls;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Sekmeler;

/// <summary>Adadan geçen son iletiler. Sen yokken gelenler üstte durur. Liste yalnızca bellektedir.</summary>
internal sealed class KacirdimIcerik : DockPanel
{
    private readonly Baglam _b;
    private readonly StackPanel _liste = new();

    public KacirdimIcerik(Baglam b)
    {
        _b = b;
        Margin = new Thickness(18, 10, 12, 2);
        Children.Add(Kaydir(_liste));
        _liste.SizeChanged += (_, e) => BoyDegisti?.Invoke(e.NewSize.Height);
        IsVisibleChanged += (_, _) =>
        {
            b.IletilerDegisti -= Yaz;
            if (IsVisible) { b.IletilerDegisti += Yaz; Yaz(); }
            // Görülen iletiler bir sonraki açılışta eskilerin arasına geçer.
            else b.IletileriGordu();
        };
    }

    /// <summary>Listenin kaydırmasız boyu.</summary>
    public event Action<double>? BoyDegisti;

    private void Yaz()
    {
        _liste.Children.Clear();
        var yeni = _b.Iletiler.Where(i => i.Kacti).Reverse().ToList();
        var eski = _b.Iletiler.Where(i => !i.Kacti).Reverse().ToList();
        if (yeni.Count + eski.Count == 0) { _liste.Children.Add(new Bos("\uE81C", Dil.C("Kaçırdığın bir şey yok")) { Sikisik = true }); return; }
        if (yeni.Count > 0) _liste.Children.Add(Baslik(Dil.C("Sen yokken")));
        foreach (var i in yeni) Ekle(i);
        if (eski.Count > 0) _liste.Children.Add(Baslik(Dil.C("Daha önce")));
        foreach (var i in eski) Ekle(i);
        _liste.Children.Add(Dugme(Dil.C("Listeyi temizle"), _b.IletileriTemizle));

        void Ekle(GecenIleti i)
        {
            var s = new TextBlock { Text = i.Ileti.Simge ?? "\uE7E7", Style = Kaynak<Style>("Simge"), FontSize = 15, Margin = new Thickness(0, 0, 10, 0) };
            s.SetResourceReference(TextBlock.ForegroundProperty, i.Ileti.Basarili == false ? "Uyari" : "Vurgu");
            var saat = Yazi(i.An.ToString("HH:mm"), 12, soluk: true);
            var satir = new DockPanel { Margin = new Thickness(6, 4, 6, 4), Children = { s, saat, Uzun(i.Ileti.Metin, 13) } };
            SetDock(saat, Dock.Right);
            saat.Margin = new Thickness(10, 0, 0, 0);
            if (i.Ileti.Eylem is { } yap)
            {
                satir.Background = System.Windows.Media.Brushes.Transparent;
                satir.Cursor = System.Windows.Input.Cursors.Hand;
                satir.MouseLeftButtonUp += (_, _) => yap();
            }
            _liste.Children.Add(satir);
        }
    }
}
