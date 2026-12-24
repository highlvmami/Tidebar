using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Tidebar.App.BaslatMenusu;
using Tidebar.App.DockAlani;
using Tidebar.App.Ortam;
using Tidebar.App.Sekmeler;
using Tidebar.Core;
using Tidebar.Core.Ayar;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Yan;

/// <summary>Sol ve sağ panelin sekmeleri. İçerik sekme ilk açılınca kurulur.</summary>
internal sealed partial class YanSekmeler(Baglam baglam, Func<YanPanel?> panel) : IDisposable
{
    private UygulamaDeposu? _uygulamalar;
    private Depo<YanVeri> D => baglam.Yan;

    /// <summary>Bütün sekmeler. Hangisinin hangi panelde duracağını yerleşim belirler.</summary>
    public IReadOnlyList<YanSekme> Hepsi => [.. Sol, .. Sag];

    private IReadOnlyList<YanSekme> Sol =>
    [
        new("sol-uygulama", "\uE71D", Dil.C("Uygulamalar"), Uygulamalar),
        new("sol-dosya", "\uE8B7", Dil.C("Dosyalar"), Dosyalar),
        new("sol-alan", "\uE7C4", Dil.C("Çalışma alanları"), Alanlar),
        new("sol-proje", "\uE943", Dil.C("Projeler"), Projeler),
        new("sol-ders", "\uE7BE", Dil.C("Dersler"), Dersler),
        new("sol-kod", "\uE8C8", Dil.C("Kod parçacıkları"), Parcaciklar),
        new("sol-github", "\uE774", "GitHub", Github),
        new("sol-liste", "\uE8FD", Dil.C("İzleme ve okuma listesi"), () => Gorsel.Tasima.Hedef(IzlemeListesi(), m => ListeOgesi.Oku(m, ListeTuru.Oku) is { } o && D.Degistir(v => v.Listem.Add(o)))),
    ];

    public void Dispose() => _uygulamalar?.Dispose();

    private void Tutarak(Action i)
    {
        var p = panel();
        if (p is not null) p.Tut = true;
        try { i(); }
        finally { if (p is not null) { p.Tut = false; p.Activate(); } }
    }

    private string? KlasorSec(string baslik)
    {
        string? k = null;
        Tutarak(() => { var d = new OpenFolderDialog { Title = baslik }; if (d.ShowDialog(panel()) == true) k = d.FolderName; });
        return k;
    }

    private void Calistir(string yol, string arguman = "")
    {
        if (!UygulamaDeposu.Ac(yol, arguman)) baglam.AdadaGoster(Dil.C("Açılamadı"));
        panel()?.Kapan();
    }

