using DefaultPrograms.Core;
using DefaultPrograms.Presentation;

namespace DefaultPrograms.UI;

/// <summary>The "Set Default Programs" page: programs on the left, what to do with the selected one on the right.</summary>
public sealed class MainForm : Form, IMainView {
    private readonly ListView programsList = new();
    private readonly FlowLayoutPanel programPanel = new();
    private readonly Label nameLabel = new();
    private readonly Label descriptionLabel = new();
    private readonly Label statusLabel = new();
    private readonly CommandLinkButton setDefaultButton = new() {
        Text = "Set this program as default",
        Note = "Use the selected program to open all file types and protocols it can open by default.",
    };
    private readonly CommandLinkButton chooseButton = new() {
        Text = "Choose defaults for this program",
        Note = "Choose which file types and protocols the selected program opens by default.",
    };
    private readonly Label busyLabel = new();
    private readonly ProgressBar busyBar = new();

    private ProgramPanel? shown;

    public event EventHandler? Ready;
    public event EventHandler<AppEntry>? AppSelected;
    public event EventHandler? SetAsDefaultRequested;
    public event EventHandler? ChooseDefaultsRequested;

    public MainForm() {
        ClassicStyle.ApplyWindow(this);
        Text = "Set Default Programs";
        ClientSize = new Size(ClassicStyle.Scale(760), ClassicStyle.Scale(500));
        MinimumSize = new Size(ClassicStyle.Scale(660), ClassicStyle.Scale(440));
        StartPosition = FormStartPosition.CenterScreen;

        var okButton = ClassicStyle.CreateButton("OK");
        okButton.Click += (_, _) => Close();
        AcceptButton = okButton;
        (Panel footer, FlowLayoutPanel footerButtons) = ClassicStyle.CreateFooter();
        footerButtons.Controls.Add(okButton);

        // docking order: the Fill control first, then the bars, so the bars are laid out before it
        Controls.Add(BuildContent());
        Controls.Add(footer);
        Controls.Add(ClassicStyle.CreateHeader(
            "Set your default programs",
            "Choose the programs that Windows uses by default. Select a program, then choose to use it as the default " +
            "for all the file types and protocols it can open, or select which defaults to set for it."));

        ClearProgram();
    }

    protected override void OnLoad(EventArgs e) {
        base.OnLoad(e);
        Ready?.Invoke(this, EventArgs.Empty);
    }

    // ---------------------------------------------------------------- layout

