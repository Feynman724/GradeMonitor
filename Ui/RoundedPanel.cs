using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GradeMonitor.Ui;

/// <summary>
/// 圆角卡片容器（轻量实现）：背景 + 边框 + 可选标题。
/// </summary>
public class RoundedPanel : Panel
{
    public int CornerRadius { get; set; } = UiTheme.Radius;
    public Color BorderColor { get; set; } = UiTheme.Border;
    public Color FillColor { get; set; } = UiTheme.Surface;

    public RoundedPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        Padding = new Padding(16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = ClientRectangle;
        rect.Width -= 1;
        rect.Height -= 1;

        using var path = CreateRoundRectPath(rect, CornerRadius);
        using var brush = new SolidBrush(FillColor);
        using var pen = new Pen(BorderColor, 1);

        e.Graphics.FillPath(brush, path);
        e.Graphics.DrawPath(pen, path);

        base.OnPaint(e);
    }

    private static GraphicsPath CreateRoundRectPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        if (d <= 0)
        {
            path.AddRectangle(rect);
            path.CloseFigure();
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

