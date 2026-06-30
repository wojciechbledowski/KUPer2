namespace KUPer2.Forms;

partial class SettingsForm
{
    private System.ComponentModel.IContainer components = null;

    // ── Controls ─────────────────────────────────────────────
    private TableLayoutPanel tlpMain;
    private TableLayoutPanel tlpFields;
    private Label lblEmployeeName;
    private TextBox txtEmployeeName;
    private Label lblManagerName;
    private TextBox txtManagerName;
    private Label lblContractDate;
    private TextBox txtContractDate;
    private Label lblPAT;
    private TextBox txtPAT;
    private Label lblExcludedExtensions;
    private TextBox txtExcludedExtensions;
    private Label lblFileNameTemplate;
    private TextBox txtFileNameTemplate;
    private ToolTip tipFileNameTemplate;
    private Label lblMapping;
    private DataGridView dgvMapping;
    private DataGridViewTextBoxColumn colExtension;
    private DataGridViewComboBoxColumn colActivityType;
    private Panel pnlMappingButtons;
    private Button btnAddRow;
    private Button btnDeleteRow;
    private FlowLayoutPanel flpBottom;
    private Button btnSave;
    private Button btnCancel;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

        // ── Labels & TextBoxes ────────────────────────────────
        lblEmployeeName  = new Label { Text = "Pracownik (imię i nazwisko):", AutoSize = true, Anchor = AnchorStyles.Left };
        txtEmployeeName  = new TextBox { Dock = DockStyle.Fill, Anchor = AnchorStyles.Left | AnchorStyles.Right };

        lblManagerName = new Label { Text = "Przełożony (imię i nazwisko):", AutoSize = true, Anchor = AnchorStyles.Left };
        txtManagerName = new TextBox { Dock = DockStyle.Fill };

        lblContractDate  = new Label { Text = "Data umowy o pracę (dd.MM.yyyy):", AutoSize = true, Anchor = AnchorStyles.Left };
        txtContractDate  = new TextBox { Dock = DockStyle.Fill };

        lblPAT        = new Label { Text = "Personal Access Token (PAT):", AutoSize = true, Anchor = AnchorStyles.Left };
        txtPAT        = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };

        lblExcludedExtensions = new Label { Text = "Wyklucz rozszerzenia (np. .zip;.png):", AutoSize = true, Anchor = AnchorStyles.Left };
        txtExcludedExtensions = new TextBox { Dock = DockStyle.Fill };

        lblFileNameTemplate = new Label { Text = "Szablon nazwy pliku:", AutoSize = true, Anchor = AnchorStyles.Left };
        txtFileNameTemplate = new TextBox { Dock = DockStyle.Fill };
        tipFileNameTemplate = new ToolTip();
        tipFileNameTemplate.SetToolTip(txtFileNameTemplate,
            "Zmienne: {EmployeeName}, {FirstName}, {LastName}, {ManagerName}, {ManagerFirstName}, {ManagerLastName}, {Year}, {Month}\r\n" +
            "{Month} jest zawsze dwucyfrowy (np. 02). Rozszerzenie (.pdf/.xlsx) jest dodawane automatycznie.\r\n" +
            "Przykład: RaportKUP_{Year}-{Month}_{LastName}{FirstName}");

        // ── Fields table ──────────────────────────────────────
        tlpFields = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 6,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 8)
        };
        tlpFields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpFields.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        tlpFields.Controls.Add(lblEmployeeName,       0, 0); tlpFields.Controls.Add(txtEmployeeName,       1, 0);
        tlpFields.Controls.Add(lblManagerName,        0, 1); tlpFields.Controls.Add(txtManagerName,        1, 1);
        tlpFields.Controls.Add(lblContractDate,       0, 2); tlpFields.Controls.Add(txtContractDate,       1, 2);
        tlpFields.Controls.Add(lblPAT,                0, 3); tlpFields.Controls.Add(txtPAT,                1, 3);
        tlpFields.Controls.Add(lblExcludedExtensions, 0, 4); tlpFields.Controls.Add(txtExcludedExtensions, 1, 4);
        tlpFields.Controls.Add(lblFileNameTemplate,   0, 5); tlpFields.Controls.Add(txtFileNameTemplate,   1, 5);

        // ── Extension mapping grid ────────────────────────────
        lblMapping = new Label
        {
            Text = "Mapowanie rozszerzeń na typ działalności:",
            AutoSize = true,
            Padding = new Padding(0, 8, 0, 4)
        };

        colExtension = new DataGridViewTextBoxColumn
        {
            HeaderText = "Rozszerzenie",
            Name = "colExtension",
            Width = 140,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        colActivityType = new DataGridViewComboBoxColumn
        {
            HeaderText = "Typ działalności",
            Name = "colActivityType",
            Width = 200,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DataSource = new[]
            {
                nameof(Models.ActivityType.Programming),
                nameof(Models.ActivityType.Documentation),
                nameof(Models.ActivityType.AutomationTests),
                nameof(Models.ActivityType.Other)
            }
        };

        dgvMapping = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false
        };
        dgvMapping.Columns.Add(colExtension);
        dgvMapping.Columns.Add(colActivityType);

        btnAddRow    = new Button { Text = "Dodaj wiersz", AutoSize = true };
        btnDeleteRow = new Button { Text = "Usuń wiersz",  AutoSize = true };
        btnAddRow.Click    += btnAddRow_Click;
        btnDeleteRow.Click += btnDeleteRow_Click;

        pnlMappingButtons = new Panel { Height = 36, Dock = DockStyle.Bottom };
        pnlMappingButtons.Controls.Add(btnAddRow);
        pnlMappingButtons.Controls.Add(btnDeleteRow);
        btnAddRow.Location    = new Point(0, 4);
        btnDeleteRow.Location = new Point(btnAddRow.Width + 8, 4);

        // ── Bottom buttons ────────────────────────────────────
        btnSave   = new Button { Text = "Zapisz",   DialogResult = DialogResult.OK,     AutoSize = true, MinimumSize = new Size(100, 30) };
        btnCancel = new Button { Text = "Anuluj",   DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(100, 30) };
        btnSave.Click   += btnSave_Click;
        btnCancel.Click += btnCancel_Click;

        flpBottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 52,
            Padding = new Padding(8, 10, 8, 8)
        };
        flpBottom.Controls.Add(btnCancel);
        flpBottom.Controls.Add(btnSave);

        // ── Main layout ───────────────────────────────────────
        tlpMain = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(12)
        };
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // fields
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // mapping label
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // grid
        tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // grid buttons

        tlpMain.Controls.Add(tlpFields,        0, 0);
        tlpMain.Controls.Add(lblMapping,       0, 1);
        tlpMain.Controls.Add(dgvMapping,       0, 2);
        tlpMain.Controls.Add(pnlMappingButtons,0, 3);

        // ── Form ─────────────────────────────────────────────
        SuspendLayout();
        Text            = "Ustawienia — KUPer2";
        Size            = new Size(680, 620);
        MinimumSize     = new Size(520, 520);
        StartPosition   = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        AcceptButton    = btnSave;
        CancelButton    = btnCancel;

        Controls.Add(tlpMain);
        Controls.Add(flpBottom);
        ResumeLayout(false);
        PerformLayout();
    }
}
