using System.Timers;
using System.Threading;
using GradeMonitor.Models;

namespace GradeMonitor.Services;

/// <summary>
/// 成绩监控服务
/// 核心业务逻辑：定时检查成绩更新并发送通知
/// </summary>
public class GradeMonitorService : IDisposable
{
    private readonly ZjuAmService _zjuAmService;
    private readonly ZdbkService _zdbkService;
    private readonly EmailService _emailService;
    private readonly string _studentId;
    private readonly string _password;
    private readonly int _checkIntervalMinutes;

    private System.Timers.Timer? _timer;
    private List<Grade> _lastGrades = new();
    private bool _isRunning = false;
    private readonly SemaphoreSlim _checkLock = new(1, 1);

    public event EventHandler<string>? StatusChanged;
    public event EventHandler<List<Grade>>? NewGradesDetected;

    public GradeMonitorService(
        ZjuAmService zjuAmService,
        ZdbkService zdbkService,
        EmailService emailService,
        string studentId,
        string password,
        int checkIntervalMinutes)
    {
        _zjuAmService = zjuAmService;
        _zdbkService = zdbkService;
        _emailService = emailService;
        _studentId = studentId;
        _password = password;
        // 防止配置错误导致 Timer Interval 抛异常或过于频繁请求
        _checkIntervalMinutes = checkIntervalMinutes > 0 ? checkIntervalMinutes : 10;
    }

    /// <summary>
    /// 初始化并获取初始成绩
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            OnStatusChanged("正在登录统一身份认证...");
            var ssoCookie = await _zjuAmService.GetSsoCookieAsync(_studentId, _password);
            OnStatusChanged("统一身份认证登录成功");

            OnStatusChanged("正在登录教务网...");
            await _zdbkService.LoginAsync(ssoCookie);
            OnStatusChanged("教务网登录成功");

            OnStatusChanged("正在获取初始成绩...");
            _lastGrades = await _zdbkService.GetTranscriptAsync();
            OnStatusChanged($"已获取 {_lastGrades.Count} 门课程的成绩");
        }
        catch (Exception ex)
        {
            OnStatusChanged($"初始化失败：{ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 开始监控
    /// </summary>
    public void StartMonitoring()
    {
        if (_isRunning)
        {
            return;
        }

        _timer = new System.Timers.Timer(_checkIntervalMinutes * 60 * 1000);
        _timer.Elapsed += async (sender, e) => await CheckForUpdatesAsync();
        _timer.AutoReset = true;
        _timer.Start();

        _isRunning = true;
        OnStatusChanged($"监控已启动，每 {_checkIntervalMinutes} 分钟检查一次");
    }

    /// <summary>
    /// 停止监控
    /// </summary>
    public void StopMonitoring()
    {
        _timer?.Stop();
        _timer?.Dispose();
        _timer = null;
        _isRunning = false;
        OnStatusChanged("监控已停止");
    }

    /// <summary>
    /// 检查成绩更新
    /// </summary>
    public async Task CheckForUpdatesAsync()
    {
        // 避免定时器重入导致并发请求、重复发送邮件、_lastGrades 竞态
        if (!await _checkLock.WaitAsync(0))
        {
            OnStatusChanged("上一次检查尚未完成，本轮检查跳过");
            return;
        }

        try
        {
            OnStatusChanged($"[{DateTime.Now:HH:mm:ss}] 检查成绩更新...");

            // 如果 Cookie 过期，重新登录
            if (_zdbkService.IsCookieExpired())
            {
                OnStatusChanged("Cookie 已过期，重新登录...");
                var ssoCookie = await _zjuAmService.GetSsoCookieAsync(_studentId, _password);
                await _zdbkService.LoginAsync(ssoCookie);
            }

            // 获取当前成绩
            var currentGrades = await _zdbkService.GetTranscriptAsync();

            // 找出新成绩或更新的成绩
            var newGrades = FindNewOrUpdatedGrades(_lastGrades, currentGrades);

            if (newGrades.Count > 0)
            {
                OnStatusChanged($"发现 {newGrades.Count} 门课程成绩有更新！");
                
                // 触发事件
                NewGradesDetected?.Invoke(this, newGrades);

                // 发送邮件通知
                try
                {
                    await _emailService.SendGradeNotificationAsync(newGrades);
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"邮件发送失败：{ex.Message}");
                }

                // 更新保存的成绩
                _lastGrades = currentGrades;
            }
            else
            {
                OnStatusChanged("暂无成绩更新");
            }
        }
        catch (Exception ex)
        {
            OnStatusChanged($"检查成绩时出错：{ex.Message}");
        }
        finally
        {
            _checkLock.Release();
        }
    }

    /// <summary>
    /// 找出新增或更新的成绩
    /// </summary>
    private List<Grade> FindNewOrUpdatedGrades(List<Grade> oldGrades, List<Grade> newGrades)
    {
        var result = new List<Grade>();

        // 创建旧成绩的字典（以课程ID为键）
        var oldGradesDict = oldGrades.ToDictionary(g => g.CourseId ?? "", g => g);

        // 检查新成绩
        foreach (var newGrade in newGrades)
        {
            if (string.IsNullOrEmpty(newGrade.CourseId))
            {
                continue;
            }

            if (!oldGradesDict.TryGetValue(newGrade.CourseId, out var oldGrade))
            {
                // 新课程
                if (newGrade.HasScore)
                {
                    result.Add(newGrade);
                }
            }
            else
            {
                // 成绩有更新：之前没有成绩，现在有成绩了
                if (!oldGrade.HasScore && newGrade.HasScore)
                {
                    result.Add(newGrade);
                }
                // 或者成绩数值发生变化
                else if (oldGrade.Score != newGrade.Score && newGrade.HasScore)
                {
                    result.Add(newGrade);
                }
            }
        }

        return result;
    }

    private void OnStatusChanged(string message)
    {
        StatusChanged?.Invoke(this, message);
        Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
    }

    public void Dispose()
    {
        StopMonitoring();
        _zjuAmService.Dispose();
        _zdbkService.Dispose();
        _checkLock.Dispose();
    }
}
