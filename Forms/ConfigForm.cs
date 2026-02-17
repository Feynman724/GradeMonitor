using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;
using GradeMonitor.Models;
using GradeMonitor.Ui;
using GradeMonitor.Utils;

namespace GradeMonitor.Forms;

/// <summary>
/// 配置窗口 - 用于编辑配置
/// </summary>
public class ConfigForm : Form
{
    private TextBox _studentIdTextBox = null!;
    private TextBox _passwordTextBox = null!;
    private TextBox _smtpServerTextBox = null!;
    private NumericUpDown _smtpPortNumeric = null!;
    private TextBox _fromEmailTextBox = null!;
    private TextBox _fromPasswordTextBox = null!;
    private TextBox _toEmailTextBox = null!;
    private NumericUpDown _checkIntervalNumeric = null!;
    private Button _saveButton = null!;
    private Button _cancelButton = null!;

    public ConfigForm()
    {
        InitializeComponent();
        LoadConfig();
    }

    private void InitializeComponent()
    {
        UiTheme.ApplyForm(this);
        this.Text = "配置";
        this.Size = new Size(560, 520);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.DoubleBuffered = true;

        var root = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = UiTheme.Radius,
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            Padding = new Padding(18),
            Margin = new Padding(20)
        };
        Controls.Add(root);

