namespace Tidebar.Core.Ayar;

/// <param name="Yol">Çalıştırılabilir dosya, klasör veya shell:AppsFolder\ ile başlayan uygulama kimliği.</param>
public sealed record SabitUygulama(string Ad, string Yol, string Arguman = "");

public sealed record DockKlasoru(string Ad, List<SabitUygulama> Uygulamalar);
