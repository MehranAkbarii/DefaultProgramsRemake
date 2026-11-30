namespace DefaultPrograms.UI;

/// <summary>Colours, fonts, sizes and the shared building blocks of the classic (Windows 7 / 8.1) Default Programs pages.</summary>
internal static class ClassicStyle {
    public static readonly Color Heading = Color.FromArgb(30, 57, 135);
    public static readonly Color Subtle = Color.FromArgb(76, 76, 76);
    public static readonly Color FooterBack = Color.FromArgb(240, 240, 240);
    public static readonly Color FooterBorder = Color.FromArgb(223, 223, 223);

    private static readonly float DpiScale = ReadDpiScale();

    private static float ReadDpiScale() {
        try {
            using Graphics screen = Graphics.FromHwnd(IntPtr.Zero);
            return screen.DpiX / 96F;
        } catch (Exception) {
            return 1F;
        }
    }

    /// <summary>
    /// Converts a size in pixels at 96 DPI to the current DPI. The forms do not use WinForms auto scaling, because
    /// it multiplies sizes that were already measured from text; every fixed size goes through here instead.
    /// </summary>
    public static int Scale(int pixelsAt96Dpi) => (int)Math.Round(pixelsAt96Dpi * DpiScale);

    public static Padding Scale(int left, int top, int right, int bottom) =>
        new(Scale(left), Scale(top), Scale(right), Scale(bottom));

    public static Font BaseFont() => new("Segoe UI", 9F);
    public static Font TitleFont() => new("Segoe UI", 12F);
    public static Font ProgramNameFont() => new("Segoe UI", 11F, FontStyle.Bold);

    // standard Windows push button: 75 x 23
    public static int ButtonWidth => Scale(75);
    public static int ButtonHeight => Scale(23);

    /// <summary>Window setup shared by every page: font, white page, no auto scaling and the application icon from the resources.</summary>
    public static void ApplyWindow(Form form) {
        form.AutoScaleMode = AutoScaleMode.None;
        form.Font = BaseFont();
        form.BackColor = Color.White;
        form.ShowIcon = true;
        try {
            form.Icon = DefaultPrograms.Properties.Resources._24;
        } catch (Exception) {
            // the default window icon is fine
        }
    }

    /// <summary>
    /// White page header: a blue title with an explanation under it. It is as tall as its text needs,
    /// so the text is never cut off whatever the DPI or the window width.
    /// </summary>
    public static Control CreateHeader(string title, string subtitle) {
        var titleLabel = new Label {
            Text = title,
            Font = TitleFont(),
            ForeColor = Heading,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, Scale(6)),
        };
        var subtitleLabel = new Label {
            Text = subtitle,
            ForeColor = Subtle,
            AutoSize = true,
            Margin = Padding.Empty,
        };

        var header = new TableLayoutPanel {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            Padding = Scale(24, 18, 24, 12),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.Controls.Add(titleLabel, 0, 0);
        header.Controls.Add(subtitleLabel, 0, 1);

        // the explanation wraps at the width of the window
        header.SizeChanged += (_, _) =>
            subtitleLabel.MaximumSize = new Size(Math.Max(Scale(100), header.ClientSize.Width - header.Padding.Horizontal), 0);
        return header;
    }

    /// <summary>
    /// Grey bar at the bottom with a thin line on top; buttons are added right to left, as in the Control Panel
    /// (the one added first is the rightmost). Its height fits a standard button plus the margins, so no button is clipped.
    /// </summary>
    public static (Panel Bar, FlowLayoutPanel Buttons) CreateFooter() {
        var buttons = new FlowLayoutPanel {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        var bar = new Panel {
            Dock = DockStyle.Bottom,
            Height = ButtonHeight + Scale(30),
            BackColor = FooterBack,
            Padding = Scale(16, 14, 16, 14),
        };
        bar.Controls.Add(buttons);
        bar.Paint += (_, e) => {
            using var pen = new Pen(FooterBorder);
            e.Graphics.DrawLine(pen, 0, 0, bar.Width, 0);
        };
        return (bar, buttons);
    }

    /// <summary>A standard push button (75 x 23); pass a width for the wide ones.</summary>
    public static Button CreateButton(string text, int? width = null) => new() {
        Text = text,
        Width = width ?? ButtonWidth,
        Height = ButtonHeight,
        FlatStyle = FlatStyle.System,
        UseVisualStyleBackColor = true,
        Margin = new Padding(Scale(8), 0, 0, 0),
    };

    /// <summary>Gives the buttons one common width, wide enough for the longest text.</summary>
    public static void MatchWidths(int minimumWidth, params Button[] buttons) {
        int width = minimumWidth;
        using Font font = BaseFont();
        foreach (Button button in buttons) {
            Size text = TextRenderer.MeasureText(button.Text, font);
            width = Math.Max(width, text.Width + Scale(28));
        }
        foreach (Button button in buttons)
            button.Width = width;
    }
}
