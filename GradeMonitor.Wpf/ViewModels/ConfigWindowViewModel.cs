using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GradeMonitor.Models;
using GradeMonitor.Utils;
using GradeMonitor.Wpf.Windows;

namespace GradeMonitor.Wpf.ViewModels;

public partial class ConfigWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _studentId = "";

    [ObservableProperty]
    private string _password = "";

    [ObservableProperty]
    private string _smtpServer = "smtp.qq.com";

    [ObservableProperty]
    private string _smtpPort = "587";

    [ObservableProperty]
    private string _fromEmail = "";

    [ObservableProperty]
    private string _fromPassword = "";

    [ObservableProperty]
    private string _toEmail = "";

    [ObservableProperty]
    private string _checkInterval = "10";

    public ConfigWindowViewModel()
    {
        LoadConfig();
    }

    private void LoadConfig()
    {
        try
        {
            var config = ConfigHelper.LoadConfig();
            StudentId = config.StudentId;
            Password = config.Password;
            SmtpServer = config.Email.SmtpServer;
            SmtpPort = config.Email.SmtpPort.ToString();
            FromEmail = config.Email.FromEmail;
            FromPassword = config.Email.FromPassword;
            ToEmail = config.Email.ToEmail;
            CheckInterval = config.CheckInterval.ToString();
        }
        catch (FileNotFoundException)
        {
            // 配置文件不存在，使用默认值
        }
        catch (Exception ex)
        {
            MessageBox.Show($"加载配置失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void Save()
    {
        // 验证输入
        if (string.IsNullOrWhiteSpace(StudentId))
        {
            MessageBox.Show("请输入学号", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(Password))
        {
            MessageBox.Show("请输入密码", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(FromEmail) || string.IsNullOrWhiteSpace(ToEmail))
        {
            MessageBox.Show("请输入邮箱地址", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var config = new AppConfig
            {
                StudentId = StudentId.Trim(),
                Password = Password,
                Email = new EmailConfig
                {
                    SmtpServer = SmtpServer.Trim(),
                    SmtpPort = int.TryParse(SmtpPort, out var port) ? port : 587,
                    FromEmail = FromEmail.Trim(),
                    FromPassword = FromPassword,
                    ToEmail = ToEmail.Trim()
                },
                CheckInterval = int.TryParse(CheckInterval, out var interval) ? interval : 10
            };

            ConfigHelper.SaveConfig(config);
            
            // 验证保存是否成功
            var savedConfig = ConfigHelper.LoadConfig();
            if (savedConfig.StudentId != config.StudentId || savedConfig.Password != config.Password)
            {
                MessageBox.Show($"配置保存可能失败！\n\n保存的学号：{savedConfig.StudentId}\n保存的密码长度：{savedConfig.Password.Length}\n\n请检查配置文件。", 
                    "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                MessageBox.Show("配置已保存", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            
            // 关闭窗口
            var window = Application.Current.Windows.OfType<ConfigWindow>().FirstOrDefault();
            if (window != null)
            {
                window.DialogResult = true;
                window.Close();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存配置失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
