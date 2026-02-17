using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GradeMonitor.Models;
using GradeMonitor.Services;
using GradeMonitor.Utils;
using GradeMonitor.Wpf.Windows;

namespace GradeMonitor.Wpf.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private GradeMonitorService? _monitorService;
    private readonly StringBuilder _logBuilder = new();

    [ObservableProperty]
    private string _statusText = "未启动";

    [ObservableProperty]
    private string _lastCheckText = "-";

    [ObservableProperty]
    private string _gradeCountText = "已监控课程数：0";

    [ObservableProperty]
    private string _logText = "";

    public MainWindowViewModel()
    {
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        try
        {
            AddLog("正在加载配置...");
            var config = ConfigHelper.LoadConfig();
            
            // 调试信息：显示配置加载情况（不显示完整密码）
            AddLog($"配置加载成功 - 学号: {config.StudentId}, 密码长度: {config.Password.Length}, 检查间隔: {config.CheckInterval}分钟");

            AddLog("正在初始化服务...");
            var zjuAmService = new ZjuAmService();
            var zdbkService = new ZdbkService();
            var emailService = new EmailService(
                config.Email.SmtpServer,
                config.Email.SmtpPort,
                config.Email.FromEmail,
                config.Email.FromPassword,
                config.Email.ToEmail
            );

            _monitorService = new GradeMonitorService(
                zjuAmService,
                zdbkService,
                emailService,
                config.StudentId,
                config.Password,
                config.CheckInterval
            );

            // 订阅事件
            _monitorService.StatusChanged += MonitorService_StatusChanged;
            _monitorService.NewGradesDetected += MonitorService_NewGradesDetected;

            AddLog("正在初始化监控服务...");
            await _monitorService.InitializeAsync();

            StatusText = "就绪";
            if (_monitorService != null)
            {
                // 通过反射获取成绩数量
                var lastGradesField = _monitorService.GetType().GetField("_lastGrades", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (lastGradesField?.GetValue(_monitorService) is List<Grade> grades)
                {
                    GradeCountText = $"已监控课程数：{grades.Count}";
                }
            }
            AddLog("初始化完成，可以开始监控");
        }
        catch (Exception ex)
        {
            StatusText = "初始化失败";
            AddLog($"初始化失败：{ex.Message}");
            MessageBox.Show($"初始化失败：{ex.Message}\n\n请检查 appsettings.json 文件。",
                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void MonitorService_StatusChanged(object? sender, string message)
    {
        AddLog(message);
        LastCheckText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        
        // 更新状态文本
        if (message.Contains("监控已启动"))
        {
            StatusText = "监控中";
        }
        else if (message.Contains("监控已停止"))
        {
            StatusText = "已停止";
        }
        else if (message.Contains("初始化"))
        {
            StatusText = "初始化中...";
        }
    }

    private void MonitorService_NewGradesDetected(object? sender, List<Grade> grades)
    {
        var message = new StringBuilder();
        message.AppendLine($"🎉 发现 {grades.Count} 门课程成绩更新！");
        message.AppendLine();
        foreach (var grade in grades)
        {
            message.AppendLine($"  📚 {grade.CourseName}: {grade.Score ?? "未出成绩"} ({grade.Credit} 学分)");
        }

        AddLog(message.ToString());

        MessageBox.Show(message.ToString() + "\n邮件已发送！",
            "新成绩通知",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    [RelayCommand]
    private void Start()
    {
        if (_monitorService == null) return;

        try
        {
            _monitorService.StartMonitoring();
            StatusText = "监控中";
            AddLog("监控已启动");
        }
        catch (Exception ex)
        {
            AddLog($"启动失败：{ex.Message}");
            MessageBox.Show($"启动失败：{ex.Message}",
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void Stop()
    {
        if (_monitorService == null) return;

        _monitorService.StopMonitoring();
        StatusText = "已停止";
        AddLog("监控已停止");
    }

    [RelayCommand]
    private void ClearLog()
    {
        _logBuilder.Clear();
        LogText = "";
        AddLog("日志已清空");
    }

    [RelayCommand]
    private void Config()
    {
        var configWindow = new Windows.ConfigWindow();
        if (configWindow.ShowDialog() == true)
        {
            // 重新加载配置
            InitializeAsync();
        }
    }

    [RelayCommand]
    private async Task ManualCheck()
    {
        if (_monitorService == null)
        {
            MessageBox.Show("监控服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            AddLog("手动触发检查...");
            StatusText = "检查中...";
            
            // 直接调用公开方法 CheckForUpdatesAsync
            await _monitorService.CheckForUpdatesAsync();
            AddLog("手动检查完成");
        }
        catch (Exception ex)
        {
            AddLog($"手动检查失败：{ex.Message}");
            MessageBox.Show($"手动检查失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ShowCourses()
    {
        if (_monitorService == null)
        {
            MessageBox.Show("监控服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            // 通过反射获取成绩列表
            var lastGradesField = _monitorService.GetType().GetField("_lastGrades", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (lastGradesField?.GetValue(_monitorService) is List<Grade> grades && grades.Count > 0)
            {
                var courseList = string.Join("\n", grades.Select((g, i) => 
                    $"{i + 1}. {g.CourseName} ({g.Credit} 学分) - {g.Score ?? "未出成绩"}"));
                
                MessageBox.Show($"当前监控的课程列表（共 {grades.Count} 门）：\n\n{courseList}", 
                    "课程列表", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("当前没有监控的课程", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"获取课程列表失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task TestEmail()
    {
        if (_monitorService == null)
        {
            MessageBox.Show("监控服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            // 通过反射获取 EmailService
            var emailServiceField = _monitorService.GetType().GetField("_emailService", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (emailServiceField?.GetValue(_monitorService) is EmailService emailService)
            {
                AddLog("正在发送测试邮件...");
                
                // 创建测试成绩
                var testGrade = new Grade
                {
                    CourseId = "TEST001",
                    CourseName = "测试课程",
                    Score = "100",
                    Credit = 2.0,
                    Year = "2024",
                    Semester = "1"
                };
                
                await emailService.SendGradeNotificationAsync(new List<Grade> { testGrade });
                AddLog("测试邮件发送成功！请检查收件箱。");
                MessageBox.Show("测试邮件发送成功！\n\n请检查收件箱（包括垃圾邮件文件夹）。", 
                    "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("无法获取邮件服务", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            AddLog($"测试邮件发送失败：{ex.Message}");
            MessageBox.Show($"测试邮件发送失败：{ex.Message}\n\n请检查邮件配置是否正确。", 
                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void About()
    {
        MessageBox.Show(
            "浙大成绩监控软件 v2.0 (WPF版)\n\n" +
            "功能：\n" +
            "✅ 自动监控成绩更新\n" +
            "✅ 邮件通知新成绩\n" +
            "✅ Material Design 现代化界面\n\n" +
            "基于 Celechron 项目开发",
            "关于",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void AddLog(string message)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        _logBuilder.AppendLine($"[{timestamp}] {message}");
        LogText = _logBuilder.ToString();
    }
}
