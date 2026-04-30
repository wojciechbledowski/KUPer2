using ClosedXML.Excel;
using KUPer2.Exporters;
using KUPer2.Models;

namespace KUPer2.Tests;

/// <summary>
/// Integration-style tests for <see cref="ExcelExporter"/>.
/// Each test exports to a temp file, opens it with ClosedXML, asserts structure, then cleans up.
/// </summary>
public class ExcelExporterTests : IDisposable
{
    // ── Fixture ───────────────────────────────────────────────────────────────

    private readonly string _tempFile =
        Path.Combine(Path.GetTempPath(), $"ExcelExporterTests_{Guid.NewGuid()}.xlsx");

    private static ReportHeader DefaultHeader() => new()
    {
        StartDate      = new DateTime(2026, 1, 1),
        EndDate        = new DateTime(2026, 1, 31),
        EmployeeName   = "Anna Kowalska",
        ManagerName    = "Jan Nowak",
        GenerationDate = new DateTime(2026, 2, 1),
        ContractDate   = "01.01.2025",
    };

    private static ReportRow Row(int lp, string project, ActivityType activity,
        WorkType workType, string name, DateTime date, string url = "", string remarks = "") => new()
    {
        Lp           = lp,
        Project      = project,
        ActivityType = activity,
        WorkType     = workType,
        Name         = name,
        Date         = date,
        Destination  = url,
        Remarks      = remarks,
    };

    public void Dispose()
    {
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }

    // ── File creation ─────────────────────────────────────────────────────────

