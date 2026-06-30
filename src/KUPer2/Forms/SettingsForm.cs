using KUPer2.Models;
using KUPer2.Services;

namespace KUPer2.Forms;

public partial class SettingsForm : Form
{
    private readonly AppConfig _config;

    public SettingsForm(AppConfig config)
    {
        _config = config;
        InitializeComponent();
        LoadFromConfig();
    }

    // ── Load / Save ───────────────────────────────────────────────────────────

    private void LoadFromConfig()
    {
        txtEmployeeName.Text  = _config.EmployeeName;
        txtManagerName.Text   = _config.ManagerName;
        txtContractDate.Text  = _config.ContractDate;
        txtPAT.Text           = ConfigService.GetPat(_config) ?? string.Empty;
        txtExcludedExtensions.Text = string.Join(";", _config.ExcludedExtensions);
        txtFileNameTemplate.Text   = _config.FileNameTemplate;

        RefreshMappingGrid();
    }

    private void RefreshMappingGrid()
    {
        dgvMapping.Rows.Clear();
        foreach (var kv in _config.ExtensionMapping)
            dgvMapping.Rows.Add(kv.Key, kv.Value);
    }

    private void SaveToConfig()
    {
        _config.EmployeeName = txtEmployeeName.Text.Trim();
        _config.ManagerName  = txtManagerName.Text.Trim();
        _config.ContractDate = txtContractDate.Text.Trim();
        ConfigService.SetPat(_config, txtPAT.Text);
        _config.ExcludedExtensions = txtExcludedExtensions.Text
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        _config.FileNameTemplate = string.IsNullOrWhiteSpace(txtFileNameTemplate.Text)
            ? "rejestr_{EmployeeName}_{Year}_{Month}"
            : txtFileNameTemplate.Text.Trim();

        // Rebuild extension mapping from grid
        _config.ExtensionMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DataGridViewRow row in dgvMapping.Rows)
        {
            if (row.IsNewRow) continue;
            var ext  = (row.Cells[0].Value as string)?.Trim();
            var type = (row.Cells[1].Value as string)?.Trim();
            if (!string.IsNullOrEmpty(ext) && !string.IsNullOrEmpty(type))
                _config.ExtensionMapping[ext] = type;
        }

        ConfigService.Save(_config);
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    private void btnSave_Click(object sender, EventArgs e)
    {
        SaveToConfig();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void btnCancel_Click(object sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private void btnAddRow_Click(object sender, EventArgs e)
    {
        dgvMapping.Rows.Add(string.Empty, nameof(ActivityType.Programming));
        var lastRow = dgvMapping.Rows[dgvMapping.Rows.Count - 1];
        dgvMapping.CurrentCell = lastRow.Cells[0];
        dgvMapping.BeginEdit(true);
    }

    private void btnDeleteRow_Click(object sender, EventArgs e)
    {
        if (dgvMapping.CurrentRow is { IsNewRow: false } row)
            dgvMapping.Rows.Remove(row);
    }
}
