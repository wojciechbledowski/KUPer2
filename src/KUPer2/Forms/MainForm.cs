using KUPer2.Exporters;
using KUPer2.Models;
using KUPer2.Services;
using Serilog;

namespace KUPer2.Forms;

public partial class MainForm : Form
{
    private readonly AppConfig _config;
    private List<ReportRow> _rows = [];

    public MainForm(AppConfig config)
    {
        _config = config;
        InitializeComponent();
        LoadFromConfig();
        Load += (_, _) =>
        {
            var screen = Screen.PrimaryScreen!.WorkingArea;
            Size = new Size(
                Math.Max((int)(screen.Width  / 1.5), MinimumSize.Width),
                Math.Max((int)(screen.Height / 1.5), MinimumSize.Height));
            CenterToScreen();
            if (splitMain.Width > splitMain.Panel1MinSize + splitMain.Panel2MinSize)
                splitMain.SplitterDistance = 320;
            SyncProgressBarColumn();
        };
        splitMain.SplitterMoved += (_, _) => SyncProgressBarColumn();
    }

    // ── Config → UI ───────────────────────────────────────────────────────────

    private void LoadFromConfig()
    {
        txtOrganization.Text       = _config.Organization;
        txtProject.Text            = _config.Project;
        txtRepositories.Text       = string.Join(";\n", _config.Repositories);
        txtAliases.Text            = string.Join(";", _config.UserEmailAliases);
        txtBranches.Text           = string.Join(";", _config.IncludedBranches);
        nudYear.Value              = _config.LastYear;
        nudMonth.Value             = _config.LastMonth;
        chkIncludeDeleted.Checked  = _config.IncludeDeletedFiles;
    }

    private void SaveToConfig()
    {
        _config.Organization         = txtOrganization.Text.Trim();
        _config.Project              = txtProject.Text.Trim();
        _config.Repositories         = txtRepositories.Text
            .Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        _config.UserEmailAliases     = txtAliases.Text
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        _config.IncludedBranches     = txtBranches.Text
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        _config.LastYear             = (int)nudYear.Value;
        _config.LastMonth            = (int)nudMonth.Value;
        _config.IncludeDeletedFiles  = chkIncludeDeleted.Checked;

        ConfigService.Save(_config);
    }

    // ── Event handlers ────────────────────────────────────────────────────────

    private void btnSettings_Click(object sender, EventArgs e)
    {
        using var dlg = new SettingsForm(_config);
        dlg.ShowDialog(this);
    }