    [Fact]
    public void Export_CreatesFile()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        Assert.True(File.Exists(_tempFile));
        Assert.True(new FileInfo(_tempFile).Length > 0);
    }

    [Fact]
    public void Export_ProducesValidXlsx()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        // ClosedXML can open it without throwing
        using var wb = new XLWorkbook(_tempFile);
        Assert.NotNull(wb);
    }

    // ── Worksheet ─────────────────────────────────────────────────────────────

    [Fact]
    public void Export_WorksheetIsNamedRejestr()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        using var wb = new XLWorkbook(_tempFile);
        Assert.True(wb.Worksheets.Contains("Rejestr"));
    }

    // ── Header block ─────────────────────────────────────────────────────────

    [Fact]
    public void Export_HeaderBlock_ContainsDateRange()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        using var wb = new XLWorkbook(_tempFile);
        var ws   = wb.Worksheet("Rejestr");
        var text = CellText(ws, 1, 1);

        Assert.Contains("01.01.2026", text);
        Assert.Contains("31.01.2026", text);
    }

    [Fact]
    public void Export_HeaderBlock_ContainsEmployeeName()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        using var wb = new XLWorkbook(_tempFile);
        var ws = wb.Worksheet("Rejestr");

        // Row 2 = "Pracownik: ..."
        Assert.Contains("Anna Kowalska", CellText(ws, 2, 1));
    }

    [Fact]
    public void Export_HeaderBlock_ContainsManagerName()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        using var wb = new XLWorkbook(_tempFile);
        var ws = wb.Worksheet("Rejestr");

        Assert.Contains("Jan Nowak", CellText(ws, 3, 1));
    }

    // ── Table header row ──────────────────────────────────────────────────────

    [Fact]
    public void Export_TableHeader_ContainsExpectedColumnLabels()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        using var wb  = new XLWorkbook(_tempFile);
        var ws        = wb.Worksheet("Rejestr");

        // Header block = 6 rows, blank = row 7, table header = row 8
        int tableHeaderRow = FindTableHeaderRow(ws);
        Assert.Equal("Lp.",     CellText(ws, tableHeaderRow, 1));
        Assert.Equal("Projekt", CellText(ws, tableHeaderRow, 2));
        Assert.Equal("Uwagi",   CellText(ws, tableHeaderRow, 8));
    }

    // ── Data rows ─────────────────────────────────────────────────────────────

    [Fact]
    public void Export_DataRows_LpIsSequential()
    {
        var rows = new[]
        {
            Row(1, "alpha", ActivityType.Programming, WorkType.New,      "A.cs", new DateTime(2026, 1, 5)),
            Row(2, "alpha", ActivityType.Programming, WorkType.Existing, "B.cs", new DateTime(2026, 1, 6)),
            Row(3, "beta",  ActivityType.Documentation, WorkType.New,    "C.md", new DateTime(2026, 1, 7)),
        };

        ExcelExporter.Export(_tempFile, DefaultHeader(), rows);

        using var wb = new XLWorkbook(_tempFile);
        var ws = wb.Worksheet("Rejestr");

        // Collect all numeric cells in column 1 below the table header
        var lpValues = LpColumnValues(ws);
        Assert.Equal([1, 2, 3], lpValues);
    }

    [Fact]
    public void Export_DataRows_NameAppears()
    {
        var rows = new[]
        {
            Row(1, "repo", ActivityType.Programming, WorkType.New, "MyFile.cs", new DateTime(2026, 1, 10)),
        };

        ExcelExporter.Export(_tempFile, DefaultHeader(), rows);

        using var wb = new XLWorkbook(_tempFile);
        var ws = wb.Worksheet("Rejestr");

        Assert.True(AnyCell(ws, "MyFile.cs"));
    }

    [Fact]
    public void Export_DataRows_RemarksAppear()
    {
        var rows = new[]
        {
            Row(1, "repo", ActivityType.Programming, WorkType.Existing, "F.cs",
                new DateTime(2026, 1, 10), remarks: "fix: important bug"),
        };

        ExcelExporter.Export(_tempFile, DefaultHeader(), rows);

        using var wb = new XLWorkbook(_tempFile);
        var ws = wb.Worksheet("Rejestr");

        Assert.True(AnyCell(ws, "fix: important bug"));
    }

    // ── Group headers ─────────────────────────────────────────────────────────

    [Fact]
    public void Export_GroupHeader_AppearsForEachProject()
    {
        var rows = new[]
        {
            Row(1, "alpha", ActivityType.Programming, WorkType.New, "A.cs", new DateTime(2026, 1, 5)),
            Row(2, "beta",  ActivityType.Programming, WorkType.New, "B.cs", new DateTime(2026, 1, 6)),
        };

        ExcelExporter.Export(_tempFile, DefaultHeader(), rows);

        using var wb = new XLWorkbook(_tempFile);
        var ws = wb.Worksheet("Rejestr");

        Assert.True(AnyCell(ws, "Projekt: alpha"));
        Assert.True(AnyCell(ws, "Projekt: beta"));
    }

    // ── Empty rows ────────────────────────────────────────────────────────────

    [Fact]
    public void Export_WithNoRows_StillProducesValidFile()
    {
        ExcelExporter.Export(_tempFile, DefaultHeader(), []);

        using var wb = new XLWorkbook(_tempFile);
        Assert.True(wb.Worksheets.Contains("Rejestr"));
    }

    // ── Hyperlink ─────────────────────────────────────────────────────────────

    [Fact]
    public void Export_ValidUrl_IsStoredAsHyperlink()
    {
        const string url = "https://dev.azure.com/org/proj/_git/repo?path=/src/F.cs&version=GCabc";
        var rows = new[]
        {
            Row(1, "repo", ActivityType.Programming, WorkType.New, "F.cs",
                new DateTime(2026, 1, 10), url: url),
        };

        ExcelExporter.Export(_tempFile, DefaultHeader(), rows);

        using var wb  = new XLWorkbook(_tempFile);
        var ws        = wb.Worksheet("Rejestr");
        var hyperlinks = ws.Hyperlinks.ToList();

        Assert.Contains(hyperlinks, h => h.ExternalAddress?.ToString().Contains("gc") == true
                                       || h.ExternalAddress?.ToString() == url);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static string CellText(IXLWorksheet ws, int row, int col)
        => ws.Cell(row, col).GetString();

    private static bool AnyCell(IXLWorksheet ws, string text)
        => ws.CellsUsed().Any(c =>
            c.GetString().Contains(text, StringComparison.OrdinalIgnoreCase));

    /// <summary>Finds the row index of the table header by looking for "Lp." in column 1.</summary>
    private static int FindTableHeaderRow(IXLWorksheet ws)
    {
        foreach (var cell in ws.Column(1).CellsUsed())
        {
            if (cell.GetString() == "Lp.")
                return cell.Address.RowNumber;
        }
        throw new InvalidOperationException("Table header row not found.");
    }

    /// <summary>Returns all integer values from column 1 that appear after the table header.</summary>
    private static List<int> LpColumnValues(IXLWorksheet ws)
    {
        int headerRow = FindTableHeaderRow(ws);
        var result    = new List<int>();

        foreach (var cell in ws.Column(1).CellsUsed())
        {
            if (cell.Address.RowNumber <= headerRow) continue;
            if (cell.DataType == XLDataType.Number && int.TryParse(cell.GetString(), out int lp))
                result.Add(lp);
        }

        return result;
    }
}
