using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Tidebar.App.DockAlani;
using Tidebar.App.Gorsel;
using Tidebar.App.Ortam;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Haftalık takvim: dersler, sınavlar, bağlanan takvim ve görevlere ayrılan saatler. Soldaki görev saatin üstüne sürüklenir.</summary>
internal sealed class AjandaPenceresi : AracPenceresi
{
    private const string PlanBicimi = "tidebar-plan";
    private const double SaatBoyu = 46, SaatEni = 46;
    private readonly Baglam _b;
    private readonly TextBlock _ay = Yazi("", 17, kalin: true);
    private readonly StackPanel _gorevler = new();
    private readonly Grid _basliklar = new(), _hafta = new() { Height = SaatBoyu * 24 };
    private readonly ScrollViewer _kaydir;
    private readonly TextBlock _durum = Uzun("", 12, soluk: true);
    private DateOnly _pazartesi;

    public AjandaPenceresi(Baglam b) : base(Dil.C("Tidebar takvimi"), 1080, 740)
    {
        _b = b;
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var sag = Yatay(Dugme(Dil.C("Bugün"), () => Git(DateOnly.FromDateTime(DateTime.Now))), Simge("\uE76B", Dil.C("Önceki hafta"), () => Git(_pazartesi.AddDays(-7))), Simge("\uE76C", Dil.C("Sonraki hafta"), () => Git(_pazartesi.AddDays(7))));
        DockPanel.SetDock(sag, Dock.Right);
        ust.Children.Add(sag);
        ust.Children.Add(_ay);
        DockPanel.SetDock(ust, Dock.Top);

        var ekle = Kutu(Dil.C("Yeni görev"), k => { if (b.Notlar.IsEkle(k.Text)) k.Clear(); });
        var baglan = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        baglan.Children.Add(_durum);
        baglan.Children.Add(Dugme(Dil.C("Takvim bağla"), Bagla));
        DockPanel.SetDock(baglan, Dock.Bottom);
        var ipucu = Uzun(Dil.C("Görevi tutup sağdaki bir saate bırak."), 12, soluk: true);
        DockPanel.SetDock(ipucu, Dock.Top);
        var ekleAlani = Ipuclu(ekle, Dil.C("Yeni görev, Enter"));
        DockPanel.SetDock(ekleAlani, Dock.Top);
        var sol = new Border { Kose = 16, Width = 230, Padding = new Thickness(12), Margin = new Thickness(0, 0, 14, 0), Background = Palet.OrtuFircasi(16), Child = new DockPanel { Children = { baglan, ipucu, ekleAlani, Kaydir(_gorevler) } } };
        DockPanel.SetDock(sol, Dock.Left);

        _kaydir = Kaydir(_hafta);
        _kaydir.PanningMode = PanningMode.VerticalOnly;
        foreach (var g in (Grid[])[_basliklar, _hafta])
        {
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SaatEni) });
            for (var i = 0; i < 7; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
        }
        _basliklar.Margin = new Thickness(0, 0, SystemParameters.VerticalScrollBarWidth, 6);
        DockPanel.SetDock(_basliklar, Dock.Top);
        Content = new DockPanel { Margin = new Thickness(20, 16, 20, 18), Children = { ust, sol, new DockPanel { Children = { _basliklar, _kaydir } } } };
        Loaded += (_, _) => _kaydir.ScrollToVerticalOffset(SaatBoyu * Math.Clamp(DateTime.Now.Hour - 2, 0, 14));

        b.Notlar.Degisti += Yaz;
        b.Yan.Degisti += Yaz;
        if (b.Takvim is { } t) t.Degisti += Yaz;
        Palet.Tek.Degisti += Yaz;
        Closed += (_, _) =>
        {
            b.Notlar.Degisti -= Yaz;
            b.Yan.Degisti -= Yaz;
            if (b.Takvim is { } x) x.Degisti -= Yaz;
            Palet.Tek.Degisti -= Yaz;
        };
        Git(DateOnly.FromDateTime(DateTime.Now));
    }

    private void Git(DateOnly g)
    {
        _pazartesi = g.AddDays(-(((int)g.DayOfWeek + 6) % 7));
        Yaz();
    }

    internal static List<TakvimOlayi> Olaylar(Baglam b, DateOnly bas, DateOnly bit) => Ajanda.Olaylar(bas, bit, b.Yan.Veri.Dersler, b.Notlar.Gunler, b.Yan.Veri.Planlar, b.Takvim?.Olaylar ?? []);

    internal static bool Ayir(Baglam b, string ad, DateTime bas)
    {
        if (b.Yan.Veri.Planlar.Count >= Ajanda.EnFazlaPlan) return false;
        ad = ad.ReplaceLineEndings(" ").Trim();
        return b.Yan.Degistir(v => v.Planlar.Add(new PlanBlogu { Ad = ad.Length > Notlar.EnUzunIs ? ad[..Notlar.EnUzunIs] : ad, Bas = bas }));
    }

    /// <summary>Verilen günün ilk boş saatine yazar. Gün doluysa false.</summary>
    internal static bool BosaKoy(Baglam b, string ad, DateOnly gun)
    {
        if (Ajanda.BosSaat(gun, Olaylar(b, gun, gun.AddDays(1)), 60, DateTime.Now) is not { } s || !Ayir(b, ad, s)) { b.AdadaGoster(Dil.C("O gün boş saat kalmamış")); return false; }
        b.AdadaGoster(new Ada.AdaIletisi(Dil.B($"{s.ToString("d MMMM HH:mm", Dil.Kultur)} için ayrıldı"), "\uE787"));
        return true;
    }

    private void Yaz()
    {
        var son = _pazartesi.AddDays(6);
        _ay.Text = _pazartesi.Month == son.Month ? $"{_pazartesi.Day} - {son.ToString("d MMMM yyyy", Dil.Kultur)}" : $"{_pazartesi.ToString("d MMMM", Dil.Kultur)} - {son.ToString("d MMMM yyyy", Dil.Kultur)}";
        _gorevler.Children.Clear();
        var isler = _b.Notlar.Isler.Where(i => !i.Bitti).ToList();
        foreach (var i in isler) _gorevler.Children.Add(Gorev(i));
        if (isler.Count == 0) _gorevler.Children.Add(Uzun(Dil.C("Bekleyen görev yok."), soluk: true));
        _durum.Text = _b.Takvim switch
        {
            null => Dil.C("Takvim modülü kapalı."),
            { Bagli: false } => Dil.C("Google Takvim'indeki etkinlikler de burada görünebilir."),
            { Hata: { } h } => h,
            { SonAlma: { } a } => Dil.B($"Takvimin bağlı, {a:HH:mm} saatinde yenilendi."),
            _ => Dil.C("Takvim yükleniyor..."),
        };

        var olaylar = Olaylar(_b, _pazartesi, _pazartesi.AddDays(7));
        var bugun = DateOnly.FromDateTime(DateTime.Now);
        _basliklar.Children.Clear();
        _hafta.Children.Clear();
        for (var s = 1; s < 24; s++)
        {
            var y = Yazi($"{s:00}:00", 11, soluk: true);
            (y.VerticalAlignment, y.Margin) = (VerticalAlignment.Top, new Thickness(0, s * SaatBoyu - 8, 0, 0));
            _hafta.Children.Add(y);
            var c = new Border { Height = 1, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, s * SaatBoyu, 0, 0), Background = Palet.OrtuFircasi(18), IsHitTestVisible = false };
            Grid.SetColumn(c, 1);
            Grid.SetColumnSpan(c, 7);
            _hafta.Children.Add(c);
        }
        for (var i = 0; i < 7; i++)
        {
            var gun = _pazartesi.AddDays(i);
            var (bas, bit) = (gun.ToDateTime(default), gun.AddDays(1).ToDateTime(default));
            var ad = Yazi(gun.ToString("ddd d", Dil.Kultur), 13, kalin: gun == bugun, soluk: gun != bugun);
            ad.HorizontalAlignment = HorizontalAlignment.Center;
            if (gun == bugun) ad.SetResourceReference(TextBlock.ForegroundProperty, "Vurgu");
            var bas2 = Dikey(ad);
            foreach (var o in olaylar.Where(o => o.TumGun && o.Bas < bit && o.Bit > bas).Take(3))
            {
                var y = Yazi(o.Ad, 11);
                var k = new Border { Child = y, Kose = 5, Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(2, 3, 2, 0), ToolTip = o.Ad };
                Boya(k, o.Tur);
                bas2.Children.Add(k);
            }
            Grid.SetColumn(bas2, i + 1);
            _basliklar.Children.Add(bas2);
            Gun(i, gun, olaylar.Where(o => !o.TumGun && o.Bas < bit && o.Bit > bas));
        }
    }

    private void Gun(int sutun, DateOnly gun, IEnumerable<TakvimOlayi> olaylar)
    {
        var (bas, bit) = (gun.ToDateTime(default), gun.AddDays(1).ToDateTime(default));
        var alan = new Grid { Background = Palet.OrtuFircasi((byte)(gun == DateOnly.FromDateTime(DateTime.Now) ? 14 : 5)), Margin = new Thickness(2, 0, 2, 0), AllowDrop = true, ClipToBounds = true };
        AutomationProperties.SetName(alan, gun.ToString("d MMMM dddd", Dil.Kultur));
        foreach (var (o, s, n) in Ajanda.Yerlestir(olaylar))
        {
            var (x, y) = (o.Bas < bas ? bas : o.Bas, o.Bit > bit ? bit : o.Bit);
            var kutu = Olay(o, Math.Max(20, (y - x).TotalHours * SaatBoyu - 2));
            kutu.Margin = new Thickness(1, (x - bas).TotalHours * SaatBoyu, 1, 0);
            var satir = new Grid();
            for (var i = 0; i < n; i++) satir.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(kutu, s);
            satir.Children.Add(kutu);
            alan.Children.Add(satir);
        }
        if (gun == DateOnly.FromDateTime(DateTime.Now))
        {
            var c = new Border { Height = 2, Kose = 1, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, DateTime.Now.TimeOfDay.TotalHours * SaatBoyu, 0, 0), IsHitTestVisible = false };
            c.SetResourceReference(Border.BackgroundProperty, "Uyari");
            alan.Children.Add(c);
        }
        var hayalet = new Border { Kose = 8, Height = SaatBoyu - 2, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed, IsHitTestVisible = false, Opacity = 0.55, Padding = new Thickness(8, 4, 6, 4) };
        hayalet.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        var yazi = Yazi("", 12, kalin: true);
        yazi.SetResourceReference(TextBlock.ForegroundProperty, "Zemin");
        yazi.VerticalAlignment = VerticalAlignment.Top;
        hayalet.Child = yazi;
        alan.Children.Add(hayalet);
        DateTime Saat(DragEventArgs e) => Ajanda.Yuvarla(bas.AddHours(Math.Clamp((e.GetPosition(alan).Y - 6) / SaatBoyu, 0, 23.75)));
        void Bak(DragEventArgs e)
        {
            e.Handled = true;
            var plan = e.Data.GetDataPresent(PlanBicimi);
            e.Effects = plan ? DragDropEffects.Move : Tasima.Metin(e.Data) ? DragDropEffects.Copy & e.AllowedEffects : DragDropEffects.None;
            if (e.Effects == DragDropEffects.None) return;
            var s = Saat(e);
            (yazi.Text, hayalet.Visibility, hayalet.Margin) = ($"{s:HH:mm}", Visibility.Visible, new Thickness(1, s.TimeOfDay.TotalHours * SaatBoyu, 1, 0));
            // Kenara yaklaşınca takvim kayar.
            var p = e.GetPosition(_kaydir).Y;
            if (p < 28) _kaydir.ScrollToVerticalOffset(_kaydir.VerticalOffset - 9);
            else if (p > _kaydir.ActualHeight - 28) _kaydir.ScrollToVerticalOffset(_kaydir.VerticalOffset + 9);
        }
        alan.DragOver += (_, e) => Bak(e);
        alan.DragLeave += (_, _) => hayalet.Visibility = Visibility.Collapsed;
        alan.Drop += (_, e) =>
        {
            Bak(e);
            hayalet.Visibility = Visibility.Collapsed;
            var s = Saat(e);
            if (e.Data.GetData(PlanBicimi) is string k && Guid.TryParse(k, out var g)) Dispatcher.InvokeAsync(() => _b.Yan.Degistir(v => { if (v.Planlar.Find(p => p.Kimlik == g) is { } p) p.Bas = s; }));
            else if (Tasima.Al(e.Data) is { } m) Dispatcher.InvokeAsync(() => Ayir(_b, m, s));
        };
        Grid.SetColumn(alan, sutun + 1);
        _hafta.Children.Add(alan);
    }

    private static void Boya(Border k, OlayTuru tur)
    {
        var v = Palet.Tek.Vurgu;
        if (tur == OlayTuru.Plan) { k.SetResourceReference(Border.BackgroundProperty, "Vurgu"); TextElementRengi(k, "Zemin"); return; }
        k.Background = tur switch
        {
            OlayTuru.Ders => new SolidColorBrush(Color.FromArgb(70, v.R, v.G, v.B)),
            OlayTuru.Gun => new SolidColorBrush(Color.FromArgb(70, Palet.Tek.Uyari.R, Palet.Tek.Uyari.G, Palet.Tek.Uyari.B)),
            _ => Palet.OrtuFircasi(48),
        };
    }

    private static void TextElementRengi(Border k, string renk) => k.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, renk);

    private Border Olay(TakvimOlayi o, double boy)
    {
        var ad = Uzun(o.Ad, 12);
        (ad.Margin, ad.FontWeight, ad.TextTrimming) = (default, FontWeights.SemiBold, TextTrimming.CharacterEllipsis);
        var ic = new StackPanel { Children = { ad } };
        if (boy > 38) ic.Children.Add(Yazi($"{o.Bas:HH:mm} - {o.Bit:HH:mm}{(o.Yer.Length > 0 ? ", " + o.Yer : "")}", 11));
        var k = new Border { Child = ic, Kose = 8, Height = boy, VerticalAlignment = VerticalAlignment.Top, Padding = new Thickness(8, 3, 6, 3), ClipToBounds = true, ToolTip = $"{o.Ad}\n{o.Bas:HH:mm} - {o.Bit:HH:mm}{(o.Yer.Length > 0 ? "\n" + o.Yer : "")}" };
        AutomationProperties.SetName(k, $"{o.Ad}, {o.Bas:HH:mm}");
        Boya(k, o.Tur);
        if (o.Plan is not { } g) return k;
        (k.Cursor, k.Focusable) = (Cursors.Hand, true);
        void Degistir(Action<PlanBlogu> i) => _b.Yan.Degistir(v => { if (v.Planlar.Find(p => p.Kimlik == g) is { } p) i(p); });
        Point? basilan = null;
        k.MouseLeftButtonDown += (_, e) => { basilan = e.GetPosition(this); k.Focus(); };
        k.MouseLeftButtonUp += (_, _) => basilan = null;
        k.MouseMove += (_, e) =>
        {
            if (basilan is not { } b || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - b).Length < 6) return;
            basilan = null;
            k.Opacity = 0.4;
            DragDrop.DoDragDrop(k, new DataObject(PlanBicimi, g.ToString()), DragDropEffects.Move);
            k.Opacity = 1;
        };
        var m = new ContextMenu();
        foreach (var d in (int[])[30, 60, 90, 120]) DockEkleri.Ekle(m, Dil.B($"{d} dakika"), () => Degistir(p => p.Dakika = d));
        m.Items.Add(new Separator());
        DockEkleri.Ekle(m, Dil.C("Takvimden kaldır"), Sil);
        k.ContextMenu = m;
        // Klavyeyle: yukarı ve aşağı ok 15 dakika kaydırır, Shift ile süre değişir, Delete kaldırır.
        k.KeyDown += (_, e) =>
        {
            var yon = e.Key switch { Key.Up => -1, Key.Down => 1, _ => 0 };
            if (e.Key == Key.Delete) Sil();
            else if (yon == 0) return;
            else if (Keyboard.Modifiers == ModifierKeys.Shift) Degistir(p => p.Dakika = Math.Clamp(p.Dakika + yon * Ajanda.Adim, Ajanda.EnAz, Ajanda.EnCok));
            else Degistir(p => p.Bas = p.Bas.AddMinutes(yon * Ajanda.Adim));
            e.Handled = true;
        };
        return k;
        void Sil() => _b.Yan.Degistir(v => v.Planlar.RemoveAll(p => p.Kimlik == g));
    }

    private Border Gorev(YapilacakIs i)
    {
        var y = Uzun(i.Metin, 13);
        y.Margin = default;
        var k = Kart(y);
        (k.Cursor, k.Focusable) = (Cursors.Hand, true);
        AutomationProperties.SetName(k, i.Metin);
        Tasima.Kaynak(k, () => i.Metin, null);
        var m = new ContextMenu();
        DockEkleri.Ekle(m, Dil.C("Bugün ilk boş saate koy"), () => BosaKoy(_b, i.Metin, DateOnly.FromDateTime(DateTime.Now)));
        DockEkleri.Ekle(m, Dil.C("Yarın ilk boş saate koy"), () => BosaKoy(_b, i.Metin, DateOnly.FromDateTime(DateTime.Now).AddDays(1)));
        DockEkleri.Ekle(m, Dil.C("Bitti"), () => _b.Notlar.IsCevir(i));
        k.ContextMenu = m;
        return k;
    }

    private void Bagla()
    {
        if (_b.Takvim is not { } t) return;
        AracPenceresi.Goster(() => new TakvimBaglamaPenceresi(t));
    }
}

