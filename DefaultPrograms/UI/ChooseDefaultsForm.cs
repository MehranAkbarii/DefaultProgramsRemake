using DefaultPrograms.Core;
using DefaultPrograms.Presentation;

namespace DefaultPrograms.UI;

/// <summary>The "Set Program Associations" page: a checked list of the file types and protocols a program can open.</summary>
public sealed class ChooseDefaultsForm : Form, IChooseDefaultsView {
    private readonly ListView list = new();
    private readonly CheckBox selectAll = new();
    private readonly Label statusLabel = new();
    private readonly Button saveButton = ClassicStyle.CreateButton("Save");
    private readonly Button cancelButton = ClassicStyle.CreateButton("Cancel");

    private bool updatingChecks;

    public event EventHandler? Ready;
    public event EventHandler<DefaultsSelection>? SaveRequested;

    public ChooseDefaultsForm(AppEntry app) {
        ClassicStyle.ApplyWindow(this);
        Text = "Set Program Associations";
        ClientSize = new Size(ClassicStyle.Scale(780), ClassicStyle.Scale(560));
        MinimumSize = new Size(ClassicStyle.Scale(640), ClassicStyle.Scale(420));
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;

        ConfigureList();

        selectAll.Text = "Select All";
        selectAll.AutoSize = true;
        selectAll.Dock = DockStyle.Left;
        selectAll.CheckedChanged += OnSelectAllChanged;
        // above the list, as in the Control Panel
        var selectAllRow = new Panel {
            Dock = DockStyle.Top,
            Height = ClassicStyle.Scale(34),
            Padding = ClassicStyle.Scale(24, 6, 24, 6),
        };
        selectAllRow.Controls.Add(selectAll);

        statusLabel.AutoSize = false;
        statusLabel.Dock = DockStyle.Left;
        statusLabel.Width = ClassicStyle.Scale(380);
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.ForeColor = ClassicStyle.Subtle;

        saveButton.Click += (_, _) => SaveRequested?.Invoke(this, CurrentSelection());
        cancelButton.DialogResult = DialogResult.Cancel;
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        (Panel footer, FlowLayoutPanel footerButtons) = ClassicStyle.CreateFooter();
        footerButtons.Controls.Add(cancelButton);
        footerButtons.Controls.Add(saveButton);
        footer.Controls.Add(statusLabel); // added after the buttons panel (Fill), so it is docked first

        // docking order: the Fill control first, then the bars from the inside out, so the bars are laid out before it
        Controls.Add(WrapList());
        Controls.Add(selectAllRow);
        Controls.Add(BuildProgramInfo(app));
        Controls.Add(footer);
        Controls.Add(ClassicStyle.CreateHeader(
            "Set associations for a program",
            "Select the extensions you want this program to open by default, and then click Save."));
    }

    /// <summary>The program that is being set up, under the page title: just its name, bold and blue as on the first page.</summary>
    private static Control BuildProgramInfo(AppEntry app) {
        // no program icon is available, so the name carries the block
        var name = new Label {
            Text = app.DisplayName,
            Font = ClassicStyle.ProgramNameFont(),
            ForeColor = ClassicStyle.Heading,
            AutoSize = true,
            Dock = DockStyle.Top, // docked, so the panel's padding is kept around it
            Margin = Padding.Empty,
        };

        var info = new Panel {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = ClassicStyle.Scale(24, 6, 24, 10),
        };
        info.Controls.Add(name);
        info.SizeChanged += (_, _) =>
            name.MaximumSize = new Size(Math.Max(ClassicStyle.Scale(100), info.ClientSize.Width - info.Padding.Horizontal), 0);
        return info;
    }

    protected override void OnLoad(EventArgs e) {
        base.OnLoad(e);
        Ready?.Invoke(this, EventArgs.Empty);
    }

    private void ConfigureList() {
        list.Dock = DockStyle.Fill;
        list.View = View.Details;
        list.CheckBoxes = true;
        list.FullRowSelect = true;
        list.HideSelection = false;
        list.MultiSelect = false;
        list.Sorting = SortOrder.Ascending;
        list.BorderStyle = BorderStyle.FixedSingle;
        list.Columns.Add("Name", ClassicStyle.Scale(150));
        list.Columns.Add("Description", ClassicStyle.Scale(290));
        list.Columns.Add("Current Default", ClassicStyle.Scale(250));
        list.ItemChecked += (_, _) => SyncSelectAll();
    }

    private Control WrapList() {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = ClassicStyle.Scale(24, 4, 24, 22) };
        panel.Controls.Add(list);
        return panel;
    }

    // ---------------------------------------------------------------- IChooseDefaultsView

    public void ShowStates(IReadOnlyList<AssociationState> states) {
        if (IsDisposed)
            return;

        updatingChecks = true;
        list.BeginUpdate();
        try {
            list.Items.Clear();
            foreach (AssociationState state in states) {
                var item = new ListViewItem(state.Name) { Tag = state, Checked = state.IsDefault };
                item.SubItems.Add(state.Description);
                item.SubItems.Add(state.CurrentDefault);
                list.Items.Add(item);
            }
        } finally {
            list.EndUpdate();
            updatingChecks = false;
        }
        SyncSelectAll();

        if (states.Count == 0)
            statusLabel.Text = "No file types or protocols can be set for this program.";
    }

    public void SetBusy(string? message) {
        if (IsDisposed)
            return;

        bool busy = message != null;
        statusLabel.Text = message ?? string.Empty;
        list.Enabled = !busy;
        selectAll.Enabled = !busy;
        saveButton.Enabled = !busy;
        cancelButton.Enabled = !busy;
        UseWaitCursor = busy;
    }

    public void ShowError(string message) {
        if (IsDisposed)
            return;

        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public void CloseView() {
        if (IsDisposed)
            return;

        DialogResult = DialogResult.OK;
        Close();
    }

    // ---------------------------------------------------------------- checks

    /// <summary>
    /// Everything the user left checked and unchecked. An association that was already the default and is now
    /// unchecked is removed as a default; a newly checked one is set.
    /// </summary>
    private DefaultsSelection CurrentSelection() {
        List<ListViewItem> items = list.Items.Cast<ListViewItem>().ToList();
        return new DefaultsSelection(
            items.Where(item => item.Checked).Select(item => (AssociationState)item.Tag!).ToList(),
            items.Where(item => !item.Checked).Select(item => (AssociationState)item.Tag!).ToList());
    }

    private void OnSelectAllChanged(object? sender, EventArgs e) {
        if (updatingChecks)
            return;

        updatingChecks = true;
        try {
            foreach (ListViewItem item in list.Items)
                item.Checked = selectAll.Checked;
        } finally {
            updatingChecks = false;
        }
    }

    private void SyncSelectAll() {
        if (updatingChecks)
            return;

        updatingChecks = true;
        try {
            selectAll.Checked = list.Items.Count > 0 && list.Items.Cast<ListViewItem>().All(item => item.Checked);
        } finally {
            updatingChecks = false;
        }
    }
}
