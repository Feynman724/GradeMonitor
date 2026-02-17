using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GradeMonitor.Models;
using GradeMonitor.Services;
using GradeMonitor.Ui;
using GradeMonitor.Utils;

namespace GradeMonitor.Forms;

/// <summary>
/// 主窗口 - 提供图形化界面
/// </summary>
public class MainForm : Form
{
    private GradeMonitorService? _monitorService;
    private NotifyIcon? _notifyIcon;
    private ContextMenuStrip? _contextMenu;
    private Label _statusLabel = null!;
    private Label _lastCheckLabel = null!;
    private Label _gradeCountLabel = null!;
    private TextBox _logTextBox = null!;
    private Button _startButton = null!;
    private Button _stopButton = null!;
    private Button _configButton = null!;
    private Button _aboutButton = null!;
    private RoundedPanel _statusCard = null!;
    private RoundedPanel _logCard = null!;
    private TableLayoutPanel _rootLayout = null!;

    public MainForm()
    {
        InitializeComponent();
        InitializeNotifyIcon();
        LoadConfig();
    }

    private void InitializeComponent()
    {
        UiTheme.ApplyForm(this);
        this.Text = "浙大成绩监控";
        this.Size = new Size(920, 640);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.MinimizeBox = true;
        this.DoubleBuffered = true;
        this.FormClosing += MainForm_FormClosing;

        _rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 20, 24, 20),
            BackColor = UiTheme.Bg,
            ColumnCount = 1,
            RowCount = 3
        };
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        Controls.Add(_rootLayout);

        BuildStatusCard();
        BuildLogCard();
        BuildButtonBar();
    }

    private void BuildStatusCard()
    {
        _statusCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = UiTheme.Radius,
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            Margin = new Padding(0, 0, 0, 14)
        };

        var header = new Label
        {
            Text = "成绩监控",
            Dock = DockStyle.Top,
            Height = 28
        };
        UiTheme.ApplyLabel(header, strong: true);
        header.Font = UiTheme.FontTitle;

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            ColumnCount = 3,
            RowCount = 2,
            Padding = new Padding(0, 6, 0, 0)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

        _statusLabel = new Label { Text = "状态：未启动", Dock = DockStyle.Fill };
        UiTheme.ApplyLabel(_statusLabel, strong: true);

        _lastCheckLabel = new Label { Text = "最后检查：-", Dock = DockStyle.Fill };
        UiTheme.ApplyLabel(_lastCheckLabel, muted: true);

        _gradeCountLabel = new Label { Text = "已监控课程数：0", Dock = DockStyle.Fill };
        UiTheme.ApplyLabel(_gradeCountLabel, muted: true);

        var hint = new Label
        {
            Text = "提示：最小化将进入系统托盘；新成绩会弹窗并发送邮件。",
            Dock = DockStyle.Fill
        };
        UiTheme.ApplyLabel(hint, muted: true);

        grid.Controls.Add(_statusLabel, 0, 0);
        grid.Controls.Add(_lastCheckLabel, 1, 0);
        grid.Controls.Add(_gradeCountLabel, 2, 0);
        grid.Controls.Add(hint, 0, 1);
        grid.SetColumnSpan(hint, 3);

        _statusCard.Controls.Add(grid);
        _statusCard.Controls.Add(header);

        _rootLayout.Controls.Add(_statusCard, 0, 0);
    }

    private void BuildLogCard()
    {
        _logCard = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = UiTheme.Radius,
            FillColor = UiTheme.Surface,
            BorderColor = UiTheme.Border,
            Margin = new Padding(0, 0, 0, 14)
        };

        var titleRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = 34,
            BackColor = Color.Transparent
        };

        var title = new Label
        {
            Text = "运行日志",
            Dock = DockStyle.Left,
            Width = 200
        };
        UiTheme.ApplyLabel(title, strong: true);

        var clearBtn = new Button
        {
            Text = "清空",
            Dock = DockStyle.Right,
            Width = 84
        };
        UiTheme.ApplyButton(clearBtn, UiTheme.Surface2, UiTheme.Border);
        clearBtn.Click += (_, _) => _logTextBox.Clear();

        titleRow.Controls.Add(clearBtn);
        titleRow.Controls.Add(title);

        var logHost = new RoundedPanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = UiTheme.RadiusSm,
            FillColor = UiTheme.Surface2,
            BorderColor = UiTheme.Border,
            Padding = new Padding(12),
            Margin = new Padding(0, 8, 0, 0)
        };

        _logTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = false
        };
        UiTheme.ApplyTextBox(_logTextBox, mono: true);

        logHost.Controls.Add(_logTextBox);

        _logCard.Controls.Add(logHost);
        _logCard.Controls.Add(titleRow);

        _rootLayout.Controls.Add(_logCard, 0, 1);
    }

    private void BuildButtonBar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        _startButton = new Button { Text = "开始监控", Width = 140, Height = 38 };
        UiTheme.ApplyButton(_startButton, UiTheme.Primary, UiTheme.PrimaryHover, primary: true);
        _startButton.Click += StartButton_Click;

        _stopButton = new Button { Text = "停止监控", Width = 140, Height = 38, Enabled = false };
        UiTheme.ApplyButton(_stopButton, UiTheme.Danger, UiTheme.DangerHover);
        _stopButton.Click += StopButton_Click;

        _configButton = new Button { Text = "配置", Width = 120, Height = 38 };
        UiTheme.ApplyButton(_configButton, UiTheme.Surface, UiTheme.Surface2);
        _configButton.Click += ConfigButton_Click;

        _aboutButton = new Button { Text = "关于", Width = 120, Height = 38 };
        UiTheme.ApplyButton(_aboutButton, UiTheme.Surface, UiTheme.Surface2);
        _aboutButton.Click += AboutButton_Click;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent
        };
        flow.Controls.Add(_startButton);
        flow.Controls.Add(_stopButton);
        flow.Controls.Add(_configButton);
        flow.Controls.Add(_aboutButton);

        // spacing
        flow.Padding = new Padding(0);
        flow.Margin = new Padding(0);
        foreach (Control c in flow.Controls)
        {
            c.Margin = new Padding(0, 0, 12, 0);
        }

        bar.Controls.Add(flow);
        _rootLayout.Controls.Add(bar, 0, 2);
    }

    private void InitializeNotifyIcon()
    {
        // 创建系统托盘图标
        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,  // 可以使用自定义图标
            Text = "浙大成绩监控",
            Visible = true
        };

        // 创建右键菜单
        _contextMenu = new ContextMenuStrip();
        _contextMenu.RenderMode = ToolStripRenderMode.System;
        _contextMenu.Items.Add("显示窗口", null, (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; });
        _contextMenu.Items.Add("开始监控", null, (s, e) => StartButton_Click(s, e));
        _contextMenu.Items.Add("停止监控", null, (s, e) => StopButton_Click(s, e));
        _contextMenu.Items.Add("-");
        _contextMenu.Items.Add("退出", null, (s, e) => Application.Exit());

        _notifyIcon.ContextMenuStrip = _contextMenu;
        _notifyIcon.DoubleClick += (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; };

        // 窗口最小化到托盘
        this.Resize += (s, e) =>
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                _notifyIcon.ShowBalloonTip(2000, "成绩监控", "已最小化到系统托盘（仍在后台运行）", ToolTipIcon.Info);
            }
        };
    }

    private async void LoadConfig()
    {
        try
        {
            var config = ConfigHelper.LoadConfig();
            InitializeServices(config);
            await InitializeMonitorAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"加载配置失败：{ex.Message}\n\n请检查 appsettings.json 文件。", 
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AddLog($"错误：{ex.Message}");
        }
    }

    private void InitializeServices(AppConfig config)
    {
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
    }

    private async Task InitializeMonitorAsync()
    {
        if (_monitorService == null) return;

        try
        {
            _startButton.Enabled = false;
            UpdateStatus("正在初始化...", UiTheme.Warning);

            await _monitorService.InitializeAsync();

            UpdateStatus("就绪", UiTheme.Success);
            _startButton.Enabled = true;
            AddLog("初始化完成，可以开始监控");
        }
        catch (Exception ex)
        {
            UpdateStatus("初始化失败", UiTheme.Danger);
            AddLog($"初始化失败：{ex.Message}");
            MessageBox.Show($"初始化失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _startButton.Enabled = true;
        }
    }

    private async void StartButton_Click(object? sender, EventArgs e)
    {
        if (_monitorService == null) return;

        try
        {
            _monitorService.StartMonitoring();
            _startButton.Enabled = false;
            _stopButton.Enabled = true;
            UpdateStatus("监控中...", UiTheme.Success);
            AddLog("监控已启动");
            _notifyIcon?.ShowBalloonTip(2000, "成绩监控", "监控已启动", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            AddLog($"启动失败：{ex.Message}");
            MessageBox.Show($"启动失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StopButton_Click(object? sender, EventArgs e)
    {
        if (_monitorService == null) return;

        _monitorService.StopMonitoring();
        _startButton.Enabled = true;
        _stopButton.Enabled = false;
        UpdateStatus("已停止", UiTheme.Muted);
        AddLog("监控已停止");
        _notifyIcon?.ShowBalloonTip(2000, "成绩监控", "监控已停止", ToolTipIcon.Info);
    }

    private void ConfigButton_Click(object? sender, EventArgs e)
    {
        var configForm = new ConfigForm();
        if (configForm.ShowDialog() == DialogResult.OK)
        {
            // 重新加载配置
            LoadConfig();
        }
    }

    private void AboutButton_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            "浙大成绩监控软件 v1.0\n\n" +
            "功能：\n" +
            "- 自动监控成绩更新\n" +
            "- 邮件通知新成绩\n" +
            "- 系统托盘运行\n\n" +
            "基于 Celechron 项目开发",
            "关于",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information
        );
    }

    private void MonitorService_StatusChanged(object? sender, string message)
    {
        if (InvokeRequired)
        {
            Invoke(new Action(() => MonitorService_StatusChanged(sender, message)));
            return;
        }

        AddLog(message);
        _lastCheckLabel.Text = $"最后检查：{DateTime.Now:yyyy-MM-dd HH:mm:ss}";
    }

    private void MonitorService_NewGradesDetected(object? sender, List<Grade> grades)
    {
        if (InvokeRequired)
        {
            Invoke(new Action(() => MonitorService_NewGradesDetected(sender, grades)));
            return;
        }

        var message = $"发现 {grades.Count} 门课程成绩更新！\n\n";
        foreach (var grade in grades)
        {
            message += $"{grade.CourseName}: {grade.Score ?? "未出成绩"}\n";
        }

        // 这里拿不到“总课程数”（需要监控服务暴露），轻度版本先仅刷新“最后检查时间”和日志。
        AddLog($"🎉 发现新成绩：{grades.Count} 门");
        _notifyIcon?.ShowBalloonTip(5000, "新成绩通知", message, ToolTipIcon.Info);

        // 显示通知对话框
        var result = MessageBox.Show(
            message + "\n邮件已发送！",
            "新成绩通知",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information
        );
    }

    private void UpdateStatus(string status, Color color)
    {
        _statusLabel.Text = $"状态：{status}";
        _statusLabel.ForeColor = color;
    }

    private void AddLog(string message)
    {
        if (InvokeRequired)
        {
            Invoke(new Action(() => AddLog(message)));
            return;
        }

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        _logTextBox.AppendText($"[{timestamp}] {message}\r\n");
        _logTextBox.SelectionStart = _logTextBox.Text.Length;
        _logTextBox.ScrollToCaret();
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            this.Hide();
            _notifyIcon?.ShowBalloonTip(2000, "成绩监控", "程序已最小化到系统托盘", ToolTipIcon.Info);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _monitorService?.Dispose();
            _notifyIcon?.Dispose();
            _contextMenu?.Dispose();
        }
        base.Dispose(disposing);
    }
}