    private Control BuildContent() {
        var content = new TableLayoutPanel {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = ClassicStyle.Scale(24, 4, 24, 16),
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ClassicStyle.Scale(270)));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(BuildProgramsColumn(), 0, 0);
        content.Controls.Add(BuildProgramPanel(), 1, 0);
        return content;
    }

    private Control BuildProgramsColumn() {
        var heading = new Label {
            Text = "Programs:",
            Dock = DockStyle.Top,
            Height = ClassicStyle.Scale(24),
            TextAlign = ContentAlignment.MiddleLeft,
        };

        programsList.Dock = DockStyle.Fill;
        programsList.View = View.Details;
        programsList.HeaderStyle = ColumnHeaderStyle.None;
        programsList.FullRowSelect = true;
        programsList.HideSelection = false;
        programsList.MultiSelect = false;
        programsList.Sorting = SortOrder.Ascending;
        programsList.BorderStyle = BorderStyle.FixedSingle;
        programsList.Columns.Add(string.Empty, ClassicStyle.Scale(240));
        programsList.Resize += (_, _) => programsList.Columns[0].Width = Math.Max(ClassicStyle.Scale(120), programsList.ClientSize.Width - 4);
        programsList.SelectedIndexChanged += OnProgramSelected;

        var column = new Panel { Dock = DockStyle.Fill, Padding = ClassicStyle.Scale(0, 0, 16, 0) };
        column.Controls.Add(programsList);
        column.Controls.Add(heading);
        return column;
    }

    private Control BuildProgramPanel() {
        programPanel.Dock = DockStyle.Fill;
        programPanel.FlowDirection = FlowDirection.TopDown;
        programPanel.WrapContents = false;
        programPanel.AutoScroll = false;
        programPanel.Padding = ClassicStyle.Scale(8, 24, 0, 0);

        nameLabel.Font = ClassicStyle.ProgramNameFont();
        nameLabel.ForeColor = ClassicStyle.Heading;
        nameLabel.AutoSize = true;

        descriptionLabel.AutoSize = true;
        descriptionLabel.ForeColor = ClassicStyle.Subtle;

        statusLabel.AutoSize = true;

        setDefaultButton.Click += (_, _) => SetAsDefaultRequested?.Invoke(this, EventArgs.Empty);
        chooseButton.Click += (_, _) => ChooseDefaultsRequested?.Invoke(this, EventArgs.Empty);
        FitActions(ClassicStyle.Scale(420));

        busyLabel.AutoSize = true;
        busyLabel.ForeColor = ClassicStyle.Subtle;
        busyBar.Style = ProgressBarStyle.Marquee;
        busyBar.MarqueeAnimationSpeed = 30;
        busyBar.Height = ClassicStyle.Scale(14);
        busyBar.Width = ClassicStyle.Scale(420);

        foreach (Control control in new Control[] { nameLabel, descriptionLabel, statusLabel, setDefaultButton, chooseButton, busyLabel, busyBar }) {
            control.Margin = new Padding(0, 0, 0, ClassicStyle.Scale(10));
            programPanel.Controls.Add(control);
        }
        setDefaultButton.Margin = new Padding(0, ClassicStyle.Scale(14), 0, ClassicStyle.Scale(4));
        chooseButton.Margin = new Padding(0, 0, 0, ClassicStyle.Scale(10));

        // long names and descriptions wrap at the width of the panel
        programPanel.SizeChanged += (_, _) => {
            int width = Math.Max(ClassicStyle.Scale(160), programPanel.ClientSize.Width - programPanel.Padding.Horizontal - ClassicStyle.Scale(8));
            nameLabel.MaximumSize = new Size(width, 0);
            descriptionLabel.MaximumSize = new Size(width, 0);
            statusLabel.MaximumSize = new Size(width, 0);
            busyLabel.MaximumSize = new Size(width, 0);
            FitActions(Math.Min(ClassicStyle.Scale(460), width));
        };
        return programPanel;
    }

    /// <summary>The two action buttons share one width and each is as tall as its wrapped text needs.</summary>
    private void FitActions(int width) {
        setDefaultButton.FitWidth(width);
        chooseButton.FitWidth(width);
        busyBar.Width = width;
    }

    // ---------------------------------------------------------------- IMainView

    public void AddApps(IReadOnlyList<AppEntry> apps) {
        if (IsDisposed)
            return;

        programsList.BeginUpdate();
        try {
            foreach (AppEntry app in apps)
                programsList.Items.Add(new ListViewItem(app.DisplayName) { Tag = app });
        } finally {
            programsList.EndUpdate();
        }
    }

    public void ShowProgram(ProgramPanel panel) {
        if (IsDisposed)
            return;

        shown = panel;
        nameLabel.Text = panel.Name;
        descriptionLabel.Text = panel.Description;
        descriptionLabel.Visible = !string.IsNullOrWhiteSpace(panel.Description);
        statusLabel.Text = panel.Status;
        ApplyBusy(null);
        programPanel.Visible = true;
    }

    public void ClearProgram() {
        if (IsDisposed)
            return;

        shown = null;
        ApplyBusy(null);
        programPanel.Visible = false;
    }

    public void SetBusy(string message) {
        if (IsDisposed)
            return;

        programPanel.Visible = true;
        ApplyBusy(message);
    }

    public void ShowError(string message) {
        if (IsDisposed)
            return;

        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ApplyBusy(string? message) {
        bool busy = message != null;
        busyLabel.Text = message ?? string.Empty;
        busyLabel.Visible = busy;
        busyBar.Visible = busy;
        setDefaultButton.Enabled = !busy && shown?.CanSetAsDefault == true;
        chooseButton.Enabled = !busy && shown?.CanChooseDefaults == true;
        statusLabel.Visible = !busy;
    }

    // ---------------------------------------------------------------- user input

    private void OnProgramSelected(object? sender, EventArgs e) {
        if (programsList.SelectedItems.Count > 0 && programsList.SelectedItems[0].Tag is AppEntry app)
            AppSelected?.Invoke(this, app);
    }
}
