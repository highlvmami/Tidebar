using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Tidebar.App.Yan;
using Tidebar.Core;
using static Tidebar.App.Yan.Arayuz;

namespace Tidebar.App.Bakim;

/// <summary>Windows'un paket yöneticisi. Dosyayı programın kendi adresinden indirir ve sağlamasını denetler.</summary>
internal static class Winget
{
    /// <returns>winget bu bilgisayarda yoksa null.</returns>
    public static async Task<(int Kod, string Cikti)?> Calistir(params string[] arguman)
    {
        var b = new ProcessStartInfo("winget.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var a in arguman) b.ArgumentList.Add(a);
        try
        {
            using var s = Process.Start(b);
            if (s is null) return null;
            var hata = s.StandardError.ReadToEndAsync();
            var cikti = await s.StandardOutput.ReadToEndAsync();
            await hata;
            await s.WaitForExitAsync();
            return (s.ExitCode, cikti);
        }
        catch (Win32Exception) { return null; }
    }

    public static Task<(int Kod, string Cikti)?> Listele() => Calistir("upgrade", "--source", "winget", "--accept-source-agreements", "--disable-interactivity");

    public static Task<(int Kod, string Cikti)?> Guncelle(string kimlik) =>
        Calistir("upgrade", "--id", kimlik, "--exact", "--source", "winget", "--silent", "--accept-source-agreements", "--accept-package-agreements", "--disable-interactivity");
}

/// <summary>Yeni sürümü çıkan programlar. Yalnızca seçilenler, onaydan sonra sırayla güncellenir.</summary>
internal sealed class ProgramPenceresi : AracPenceresi
{
    private readonly HashSet<ProgramGuncellemesi> _secili = [];
    private readonly Dictionary<ProgramGuncellemesi, (CheckBox Kutu, TextBlock Alt)> _satirlar = [];
    private readonly Button _guncelle;
    private bool _suruyor, _dur;

    public ProgramPenceresi() : base(Dil.C("Tidebar program güncelleyici"), 640, 660)
    {
        _guncelle = Dugme("", () => { });
        _guncelle.Click += async (_, _) => { if (_suruyor) { _dur = true; _guncelle.IsEnabled = false; _guncelle.Content = Dil.C("Bu program bitince duracak"); } else await Guncelle(); };
        Loaded += async (_, _) => await Ara();
        // Yarıda kesilen kurulum programı bozabilir; pencere kapanınca süren iş biter, sıradakine geçilmez.
        Closed += (_, _) => _dur = true;
    }

    private void Bas()
    {
        (_guncelle.Parent as Panel)?.Children.Remove(_guncelle);
        Liste.Children.Clear();
        Liste.Children.Add(Yazi(Dil.C("Program güncelleyici"), 20, kalin: true));
        Liste.Children.Add(Uzun(Dil.C("Windows'un kendi paket yöneticisi winget kullanılır. Program, kendi yayıncısının adresinden iner."), soluk: true));
    }

    private async Task Ara()
    {
        Bas();
        Liste.Children.Add(Uzun(Dil.C("Güncellemelere bakılıyor..."), 13));
        var c = await Winget.Listele();
        var l = c is { } x ? WingetListesi.Oku(x.Cikti) : [];
        Bas();
        _satirlar.Clear();
        _secili.Clear();
        if (c is null) { Liste.Children.Add(new Gorsel.Bos("\uE783", Dil.C("Bu bilgisayarda winget yok. Microsoft Store'dan \"Uygulama Yükleyicisi\"ni kurunca burası çalışır."))); return; }
        if (l.Count == 0)
        {
            // Güncelleme yokken de sıfırdan farklı kod dönebilir; tablo yoksa iki durum yalnızca bu kodla ayrılır.
            var yok = c.Value.Kod is 0 or unchecked((int)0x8A15002B);
            Liste.Children.Add(new Gorsel.Bos(yok ? "\uE73E" : "\uE783", yok ? Dil.C("Bütün programların güncel.") : Dil.C("Güncellemelere bakılamadı. İnternetini denetleyip yeniden dene.")));
            Liste.Children.Add(Sarmal(Dugme(Dil.C("Yeniden bak"), async () => await Ara())));
            return;
        }
        Liste.Children.Add(Sarmal(_guncelle, Dugme(Dil.C("Hepsini seç"), () => { if (!_suruyor) foreach (var (k, _) in _satirlar.Values) k.IsChecked = true; })));
        foreach (var p in l) Liste.Children.Add(Satir(p));
        Say();
    }

    private CheckBox Satir(ProgramGuncellemesi p)
    {
        var alt = Yazi(Dil.B($"{p.Surum} sürümünden {p.Yeni} sürümüne"), 11.5, soluk: true);
        var c = new CheckBox { Content = new StackPanel { Children = { Yazi(p.Ad), alt } }, Margin = new Thickness(4, 5, 0, 5), VerticalContentAlignment = VerticalAlignment.Center };
        c.SetResourceReference(ForegroundProperty, "Metin");
        AutomationProperties.SetName(c, p.Ad);
        c.Checked += (_, _) => { _secili.Add(p); Say(); };
        c.Unchecked += (_, _) => { _secili.Remove(p); Say(); };
        _satirlar[p] = (c, alt);
        return c;
    }

    private void Say()
    {
        if (_suruyor) return;
        _guncelle.Content = _secili.Count == 0 ? Dil.C("Güncellemek için seç") : Dil.B($"{_secili.Count} programı güncelle");
        _guncelle.IsEnabled = _secili.Count > 0;
    }

    private async Task Guncelle()
    {
        var sira = _satirlar.Keys.Where(_secili.Contains).ToList();
        if (MessageBox.Show(this, Dil.B($"{sira.Count} program güncellensin mi?") + "\n\n" + Dil.C("Güncellenen program açıksa kapanabilir, önce işini kaydet. Windows her kurulum için izin sorabilir. Devam edersen programların lisans koşullarını kabul etmiş olursun."),
            "Tidebar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        (_suruyor, _dur) = (true, false);
        _guncelle.Content = Dil.C("Durdur");
        foreach (var (k, _) in _satirlar.Values) k.IsEnabled = false;
        foreach (var p in sira)
        {
            if (_dur) break;
            var (kutu, alt) = _satirlar[p];
            alt.Text = Dil.C("Güncelleniyor...");
            var s = await Winget.Guncelle(p.Kimlik);
            kutu.IsChecked = false;
            if (s is { Kod: 0 }) { alt.Text = Dil.B($"Güncellendi, sürüm {p.Yeni}"); _satirlar.Remove(p); }
            else alt.Text = s is { } h ? Dil.B($"Güncellenemedi, winget kodu 0x{h.Kod:X8}. Programı kendi içinden güncellemeyi dene.") : Dil.C("Güncellenemedi, winget çalışmadı.");
        }
        _suruyor = false;
        foreach (var (k, _) in _satirlar.Values) k.IsEnabled = true;
        Say();
    }
}
