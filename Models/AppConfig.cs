namespace GradeMonitor.Models;

/// <summary>
/// 应用程序配置模型
/// </summary>
public class AppConfig
{
    public string StudentId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public EmailConfig Email { get; set; } = new();
    public int CheckInterval { get; set; } = 10;  // 检查间隔（分钟）
}

public class EmailConfig
{
    public string SmtpServer { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string FromEmail { get; set; } = string.Empty;
    public string FromPassword { get; set; } = string.Empty;
    public string ToEmail { get; set; } = string.Empty;
}
