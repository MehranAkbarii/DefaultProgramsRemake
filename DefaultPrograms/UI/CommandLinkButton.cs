using System.Drawing.Drawing2D;

namespace DefaultPrograms.UI;

/// <summary>
/// The big action button of the Windows 7 Control Panel pages: a green arrow, a blue title and a blue explanation under it.
/// Light blue frame while the mouse is over it, darker while pressed. It is a real Button, so click, Enter, Space,
/// Tab and Enabled work as usual; only the painting is its own.
/// </summary>
internal sealed class CommandLinkButton : Button {
    private const TextFormatFlags TextFlags =
        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private static readonly Color TitleColor = Color.FromArgb(0, 51, 153);
    private static readonly Color NoteColor = Color.FromArgb(0, 84, 196);
    private static readonly Color DisabledColor = Color.FromArgb(160, 160, 160);
    private static readonly Color ArrowColor = Color.FromArgb(44, 160, 44);

    private readonly Font titleFont = new("Segoe UI", 10F);
    private readonly Font noteFont = new("Segoe UI", 9F);
    private bool hot;
    private bool pressed;
    private string note = string.Empty;

    public CommandLinkButton() {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Standard;
        BackColor = Color.White;
        TextAlign = ContentAlignment.TopLeft;
        Cursor = Cursors.Default;
    }

    /// <summary>The explanation under the title.</summary>
    public string Note {
        get => note;
        set {
            note = value;
            Invalidate();
        }
    }

    private int Pad => ClassicStyle.Scale(10);
    private int ArrowSize => ClassicStyle.Scale(16);
    private int TextLeft => Pad + ArrowSize + ClassicStyle.Scale(8);

    /// <summary>Sets the width and the height that the title and the wrapped explanation need at that width.</summary>
    public void FitWidth(int width) {
        int textWidth = Math.Max(ClassicStyle.Scale(80), width - TextLeft - Pad);
        var bounds = new Size(textWidth, 0);
        int titleHeight = TextRenderer.MeasureText(Text, titleFont, bounds, TextFlags).Height;
        int noteHeight = string.IsNullOrEmpty(note) ? 0 : TextRenderer.MeasureText(note, noteFont, bounds, TextFlags).Height;
        Size = new Size(width, Pad * 2 + titleHeight + (noteHeight > 0 ? ClassicStyle.Scale(2) + noteHeight : 0));
    }

    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        bool active = Enabled && (hot || pressed);
        bool focused = Enabled && Focused && ShowFocusCues;
        if (active || focused)
            DrawFrame(g, pressed && hot);

        int textWidth = Math.Max(1, Width - TextLeft - Pad);
        int titleHeight = TextRenderer.MeasureText(Text, titleFont, new Size(textWidth, 0), TextFlags).Height;

        DrawArrow(g, new Rectangle(Pad, Pad + (titleHeight - ArrowSize) / 2, ArrowSize, ArrowSize));

        Color title = Enabled ? TitleColor : DisabledColor;
        Color noteColor = Enabled ? NoteColor : DisabledColor;
        TextRenderer.DrawText(g, Text, titleFont, new Rectangle(TextLeft, Pad, textWidth, titleHeight), title, TextFlags);
        if (!string.IsNullOrEmpty(note)) {
            int top = Pad + titleHeight + ClassicStyle.Scale(2);
            TextRenderer.DrawText(g, note, noteFont, new Rectangle(TextLeft, top, textWidth, Math.Max(1, Height - top - Pad / 2)), noteColor, TextFlags);
        }
    }

    private void DrawFrame(Graphics g, bool isPressed) {
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        Color top = isPressed ? Color.FromArgb(222, 235, 250) : hot || pressed ? Color.FromArgb(252, 253, 255) : Color.FromArgb(250, 252, 254);
        Color bottom = isPressed ? Color.FromArgb(196, 219, 245) : hot || pressed ? Color.FromArgb(228, 239, 251) : Color.FromArgb(238, 245, 252);
        Color border = isPressed ? Color.FromArgb(125, 162, 206) : hot || pressed ? Color.FromArgb(167, 197, 232) : Color.FromArgb(199, 217, 238);

        using GraphicsPath path = RoundedRectangle(rect, ClassicStyle.Scale(3));
        using var fill = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical);
        using var pen = new Pen(border);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }

    private void DrawArrow(Graphics g, Rectangle box) {
        float x = box.Left;
        float y = box.Top;
        float w = box.Width;
        float h = box.Height;
        // shaft and head of a right pointing arrow
        PointF[] arrow = {
            new(x, y + h * 0.36F),
            new(x + w * 0.52F, y + h * 0.36F),
            new(x + w * 0.52F, y + h * 0.10F),
            new(x + w, y + h * 0.5F),
            new(x + w * 0.52F, y + h * 0.90F),
            new(x + w * 0.52F, y + h * 0.64F),
            new(x, y + h * 0.64F),
        };
        using var brush = new SolidBrush(Enabled ? ArrowColor : Color.FromArgb(190, 190, 190));
        g.FillPolygon(brush, arrow);
    }

    private static GraphicsPath RoundedRectangle(Rectangle rect, int radius) {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnMouseEnter(EventArgs e) {
        hot = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e) {
        hot = false;
        pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent) {
        if (mevent.Button == MouseButtons.Left) {
            pressed = true;
            Invalidate();
        }
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent) {
        pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnGotFocus(EventArgs e) {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e) {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnEnabledChanged(EventArgs e) {
        hot = false;
        pressed = false;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnTextChanged(EventArgs e) {
        Invalidate();
        base.OnTextChanged(e);
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            titleFont.Dispose();
            noteFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