/// <summary>Google Takvim'in gizli iCal adresini ister. Adres yalnızca bu bilgisayarda, şifreli durur.</summary>
internal sealed class TakvimBaglamaPenceresi : AracPenceresi
{
    public TakvimBaglamaPenceresi(Moduller.TakvimHizmeti t) : base(Dil.C("Takvim bağla"), 560, 500)
    {
        Liste.Children.Add(Yazi(Dil.C("Google Takvim'i bağla"), 18, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Tidebar takvimini yalnızca okur, hiçbir etkinliği değiştirmez. Adres bu bilgisayarda şifreli durur."), soluk: true));
        Liste.Children.Add(Kart(Dikey(
            Uzun(Dil.C("1. Aşağıdaki düğmeyle Google Takvim ayarlarını aç.")),
            Uzun(Dil.C("2. Solda takviminin adına tıkla, \"Takvimi entegre et\" bölümüne in.")),
            Uzun(Dil.C("3. \"iCal biçiminde gizli adres\" satırını kopyalayıp buraya yapıştır.")),
            Dugme(Dil.C("Google Takvim ayarlarını aç"), () => { try { Process.Start(new ProcessStartInfo("https://calendar.google.com/calendar/r/settings") { UseShellExecute = true })?.Dispose(); } catch (System.ComponentModel.Win32Exception) { } }))));
        var durum = Uzun("", 12.5, soluk: true);
        var kutu = new PasswordBox { Margin = new Thickness(0, 12, 0, 8), MinHeight = 34, Padding = new Thickness(8, 6, 8, 6) };
        AutomationProperties.SetName(kutu, Dil.C("Takvimin gizli adresi"));
        void Yaz() => durum.Text = t.Hata ?? (t.SonAlma is not null ? Dil.B($"Bağlı. {t.Olaylar.Count} etkinlik geldi.") : t.Bagli ? Dil.C("Takvim yükleniyor...") : Dil.C("Henüz bağlı değil."));
        Liste.Children.Add(kutu);
        Liste.Children.Add(Sarmal(
            Dugme(Dil.C("Bağla"), () => { var a = kutu.Password; kutu.Clear(); if (!t.AdresYaz(a)) durum.Text = Dil.C("Bu bir takvim adresi değil. Adres https ile başlamalı."); else Yaz(); }),
            Dugme(Dil.C("Şimdi yenile"), () => _ = t.Yenile()),
            Dugme(Dil.C("Bağlantıyı kaldır"), t.Kopar)));
        Liste.Children.Add(durum);
        Liste.Children.Add(Uzun(Dil.C("iCal adresi veren başka takvimler de olur, örneğin Outlook ve Apple."), soluk: true));
        Yaz();
        t.Degisti += Yaz;
        Closed += (_, _) => t.Degisti -= Yaz;
    }
}
