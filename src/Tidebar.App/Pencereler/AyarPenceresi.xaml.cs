using System.Windows;

namespace Tidebar.App.Pencereler;

public partial class AyarPenceresi : Window
{
    public AyarPenceresi(AyarModeli model)
    {
        InitializeComponent();
        DataContext = model;
        Closed += (_, _) => model.Dispose();
    }

    private void Kapat_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
