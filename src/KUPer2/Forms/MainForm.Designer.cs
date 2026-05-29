namespace KUPer2.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // ── Input controls (left panel) ───────────────────────────
    private Panel pnlInputs;
    private TableLayoutPanel tlpInputs;
    private Label lblOrganization;
    private TextBox txtOrganization;
    private Label lblProject;
    private TextBox txtProject;
    private Label lblRepositories;
    private TextBox txtRepositories;
    private Label lblAliases;
    private TextBox txtAliases;
    private Label lblBranches;
    private TextBox txtBranches;
    private Label lblYear;
    private NumericUpDown nudYear;
    private Label lblMonth;
    private NumericUpDown nudMonth;
    private CheckBox chkIncludeDeleted;
    private Button btnSettings;
    private Button btnGenerate;
    private Label lblSignatureDate;
    private DateTimePicker dtpSignatureDate;

    // ── Preview grid ──────────────────────────────────────────
    private DataGridView dgvPreview;

    // ── Bottom bar ────────────────────────────────────────────
    private Panel pnlBottom;
    private TableLayoutPanel tlpBottom;
    private Button btnExportPdf;
    private Button btnExportExcel;
    private ProgressBar progressBar;
    private Label lblStatus;

    // ── Root splitter ─────────────────────────────────────────
    private SplitContainer splitMain;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        // ── Labels ────────────────────────────────────────────
        lblOrganization       = Label("Organizacja:");
        lblProject            = Label("Projekt:");
        lblSignatureDate      = Label("Data sporządzenia:");
        lblSignatureDate.Padding = new Padding(0, 0, 0, 2);

        dtpSignatureDate = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today
        };
        lblRepositories       = Label("Repozytoria\n(średnik = separator):");
        lblAliases            = Label("Konta użytkownika\n(aliasy email, średnik):");
        lblYear               = Label("Rok:");
        lblMonth              = Label("Miesiąc:");

        // ── TextBoxes ─────────────────────────────────────────
        txtOrganization       = new TextBox { Dock = DockStyle.Fill };
        txtProject            = new TextBox { Dock = DockStyle.Fill };
        txtRepositories       = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.None };
        txtAliases            = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.None };
        lblBranches           = Label("Filtruj gałęzie\n(np. main;develop):");
        txtBranches           = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.None };

        // ── Numeric selectors ─────────────────────────────────
        nudYear = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 2000, Maximum = 2099,
            Value = DateTime.Today.Year
        };
        nudMonth = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = 1, Maximum = 12,
            Value = DateTime.Today.Month
        };

        // ── CheckBox ─────────────────────────────────────────
        chkIncludeDeleted = new CheckBox
        {
            Text = "Uwzględniaj usunięte pliki",
            Dock = DockStyle.Fill,
            Checked = false
        };

        // ── Buttons ───────────────────────────────────────────
        btnSettings = new Button
        {
            Text = "Ustawienia",
            Dock = DockStyle.Fill
        };
        btnGenerate = new Button
        {
            Text = "Generuj raport",
            Dock = DockStyle.Fill,
            Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold)
        };
        btnSettings.Click += btnSettings_Click;
        btnGenerate.Click    += btnGenerate_Click;

        // ── Input table layout ────────────────────────────────
        tlpInputs = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(8)
        };
        tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        int row = 0;
        AddRow(tlpInputs, lblOrganization, txtOrganization, ref row);
        AddRow(tlpInputs, lblProject,      txtProject,      ref row);

        // Repositories — grows vertically (40% of flex space)
        lblRepositories.Anchor = AnchorStyles.Left;
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpInputs.Controls.Add(lblRepositories, 0, row++);
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
        tlpInputs.Controls.Add(txtRepositories, 0, row++);

        // Aliases — grows vertically (40% of flex space)
        lblAliases.Anchor = AnchorStyles.Left;
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpInputs.Controls.Add(lblAliases, 0, row++);
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
        tlpInputs.Controls.Add(txtAliases, 0, row++);

        // Branches — grows vertically (20% of flex space)
        lblBranches.Anchor = AnchorStyles.Left;
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpInputs.Controls.Add(lblBranches, 0, row++);
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        tlpInputs.Controls.Add(txtBranches, 0, row++);

        // Year + Month side-by-side in a sub-panel (label above spinner)
        var pnlYearMonth = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2
        };
        pnlYearMonth.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlYearMonth.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlYearMonth.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // labels
        pnlYearMonth.RowStyles.Add(new RowStyle(SizeType.AutoSize));  // spinners
        lblYear.Padding  = new Padding(0, 6, 0, 0);
        lblMonth.Padding = new Padding(0, 6, 0, 0);
        pnlYearMonth.Controls.Add(lblYear,  0, 0);
        pnlYearMonth.Controls.Add(lblMonth, 1, 0);
        pnlYearMonth.Controls.Add(nudYear,  0, 1);
        pnlYearMonth.Controls.Add(nudMonth, 1, 1);

        tlpInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpInputs.Controls.Add(pnlYearMonth, 0, row++);

        AddRow(tlpInputs, lblSignatureDate, dtpSignatureDate, ref row);

        tlpInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpInputs.Controls.Add(chkIncludeDeleted, 0, row++);

        // Spacer pushes buttons to the bottom (small % so textareas keep most space)
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Percent, 5F));
        tlpInputs.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, row++);

        // Ustawienia + Generuj side-by-side in one compact row
        var pnlButtons = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        pnlButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        pnlButtons.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        pnlButtons.Controls.Add(btnSettings, 0, 0);
        pnlButtons.Controls.Add(btnGenerate, 1, 0);

        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        tlpInputs.Controls.Add(pnlButtons, 0, row);

        pnlInputs = new Panel { Dock = DockStyle.Fill };
        pnlInputs.Controls.Add(tlpInputs);

        // ── Preview DataGridView ──────────────────────────────
        dgvPreview = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToOrderColumns = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            BackgroundColor = SystemColors.Window
        };

        // ── Bottom bar ────────────────────────────────────────
        btnExportPdf = new Button
        {
            Text = "Eksportuj PDF",
            Width = 120, Height = 28,
            Margin = new Padding(4, 4, 2, 4),
            Enabled = false
        };
        btnExportExcel = new Button
        {
            Text = "Eksportuj Excel",
            Width = 120, Height = 28,
            Margin = new Padding(2, 4, 4, 4),
            Enabled = false
        };
        btnExportPdf.Click   += btnExportPdf_Click;
        btnExportExcel.Click += btnExportExcel_Click;

        // TLP respects Margin on Dock=Fill controls — use it to vertically centre the bar
        progressBar = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 4, 6),
            Minimum = 0, Maximum = 100, Value = 0
        };
        lblStatus = new Label
        {
            Text = "Gotowy.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(4, 0, 0, 0)
        };

        // Sub-TLP holds the two buttons side-by-side, fills the left cell
        var pnlBtns = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, RowCount = 1,
            Padding = new Padding(0)
        };
        pnlBtns.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        pnlBtns.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        pnlBtns.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pnlBtns.Controls.Add(btnExportPdf,   0, 0);
        pnlBtns.Controls.Add(btnExportExcel, 1, 0);

        tlpBottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320F)); // left col = splitter
        tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));  // progress
        tlpBottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));               // buttons + bar
        tlpBottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));              // status
        tlpBottom.Controls.Add(pnlBtns,     0, 0);
        tlpBottom.Controls.Add(progressBar, 1, 0);
        tlpBottom.Controls.Add(lblStatus,   0, 1);
        tlpBottom.SetColumnSpan(lblStatus, 2);

        pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 68 };
        pnlBottom.Controls.Add(tlpBottom);

        // ── Main SplitContainer ───────────────────────────────
        // Dock=Fill must come LAST: it resets Width to 0 before the parent is
        // attached, causing any Panel*MinSize / Orientation setter to throw.
        // Setting Size first gives real dimensions for all validation math.
        splitMain = new SplitContainer();
        splitMain.Size          = new Size(1024, 650);
        splitMain.Orientation   = Orientation.Vertical;
        splitMain.Panel1MinSize = 260;
        splitMain.Panel2MinSize = 300;
        splitMain.SplitterDistance = 320;
        splitMain.Dock          = DockStyle.Fill; // must be last
        splitMain.Panel1.Controls.Add(pnlInputs);
        splitMain.Panel2.Controls.Add(dgvPreview);

        // ── Form ─────────────────────────────────────────────
        SuspendLayout();
        Text            = "KUPer2 — Rejestr Utworów Autorskich";
        Size            = new Size(1080, 700);
        MinimumSize     = new Size(800, 500);
        StartPosition   = FormStartPosition.CenterScreen;
        FormClosing     += MainForm_FormClosing;

        Controls.Add(splitMain);
        Controls.Add(pnlBottom);
        ResumeLayout(false);
        PerformLayout();
    }

    // ── Private helpers ───────────────────────────────────────

    private static Label Label(string text) =>
        new() { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 2) };

    private static void AddRow(TableLayoutPanel tlp, Label label, Control ctrl, ref int row)
    {
        tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlp.Controls.Add(label, 0, row++);
        tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlp.Controls.Add(ctrl, 0, row++);
    }
}
