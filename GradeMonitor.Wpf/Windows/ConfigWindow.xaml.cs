using System.Windows;
using System.Windows.Controls;
using GradeMonitor.Wpf.ViewModels;

namespace GradeMonitor.Wpf.Windows;

public partial class ConfigWindow : Window
{
    private ConfigWindowViewModel? _viewModel;

    public ConfigWindow()
    {
        InitializeComponent();
        _viewModel = new ConfigWindowViewModel();
        DataContext = _viewModel;
        
        // 绑定密码框
        Loaded += (s, e) =>
        {
            if (_viewModel != null)
            {
                var passwordBox = FindName("PasswordBox") as PasswordBox;
                if (passwordBox != null)
                {
                    passwordBox.Password = _viewModel.Password;
                    passwordBox.PasswordChanged += (sender, args) =>
                    {
                        _viewModel.Password = passwordBox.Password;
                    };
                }
                
                var emailPasswordBox = FindName("EmailPasswordBox") as PasswordBox;
                if (emailPasswordBox != null)
                {
                    emailPasswordBox.Password = _viewModel.FromPassword;
                    emailPasswordBox.PasswordChanged += (sender, args) =>
                    {
                        _viewModel.FromPassword = emailPasswordBox.Password;
                    };
                }
            }
        };
    }
}
