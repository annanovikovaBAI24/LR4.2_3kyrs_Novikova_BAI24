using System.Windows;

namespace LR4_2_3kyrs_Novikova_BAI24;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}