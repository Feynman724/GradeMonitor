using System.Windows;
using GradeMonitor.Wpf.ViewModels;

namespace GradeMonitor.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