    private void KlasorAc(string yol)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { yol } })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
        panel()?.Kapan();
    }

    private FrameworkElement Uygulamalar()
    {
        _uygulamalar ??= new UygulamaDeposu();
        var liste = new StackPanel();
        var kutu = Kutu(Dil.C("Uygulama ara"));
        var hepsi = false;
        void Yaz()
        {
            liste.Children.Clear();
            var bulunan = kutu.Text.Trim().Length == 0 ? _uygulamalar.Uygulamalar : UygulamaArama.Ara(_uygulamalar.Uygulamalar, kutu.Text, u => u.Ad);
            foreach (var u in bulunan.Take(hepsi ? 1000 : 40))
            {
                var resim = new Image { Width = 24, Height = 24, Margin = new Thickness(0, 0, 10, 0) };
                // İkon ancak satır ekrana gelince okunur.
                resim.Loaded += (_, _) => resim.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding(nameof(Uygulama.Ikon)) { Source = u });
                var d = new Button { Style = Kaynak<Style>("SatirDugmesi"), Content = Yatay(resim, Yazi(u.Ad)) };
                System.Windows.Automation.AutomationProperties.SetName(d, u.Ad);
                d.Click += (_, _) => Calistir(u.Yol);
                liste.Children.Add(d);
            }
            if (!hepsi && bulunan.Count > 40) liste.Children.Add(Dugme(Dil.B($"{bulunan.Count - 40} uygulama daha göster"), () => { hepsi = true; Yaz(); }));
        }
        kutu.TextChanged += (_, _) => Yaz();
        kutu.PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && UygulamaArama.Ara(_uygulamalar.Uygulamalar, kutu.Text, u => u.Ad) is [var ilk, ..]) Calistir(ilk.Yol); };
        _uygulamalar.Degisti += Yaz;
        Yaz();
        var g = Ipuclu(kutu, Dil.C("Uygulama ara"));
        DockPanel.SetDock(g, Dock.Top);
        kutu.Loaded += (_, _) => kutu.Focus();
        return new DockPanel { Children = { g, Kaydir(liste) } };
    }

    private FrameworkElement Dosyalar()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            liste.Children.Add(Baslik(Dil.C("Favori klasörler")));
            foreach (var k in D.Veri.FavoriKlasorler)
                liste.Children.Add(Satir(Path.GetFileName(k) is { Length: > 0 } a ? a : k, k, () => KlasorAc(k), IkonDeposu.Al(k), Simge("\uE711", Dil.B($"Favorilerden çıkar: {k}"), () => { D.Degistir(v => v.FavoriKlasorler.Remove(k)); Yaz(); }, 26)));
            liste.Children.Add(Dugme(Dil.C("Klasör ekle"), () => { if (KlasorSec(Dil.C("Favori klasör")) is { } k && !D.Veri.FavoriKlasorler.Contains(k)) { D.Degistir(v => v.FavoriKlasorler.Add(k)); Yaz(); } }));
            liste.Children.Add(Baslik(Dil.C("Son dosyalar, boşluk tuşu önizler")));
            foreach (var f in SonDosyalar.Al(18))
            {
                var s = Satir(Path.GetFileName(f), Path.GetDirectoryName(f), () => Calistir(f), IkonDeposu.Al(f), Simge("\uE7B3", Dil.B($"Önizle: {Path.GetFileName(f)}"), () => Onizle(f), 26));
                s.PreviewKeyDown += (_, e) => { if (e.Key == Key.Space) { e.Handled = true; Onizle(f); } };
                s.PreviewKeyUp += (_, e) => { if (e.Key == Key.Space) e.Handled = true; };
                // Fareyle üstüne gelince de boşluk çalışsın.
                s.MouseEnter += (_, _) => (((DockPanel)s).Children[^1] as Button)?.Focus();
                liste.Children.Add(s);
            }
        }
        Yaz();
        return Kaydir(liste);
    }

    private void Onizle(string dosya) => Tutarak(() => new DosyaOnizleme(dosya) { Owner = panel() }.ShowDialog());

    private FrameworkElement Alanlar()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            liste.Children.Add(Uzun(Dil.C("Bir alanı açınca içindeki uygulamaların hepsi birden başlar."), soluk: true));
            foreach (var a in D.Veri.Alanlar)
            {
                var ic = new StackPanel();
                foreach (var u in a.Uygulamalar)
                    ic.Children.Add(Satir(u.Ad, null, () => Calistir(u.Yol, u.Arguman), IkonDeposu.Al(u.Yol), Simge("\uE711", Dil.B($"Çıkar: {u.Ad}"), () => { D.Degistir(_ => a.Uygulamalar.Remove(u)); Yaz(); }, 26)));
                ic.Children.Add(Sarmal(
                    Dugme(Dil.C("Hepsini aç"), () => { foreach (var u in a.Uygulamalar) UygulamaDeposu.Ac(u.Yol, u.Arguman); panel()?.Kapan(); }),
                    Dugme(Dil.C("Açık olanları ekle"), () => { D.Degistir(_ => a.Uygulamalar.AddRange(AcikUygulamalar().Where(y => !a.Uygulamalar.Exists(x => x.Yol == y.Yol)))); Yaz(); }),
                    Dugme(Dil.C("Program seç"), () => Tutarak(() =>
                    {
                        var d = new OpenFileDialog { Title = Dil.B($"{a.Ad} alanına ekle"), Filter = "Program veya dosya|*.*", DereferenceLinks = true };
                        if (d.ShowDialog(panel()) == true) { D.Degistir(_ => a.Uygulamalar.Add(new SabitUygulama(Path.GetFileNameWithoutExtension(d.FileName), d.FileName))); Yaz(); }
                    }))));
                liste.Children.Add(Baslik(a.Ad));
                liste.Children.Add(Kart(ic));
            }
            if (baglam.CiftAc is not { } ac) return;
            liste.Children.Add(Baslik(Dil.C("Pencere çiftleri")));
            var cift = new StackPanel();
            foreach (var c in D.Veri.Ciftler)
                cift.Children.Add(Satir(c.Ad, null, () => { panel()?.Kapan(); ac(c); }, IkonDeposu.Al(c.SolYol), Simge("\uE711", Dil.B($"Çifti sil: {c.Ad}"), () => { D.Degistir(v => v.Ciftler.Remove(c)); Yaz(); }, 26)));
            if (D.Veri.Ciftler.Count == 0) cift.Children.Add(Uzun(Dil.C("İki pencereyi yan yana getirip aşağıdaki düğmeye bas."), soluk: true));
            cift.Children.Add(Dugme(Dil.C("Öndeki iki pencereyi çift yap"), () => { panel()?.Kapan(); baglam.KomutCalistir("cift-kaydet"); }));
            liste.Children.Add(Kart(cift));
        }
        Yaz();
        return Kaydir(liste);
    }

    /// <summary>Şu an penceresi olan uygulamalar.</summary>
    private List<SabitUygulama> AcikUygulamalar()
    {
        using var p = new Native.AcikPencereler(() => Oyunlar.Liste(baglam.Ayarlar.Simdiki.EkOyunlar), dinle: false);
        return [.. p.Listele().Select(x => x.Yol).Where(y => File.Exists(y)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(y => new SabitUygulama(FileVersionInfo.GetVersionInfo(y).FileDescription is { Length: > 0 } a ? a : Path.GetFileNameWithoutExtension(y), y))];
    }

    private FrameworkElement Projeler()
    {
        var liste = new StackPanel();
        void Yaz()
        {
            liste.Children.Clear();
            liste.Children.Add(Sarmal(Dugme(Dil.C("Proje klasörü ekle"), () =>
            {
                if (KlasorSec(Dil.C("Projelerinin durduğu klasör")) is { } k && !D.Veri.ProjeKokleri.Contains(k)) { D.Degistir(v => v.ProjeKokleri.Add(k)); Yaz(); }
            }), Dugme(Dil.C("Yenile"), Yaz)));
            if (D.Veri.ProjeKokleri.Count == 0) liste.Children.Add(Uzun(Dil.C("Projelerinin içinde durduğu klasörü seç, örneğin Projeler. Alt klasörler listelenir."), soluk: true));
            foreach (var kok in D.Veri.ProjeKokleri)
            {
                liste.Children.Add(Satir(kok, null, null, null, Simge("\uE711", Dil.B($"Listeden çıkar: {kok}"), () => { D.Degistir(v => v.ProjeKokleri.Remove(kok)); Yaz(); }, 26)));
                try
                {
                    // Seçilen klasörün kendisi de proje olabilir.
                    var projeler = Directory.Exists(Path.Combine(kok, ".git")) ? [new DirectoryInfo(kok)] : new DirectoryInfo(kok).EnumerateDirectories().Where(k => (k.Attributes & FileAttributes.Hidden) == 0 && !k.Name.StartsWith('.')).OrderByDescending(k => k.LastWriteTimeUtc).Take(40).ToArray();
                    foreach (var p in projeler) liste.Children.Add(Proje(p));
                }
                catch (Exception h) when (h is IOException or UnauthorizedAccessException) { liste.Children.Add(Uzun(Dil.C("Klasör okunamadı."), soluk: true)); }
            }
        }
        Yaz();
        return Kaydir(liste);
    }

    private FrameworkElement Proje(DirectoryInfo p)
    {
        var durum = Yazi("", 11.5, soluk: true);
        var ayrinti = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(8, 2, 0, 6) };
        var git = Path.Exists(Path.Combine(p.FullName, ".git"));
        var acik = false;
        var ust = Satir(p.Name, null, async () =>
        {
            acik = !acik;
            ayrinti.Visibility = acik ? Visibility.Visible : Visibility.Collapsed;
            if (!acik || ayrinti.Children.Count > 0) return;
            ayrinti.Children.Add(Sarmal(
                Dugme(Dil.C("Klasör"), () => KlasorAc(p.FullName)),
                Dugme("VS Code", () => Kodla(p.FullName)),
                Dugme("Terminal", () => Terminal(p.FullName))));
            if (!git) return;
            foreach (var s in (await Git(p.FullName, GitDurumu.SonKomutu) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                if (s.Split('\t', 3) is [var ozet, var zaman, var baslik]) ayrinti.Children.Add(Satir(baslik, $"{ozet}, {zaman}", null));
        }, null, durum);
        durum.Margin = new Thickness(6, 0, 6, 0);
        if (git) durum.Loaded += async (_, _) =>
        {
            if (durum.Text.Length > 0) return;
            durum.Text = "...";
            durum.Text = await Git(p.FullName, GitDurumu.DurumKomutu) is { } c ? GitDurumu.Oku(c) is var g ? $"{g.Dal}, {g.Ozet}" : "" : Dil.C("git yok");
        };
        return Dikey(ust, ayrinti);
    }

    private static readonly SemaphoreSlim GitSirasi = new(3);

    /// <returns>git yoksa veya hata verdiyse null.</returns>
    private static async Task<string?> Git(string klasor, string[] komut)
    {
        await GitSirasi.WaitAsync();
        try
        {
            var b = new ProcessStartInfo("git") { WorkingDirectory = Path.GetTempPath(), RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
            b.ArgumentList.Add("-C");
            b.ArgumentList.Add(klasor);
            foreach (var k in komut) b.ArgumentList.Add(k);
            using var s = Process.Start(b)!;
            using var sure = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            _ = s.StandardError.ReadToEndAsync(sure.Token);
            try
            {
                var c = await s.StandardOutput.ReadToEndAsync(sure.Token);
                await s.WaitForExitAsync(sure.Token);
                return s.ExitCode == 0 ? c : null;
            }
            catch (OperationCanceledException) { s.Kill(); return null; }
        }
        catch (System.ComponentModel.Win32Exception) { return null; }
        finally { GitSirasi.Release(); }
    }

    private void Kodla(string klasor)
    {
        var kod = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft VS Code", "Code.exe");
        if (!File.Exists(kod)) kod = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft VS Code", "Code.exe");
        if (!File.Exists(kod)) { baglam.AdadaGoster(Dil.C("VS Code bulunamadı")); return; }
        Process.Start(new ProcessStartInfo(kod) { ArgumentList = { klasor } })?.Dispose();
        panel()?.Kapan();
    }

    private void Terminal(string klasor)
    {
        try { Process.Start(new ProcessStartInfo("wt.exe") { ArgumentList = { "-d", klasor }, UseShellExecute = true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { Process.Start(new ProcessStartInfo("powershell.exe") { WorkingDirectory = klasor, UseShellExecute = true })?.Dispose(); }
        panel()?.Kapan();
    }

    private FrameworkElement Dersler()
    {
        var liste = new StackPanel();
        var kutu = Kutu(Dil.C("Ders ekle"), k =>
        {
            if (DersProgrami.Oku(k.Text) is not { } d) { k.BorderBrush = Kaynak<Brush>("Uyari"); baglam.AdadaGoster(Dil.C("Örnek: Matematik pazartesi 09:00-10:30 B204")); return; }
            D.Degistir(v => v.Dersler.Add(d));
            k.Clear();
            Yaz();
        });
        void Yaz()
        {
            liste.Children.Clear();
            var simdi = DateTime.Now;
            if (DersProgrami.Siradaki(D.Veri.Dersler, simdi) is { } s)
            {
                var kalan = s.Bas - simdi;
                liste.Children.Add(Kart(Dikey(Yazi(s.Ders.Ad, 16, kalin: true), Yazi(s.Suruyor ? Dil.B($"Şu an sürüyor, {s.Ders.Bit:HH:mm} biter") : $"{(kalan.TotalHours < 24 ? Dil.B($"{(int)kalan.TotalHours} sa {kalan.Minutes} dk sonra") : s.Bas.ToString("dddd HH:mm"))} {s.Ders.Yer}", 12.5, soluk: true))));
            }
            foreach (var g in baglam.Notlar.Gunler.Where(g => g.Tarih >= DateOnly.FromDateTime(simdi)).Take(4))
                liste.Children.Add(Satir(g.Ad, g.Tarih.ToString(Dil.GunBicimi), null, null, Yazi(Notlar.Kalan(g.Tarih, DateOnly.FromDateTime(simdi)), 13, kalin: true)));
            if (baglam.Notlar.Gunler.Count == 0) liste.Children.Add(Uzun(Dil.C("Sınav günlerini adadaki Takvim sekmesinden ekleyince burada geri sayar."), soluk: true));
            foreach (var gun in D.Veri.Dersler.GroupBy(d => ((int)d.Gun + 6) % 7).OrderBy(g => g.Key))
            {
                liste.Children.Add(Baslik(Dil.Kultur.DateTimeFormat.DayNames[(gun.Key + 1) % 7]));
                foreach (var d in gun.OrderBy(d => d.Bas))
                    liste.Children.Add(Satir(d.Ad, $"{d.Bas:HH:mm}-{d.Bit:HH:mm} {d.Yer}", () => DersKlasoru(d), null,
                        Simge("\uE8B7", Dil.B($"{d.Ad} klasörünü seç"), () => { if (KlasorSec(Dil.B($"{d.Ad} klasörü")) is { } k) { D.Degistir(v => { for (var i = 0; i < v.Dersler.Count; i++) if (v.Dersler[i].Ad == d.Ad) v.Dersler[i] = v.Dersler[i] with { Klasor = k }; }); Yaz(); } }, 26),
                        Simge("\uE711", Dil.B($"Sil: {d.Ad}"), () => { D.Degistir(v => v.Dersler.Remove(d)); Yaz(); }, 26)));
            }
        }
        Yaz();
        var ust = Ipuclu(kutu, Dil.C("Matematik pazartesi 09:00-10:30 B204"));
        DockPanel.SetDock(ust, Dock.Top);
        return new DockPanel { Children = { ust, Kaydir(liste) } };
    }

    private void DersKlasoru(Ders d)
    {
        if (Directory.Exists(d.Klasor)) KlasorAc(d.Klasor);
        else baglam.AdadaGoster(Dil.C("Yanındaki klasör simgesinden bu dersin klasörünü seç"));
    }

    private FrameworkElement Parcaciklar()
    {
        var liste = new StackPanel();
        var ara = Kutu(Dil.C("Parçacıklarda ara"));
        void Yaz()
        {
            liste.Children.Clear();
            foreach (var p in ara.Text.Trim().Length == 0 ? D.Veri.Parcaciklar : UygulamaArama.Ara(D.Veri.Parcaciklar, ara.Text, p => p.Ad))
                liste.Children.Add(Satir(p.Ad, p.Kod.ReplaceLineEndings(" ").Trim() is var o && o.Length > 70 ? o[..70] : o, () => { if (Pano.Yaz(p.Kod)) baglam.AdadaGoster(Dil.C("Kopyalandı")); }, null,
                    Simge("\uE711", Dil.B($"Sil: {p.Ad}"), () => { D.Degistir(v => v.Parcaciklar.Remove(p)); Yaz(); }, 26)));
            if (D.Veri.Parcaciklar.Count == 0) liste.Children.Add(Uzun(Dil.C("Sık kullandığın kodu aşağıya yapıştırıp ad ver. Tıklayınca panoya kopyalanır."), soluk: true));
        }
        ara.TextChanged += (_, _) => Yaz();
        var ad = Kutu(Dil.C("Parçacığın adı"));
        var kod = Kutu(Dil.C("Kod"), cokSatir: true);
        (kod.FontFamily, kod.MaxHeight, kod.VerticalScrollBarVisibility) = (new FontFamily("Cascadia Mono, Consolas"), 160, ScrollBarVisibility.Auto);
        var alt = Dikey(Ipuclu(ad, Dil.C("Ad")), Ipuclu(kod, Dil.C("Kod")), Dugme(Dil.C("Kaydet"), () =>
        {
            if (kod.Text.Trim().Length == 0) return;
            var a = ad.Text.Trim() is { Length: > 0 } x ? x : kod.Text.Trim().Split('\n')[0].Trim();
            D.Degistir(v => { v.Parcaciklar.RemoveAll(p => p.Ad == a); v.Parcaciklar.Insert(0, new KodParcacigi(a, kod.Text)); });
            ad.Clear(); kod.Clear(); Yaz();
        }));
        Yaz();
        var ust = Ipuclu(ara, Dil.C("Ara"));
        DockPanel.SetDock(ust, Dock.Top);
        DockPanel.SetDock(alt, Dock.Bottom);
        return new DockPanel { Children = { ust, alt, Kaydir(liste) } };
    }
}
