using System.Drawing;
using System.Windows.Forms;

namespace GradeMonitor.Ui;

/// <summary>
/// 轻量现代化主题：统一配色、字体、间距、按钮风格。
/// </summary>
public static class UiTheme
{
    // Colors (dark)
    public static readonly Color Bg = ColorTranslator.FromHtml("#121212");
    public static readonly Color Surface = ColorTranslator.FromHtml("#1E1E1E");
    public static readonly Color Surface2 = ColorTranslator.FromHtml("#161616");
    public static readonly Color Border = ColorTranslator.FromHtml("#2A2A2A");
    public static readonly Color Text = ColorTranslator.FromHtml("#E6E6E6");
    public static readonly Color Muted = ColorTranslator.FromHtml("#A0A0A0");
    public static readonly Color Primary = ColorTranslator.FromHtml("#3B82F6");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#4B90F7");
    public static readonly Color Danger = ColorTranslator.FromHtml("#EF4444");
    public static readonly Color DangerHover = ColorTranslator.FromHtml("#F25A5A");
    public static readonly Color Success = ColorTranslator.FromHtml("#10B981");
    public static readonly Color Warning = ColorTranslator.FromHtml("#F59E0B");

    // Typography
    public static readonly Font FontBase = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontTitle = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
    public static readonly Font FontLabelStrong = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
    public static readonly Font FontMono = new Font("Consolas", 9.5f, FontStyle.Regular);

    public const int Radius = 12;
    public const int RadiusSm = 10;

    public static void ApplyForm(Form form)
    {
        form.BackColor = Bg;
        form.ForeColor = Text;
        form.Font = FontBase;
    }

    public static void ApplyLabel(Label label, bool strong = false, bool muted = false)
    {
        label.BackColor = Color.Transparent;
        label.ForeColor = muted ? Muted : Text;
        label.Font = strong ? FontLabelStrong : FontBase;
    }

    public static void ApplyTextBox(TextBox tb, bool mono = false)
    {
        tb.BorderStyle = BorderStyle.None;
        tb.BackColor = Surface2;
        tb.ForeColor = Text;
        tb.Font = mono ? FontMono : FontBase;
    }

    public static void ApplyButton(Button btn, Color bg, Color hover, bool primary = false)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = Border;
        btn.BackColor = bg;
        btn.ForeColor = Text;
        btn.Font = new Font("Microsoft YaHei UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular);
        btn.Height = 38;

        btn.MouseEnter += (_, _) =>
        {
            if (btn.Enabled) btn.BackColor = hover;
        };
        btn.MouseLeave += (_, _) =>
        {
            if (btn.Enabled) btn.BackColor = bg;
        };

        btn.EnabledChanged += (_, _) =>
        {
            btn.BackColor = btn.Enabled ? bg : ColorTranslator.FromHtml("#2B2B2B");
            btn.ForeColor = btn.Enabled ? Text : Muted;
        };
    }
}

