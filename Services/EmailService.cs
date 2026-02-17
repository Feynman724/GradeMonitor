using System.Net;
using System.Net.Mail;
using System.Text;

namespace GradeMonitor.Services;

/// <summary>
/// 邮件发送服务
/// </summary>
public class EmailService
{
    private readonly string _smtpServer;
    private readonly int _smtpPort;
    private readonly string _fromEmail;
    private readonly string _fromPassword;
    private readonly string _toEmail;

    public EmailService(string smtpServer, int smtpPort, string fromEmail, string fromPassword, string toEmail)
    {
        _smtpServer = smtpServer;
        _smtpPort = smtpPort;
        _fromEmail = fromEmail;
        _fromPassword = fromPassword;
        _toEmail = toEmail;
    }

    /// <summary>
    /// 发送成绩通知邮件
    /// </summary>
    public async Task SendGradeNotificationAsync(List<Models.Grade> newGrades)
    {
        if (newGrades == null || newGrades.Count == 0)
        {
            return;
        }

        using var smtpClient = new SmtpClient(_smtpServer, _smtpPort)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_fromEmail, _fromPassword)
        };

        using var mailMessage = new MailMessage(_fromEmail, _toEmail)
        {
            Subject = $"🎉 新成绩发布通知 - {newGrades.Count} 门课程",
            Body = BuildEmailBody(newGrades),
            IsBodyHtml = true
        };
        // 兼容中文/emoji 主题与正文，避免部分 SMTP 默认 ASCII 导致乱码/失败
        mailMessage.SubjectEncoding = Encoding.UTF8;
        mailMessage.BodyEncoding = Encoding.UTF8;

        try
        {
            await smtpClient.SendMailAsync(mailMessage);
            Console.WriteLine($"[{DateTime.Now}] 邮件发送成功：{newGrades.Count} 门新成绩");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{DateTime.Now}] 邮件发送失败：{ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 构建邮件正文
    /// </summary>
    private string BuildEmailBody(List<Models.Grade> grades)
    {
        var html = new StringBuilder();
        html.AppendLine("<html><body>");
        html.AppendLine("<h2>🎓 新成绩发布通知</h2>");
        html.AppendLine($"<p>检测到 <strong>{grades.Count}</strong> 门课程成绩已更新：</p>");
        html.AppendLine("<table border='1' cellpadding='5' cellspacing='0' style='border-collapse: collapse;'>");
        html.AppendLine("<tr style='background-color: #f0f0f0;'>");
        html.AppendLine("<th>课程名</th><th>成绩</th><th>学分</th>");
        html.AppendLine("</tr>");

        foreach (var grade in grades)
        {
            html.AppendLine("<tr>");
            html.AppendLine($"<td>{grade.CourseName}</td>");
            html.AppendLine($"<td><strong>{grade.Score ?? "未出成绩"}</strong></td>");
            html.AppendLine($"<td>{grade.Credit}</td>");
            html.AppendLine("</tr>");
        }

        html.AppendLine("</table>");
        html.AppendLine($"<p><small>通知时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}</small></p>");
        html.AppendLine("</body></html>");

        return html.ToString();
    }
}