    private async void btnGenerate_Click(object sender, EventArgs e)
    {
        SaveToConfig();

        var pat = ConfigService.GetPat(_config);
        if (string.IsNullOrWhiteSpace(pat))
        {
            MessageBox.Show("No PAT configured. Open Settings and enter your Personal Access Token.",
                "KUPer2", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_config.Repositories.Count == 0)
        {
            MessageBox.Show("No repositories configured.",
                "KUPer2", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetGenerating(true);
        SetStatus("Starting…", 0);

        var cts = new CancellationTokenSource();
        try
        {
            var year  = (int)nudYear.Value;
            var month = (int)nudMonth.Value;
            var from  = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var to    = from.AddMonths(1).AddSeconds(-1);

            using var svc = new AzureDevOpsService(_config, pat);
            var processor = new CommitProcessor();

            var allCommits = new List<CommitInfo>();
            var allChanges = new List<CommitFileChange>();

            int repoCount = _config.Repositories.Count;
            for (int i = 0; i < repoCount; i++)
            {
                var repo = _config.Repositories[i];
                int pct  = (int)((double)i / repoCount * 80);
                SetStatus($"Fetching commits: {repo} ({i + 1}/{repoCount})…", pct);

                var commits = await svc.GetCommitsAsync(repo, from, to, _config.UserEmailAliases, cts.Token);
                allCommits.AddRange(commits);

                foreach (var commit in commits)
                {
                    var changes = await svc.GetCommitChangesAsync(repo, commit.CommitId, cts.Token);
                    allChanges.AddRange(changes);
                }
            }

            // Guard against the API returning commits outside the selected month
            // (the Azure DevOps date filter targets committer date, not author date).
            var rangeEnd = from.AddMonths(1);
            allCommits = allCommits
                .Where(c => c.AuthorDate >= from && c.AuthorDate < rangeEnd)
                .ToList();

            SetStatus("Processing…", 85);
            var lookup = allChanges.ToLookup(c => (c.Repository, c.CommitId));
            var rows   = processor.Process(allCommits, lookup, _config, svc);

            SetStatus("Binding results…", 95);
            BindRows(rows.ToList());
            if (rows.Count == 0)
            {
                MessageBox.Show(
                    $"No commits found for the selected period ({month:D2}/{year}).\n" +
                    "Check that the aliases, repositories, and date range are correct.",
                    "KUPer2 \u2014 No results", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            Log.Information("Report generated: {Count} rows for {Year}-{Month:D2}", rows.Count, year, month);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Cancelled.", 0);
        }
        catch (AzureDevOpsException ex)
        {
            Log.Error(ex, "Azure DevOps API error {StatusCode}", ex.StatusCode);
            SetStatus($"API error ({ex.StatusCode}).", 0);
            MessageBox.Show(ex.Message, "KUPer2 \u2014 Azure DevOps Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (HttpRequestException ex)
        {
            Log.Error(ex, "Network error");
            SetStatus($"Network error: {ex.Message}", 0);
            MessageBox.Show($"Could not reach Azure DevOps:\n{ex.Message}",
                "KUPer2", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Generate report error");
            SetStatus($"Error: {ex.Message}", 0);
            MessageBox.Show($"Unexpected error:\n{ex.Message}",
                "KUPer2", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            cts.Dispose();
            SetGenerating(false);
        }
    }

    private void btnExportPdf_Click(object sender, EventArgs e)
    {
        if (_rows.Count == 0) return;

        using var dlg = new SaveFileDialog
        {
            Title      = "Export PDF",
            Filter     = "PDF files (*.pdf)|*.pdf",
            FileName   = DefaultFileName("pdf"),
            DefaultExt = "pdf"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            PdfExporter.Export(dlg.FileName, BuildReportHeader(), _rows);
            SetStatus($"Zapisano PDF: {Path.GetFileName(dlg.FileName)}", 0);
            Log.Information("PDF exported by user to {Path}", dlg.FileName);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "PDF export failed");
            MessageBox.Show($"PDF export failed:\n{ex.Message}", "KUPer2",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnExportExcel_Click(object sender, EventArgs e)
    {
        if (_rows.Count == 0) return;

        using var dlg = new SaveFileDialog
        {
            Title      = "Export Excel",
            Filter     = "Excel files (*.xlsx)|*.xlsx",
            FileName   = DefaultFileName("xlsx"),
            DefaultExt = "xlsx"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            ExcelExporter.Export(dlg.FileName, BuildReportHeader(), _rows);
            SetStatus($"Zapisano Excel: {Path.GetFileName(dlg.FileName)}", 0);
            Log.Information("Excel exported by user to {Path}", dlg.FileName);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Excel export failed");
            MessageBox.Show($"Excel export failed:\n{ex.Message}", "KUPer2",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        SaveToConfig();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private ReportHeader BuildReportHeader()
    {
        var year  = (int)nudYear.Value;
        var month = (int)nudMonth.Value;
        return new ReportHeader
        {
            StartDate      = new DateTime(year, month, 1),
            EndDate        = new DateTime(year, month, DateTime.DaysInMonth(year, month)),
            EmployeeName   = _config.EmployeeName,
            ManagerName    = _config.ManagerName,
            GenerationDate = dtpSignatureDate.Value.Date,
            ContractDate   = _config.ContractDate
        };
    }

    private string DefaultFileName(string ext)
    {
        var template = string.IsNullOrWhiteSpace(_config.FileNameTemplate)
            ? "rejestr_{EmployeeName}_{Year}_{Month}"
            : _config.FileNameTemplate;
        var baseName = AppConfig.ResolveFileNameTemplate(
            template, _config.EmployeeName, _config.ManagerName,
            (int)nudYear.Value, (int)nudMonth.Value);
        return $"{baseName}.{ext}";
    }

    private void SyncProgressBarColumn()
    {
        tlpBottom.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, splitMain.SplitterDistance + splitMain.SplitterWidth);
    }

    private void SetGenerating(bool isRunning)
    {
        btnGenerate.Enabled      = !isRunning;
        btnSettings.Enabled      = !isRunning;
        btnExportPdf.Enabled     = !isRunning && _rows.Count > 0;
        btnExportExcel.Enabled   = !isRunning && _rows.Count > 0;
        progressBar.Style        = isRunning ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
    }

    private void SetStatus(string message, int progressPct)
    {
        lblStatus.Text = message;
        if (!progressBar.Style.Equals(ProgressBarStyle.Marquee))
            progressBar.Value = Math.Clamp(progressPct, 0, 100);
    }

    public void BindRows(List<ReportRow> rows)
    {
        _rows = rows;
        dgvPreview.DataSource = null;
        dgvPreview.DataSource = _rows;
        btnExportPdf.Enabled   = _rows.Count > 0;
        btnExportExcel.Enabled = _rows.Count > 0;
        SetStatus($"Loaded {_rows.Count} rows.", 100);
    }
}