        var title = new Label
        {
            Text = "基本配置",
            Dock = DockStyle.Top,
            Height = 28
        };
        UiTheme.ApplyLabel(title, strong: true);
        title.Font = UiTheme.FontTitle;
        root.Controls.Add(title);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 2,
            RowCount = 9,
            Padding = new Padding(0, 10, 0, 0)
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 8; i++)
        {
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        }
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        root.Controls.Add(content);

        // Row helpers
        Label MakeLabel(string text)
        {
            var l = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            UiTheme.ApplyLabel(l, muted: true);
            return l;
        }

        Control WrapInput(Control inner)
        {
            var host = new RoundedPanel
            {
                CornerRadius = UiTheme.RadiusSm,
                FillColor = UiTheme.Surface2,
                BorderColor = UiTheme.Border,
                Padding = new Padding(12, 10, 12, 10),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 6, 0, 6)
            };
            inner.Dock = DockStyle.Fill;
            host.Controls.Add(inner);
            return host;
        }

        _studentIdTextBox = new TextBox();
        UiTheme.ApplyTextBox(_studentIdTextBox);

        _passwordTextBox = new TextBox { PasswordChar = '•' };
        UiTheme.ApplyTextBox(_passwordTextBox);

        _smtpServerTextBox = new TextBox { Text = "smtp.qq.com" };
        UiTheme.ApplyTextBox(_smtpServerTextBox);

        _smtpPortNumeric = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 65535,
            Value = 587,
            BorderStyle = BorderStyle.None,
            BackColor = UiTheme.Surface2,
            ForeColor = UiTheme.Text,
            Font = UiTheme.FontBase
        };

        _fromEmailTextBox = new TextBox();
        UiTheme.ApplyTextBox(_fromEmailTextBox);

        _fromPasswordTextBox = new TextBox { PasswordChar = '•' };
        UiTheme.ApplyTextBox(_fromPasswordTextBox);

        _toEmailTextBox = new TextBox();
        UiTheme.ApplyTextBox(_toEmailTextBox);

        _checkIntervalNumeric = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 1440,
            Value = 10,
            BorderStyle = BorderStyle.None,
            BackColor = UiTheme.Surface2,
            ForeColor = UiTheme.Text,
            Font = UiTheme.FontBase
        };

        // Layout rows
        content.Controls.Add(MakeLabel("学号"), 0, 0);
        content.Controls.Add(WrapInput(_studentIdTextBox), 1, 0);
        content.Controls.Add(MakeLabel("密码"), 0, 1);
        content.Controls.Add(WrapInput(_passwordTextBox), 1, 1);

        var section = new Label { Text = "邮件通知", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        UiTheme.ApplyLabel(section, strong: true);
        section.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
        content.Controls.Add(section, 0, 2);
        content.SetColumnSpan(section, 2);

        content.Controls.Add(MakeLabel("SMTP 服务器"), 0, 3);
        content.Controls.Add(WrapInput(_smtpServerTextBox), 1, 3);
        content.Controls.Add(MakeLabel("SMTP 端口"), 0, 4);
        content.Controls.Add(WrapInput(_smtpPortNumeric), 1, 4);
        content.Controls.Add(MakeLabel("发件邮箱"), 0, 5);
        content.Controls.Add(WrapInput(_fromEmailTextBox), 1, 5);
        content.Controls.Add(MakeLabel("邮箱授权码"), 0, 6);
        content.Controls.Add(WrapInput(_fromPasswordTextBox), 1, 6);
        content.Controls.Add(MakeLabel("收件邮箱"), 0, 7);
        content.Controls.Add(WrapInput(_toEmailTextBox), 1, 7);

        var bottom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var hint = new Label
        {
            Text = "提示：QQ 邮箱请使用“授权码”，不是登录密码。",
            Dock = DockStyle.Left,
            Width = 320,
            TextAlign = ContentAlignment.MiddleLeft
        };
        UiTheme.ApplyLabel(hint, muted: true);

        _saveButton = new Button { Text = "保存", Width = 110, DialogResult = DialogResult.OK };
        UiTheme.ApplyButton(_saveButton, UiTheme.Primary, UiTheme.PrimaryHover, primary: true);
        _saveButton.Click += SaveButton_Click;

        _cancelButton = new Button { Text = "取消", Width = 110, DialogResult = DialogResult.Cancel };
        UiTheme.ApplyButton(_cancelButton, UiTheme.Surface, UiTheme.Surface2);

        var btns = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent
        };
        _saveButton.Margin = new Padding(0, 0, 10, 0);
        _cancelButton.Margin = new Padding(0);
        btns.Controls.Add(_saveButton);
        btns.Controls.Add(_cancelButton);

        bottom.Controls.Add(btns);
        bottom.Controls.Add(hint);
        content.Controls.Add(bottom, 0, 8);
        content.SetColumnSpan(bottom, 2);
    }

    private void LoadConfig()
    {
        try
        {
            if (File.Exists("appsettings.json"))
            {
                var json = File.ReadAllText("appsettings.json");
                var config = JsonSerializer.Deserialize<AppConfig>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (config != null)
                {
                    _studentIdTextBox.Text = config.StudentId;
                    _passwordTextBox.Text = config.Password;
                    _smtpServerTextBox.Text = config.Email.SmtpServer;
                    _smtpPortNumeric.Value = config.Email.SmtpPort;
                    _fromEmailTextBox.Text = config.Email.FromEmail;
                    _fromPasswordTextBox.Text = config.Email.FromPassword;
                    _toEmailTextBox.Text = config.Email.ToEmail;
                    _checkIntervalNumeric.Value = config.CheckInterval;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"加载配置失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        // 验证输入
        if (string.IsNullOrWhiteSpace(_studentIdTextBox.Text))
        {
            MessageBox.Show("请输入学号", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_passwordTextBox.Text))
        {
            MessageBox.Show("请输入密码", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_fromEmailTextBox.Text) || string.IsNullOrWhiteSpace(_toEmailTextBox.Text))
        {
            MessageBox.Show("请输入邮箱地址", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var config = new AppConfig
            {
                StudentId = _studentIdTextBox.Text.Trim(),
                Password = _passwordTextBox.Text,
                Email = new EmailConfig
                {
                    SmtpServer = _smtpServerTextBox.Text.Trim(),
                    SmtpPort = (int)_smtpPortNumeric.Value,
                    FromEmail = _fromEmailTextBox.Text.Trim(),
                    FromPassword = _fromPasswordTextBox.Text,
                    ToEmail = _toEmailTextBox.Text.Trim()
                },
                CheckInterval = (int)_checkIntervalNumeric.Value
            };

            ConfigHelper.SaveConfig(config);
            MessageBox.Show("配置已保存", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"保存配置失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            this.DialogResult = DialogResult.None;
        }
    }
}
