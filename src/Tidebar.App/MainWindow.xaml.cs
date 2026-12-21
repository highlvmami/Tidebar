using System.Windows;
using Tidebar.Core;

namespace Tidebar.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Baslik.Text = $"{UygulamaBilgisi.Ad} {UygulamaBilgisi.Surum}";
    }
}
