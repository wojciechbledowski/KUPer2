using ClosedXML.Excel;
using KUPer2.Models;
using Serilog;

namespace KUPer2.Exporters;

public static class ExcelExporter
{
    // ── Column indices (1-based) ──────────────────────────────────────────────
    private const int ColLp         = 1;
    private const int ColProject    = 2;
    private const int ColActivity   = 3;
    private const int ColWorkType   = 4;
    private const int ColName       = 5;
    private const int ColDate       = 6;
    private const int ColUrl        = 7;
    private const int ColRemarks    = 8;
    private const int LastCol       = ColRemarks;

    // ── Colours ───────────────────────────────────────────────────────────────
    private static readonly XLColor HeaderBg      = XLColor.FromHtml("#4472C4");
    private static readonly XLColor GroupHeaderBg = XLColor.FromHtml("#D9D9D9");
    private static readonly XLColor RowAltBg      = XLColor.FromHtml("#EEF3FB");

    // ── Public entry point ────────────────────────────────────────────────────

    public static void Export(string filePath, ReportHeader header, IReadOnlyList<ReportRow> rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Rejestr");

        int row = 1;

        // ── Report header block ───────────────────────────────────────────────
        row = WriteHeaderBlock(ws, header, row);
        row++; // blank separator

        // ── Table header ──────────────────────────────────────────────────────
        WriteTableHeader(ws, row);
        int tableHeaderRow = row;
        row++;

        // ── Data rows grouped by project ──────────────────────────────────────
        string? currentProject = null;
        bool odd = false;

        foreach (var reportRow in rows)
        {
            if (reportRow.Project != currentProject)
            {
                currentProject = reportRow.Project;
                odd = false;
                WriteGroupHeader(ws, row, reportRow.Project);
                row++;
            }

            WriteDataRow(ws, row, reportRow, odd ? RowAltBg : XLColor.NoColor);
            odd = !odd;
            row++;
        }

        row++; // blank before footer

        // ── Signature footer ──────────────────────────────────────────────────
        WriteSignatureFooter(ws, row);

        // ── Column widths ─────────────────────────────────────────────────────
        ws.Column(ColLp).Width        = 5;
        ws.Column(ColProject).Width   = 18;
        ws.Column(ColActivity).Width  = 22;
        ws.Column(ColWorkType).Width  = 18;
        ws.Column(ColName).Width      = 24;
        ws.Column(ColDate).Width      = 14;
        ws.Column(ColUrl).Width       = 40;
        ws.Column(ColRemarks).Width   = 28;

        // Freeze header rows + table header
        ws.SheetView.FreezeRows(tableHeaderRow);

        wb.SaveAs(filePath);
        Log.Information("Excel exported to {Path} ({Rows} rows)", filePath, rows.Count);
    }

    // ── Sections ──────────────────────────────────────────────────────────────

    private static int WriteHeaderBlock(IXLWorksheet ws, ReportHeader h, int startRow)
    {
        string[] lines =
        [
            $"Rejestr utworów autorskich za okres {h.StartDate:dd.MM.yyyy} do {h.EndDate:dd.MM.yyyy}",
            $"Pracownik: {h.EmployeeName}",
            $"Przełożony akceptujący rejestr i utwory: {h.ManagerName}",
            $"Data sporządzenia rejestru: {h.GenerationDate:dd.MM.yyyy}",
            "Kwota wynagrodzenia za przeniesienie majątkowych praw autorskich do utworów:",
            $"Zgodnie z umową o pracę z dnia {h.ContractDate}"
        ];

        int r = startRow;
        foreach (var line in lines)
        {
            var range = ws.Range(r, ColLp, r, LastCol);
            range.Merge();
            range.FirstCell().Value = line;
            range.Style.Font.FontSize = r == startRow ? 13 : 10;
            if (r == startRow)
                range.Style.Font.Bold = true;
            r++;
        }

        return r;
    }

    private static void WriteTableHeader(IXLWorksheet ws, int row)
    {
        string[] headers =
        [
            "Lp.", "Projekt", "Rodzaj działalności twórczej", "Rodzaj utworu",
            "Nazwa utworu", "Data przekazania utworu", "Miejsce przechowywania utworu", "Uwagi"
        ];

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(row, ColLp + i);
            cell.Value = headers[i];
            cell.Style.Fill.BackgroundColor = HeaderBg;
            cell.Style.Font.FontColor       = XLColor.White;
            cell.Style.Font.Bold            = true;
            cell.Style.Font.FontSize        = 9;
            cell.Style.Alignment.WrapText   = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        ws.Row(row).Height = 28;
    }

    private static void WriteGroupHeader(IXLWorksheet ws, int row, string project)
    {
        var range = ws.Range(row, ColLp, row, LastCol);
        range.Merge();
        range.FirstCell().Value           = $"Projekt: {project}";
        range.Style.Fill.BackgroundColor  = GroupHeaderBg;
        range.Style.Font.Bold             = true;
        range.Style.Font.FontSize         = 9;
        range.Style.Border.OutsideBorder  = XLBorderStyleValues.Thin;
        range.Style.Alignment.Indent      = 1;
    }

    private static void WriteDataRow(IXLWorksheet ws, int row, ReportRow data, XLColor bg)
    {
        object[] values =
        [
            data.Lp,
            data.Project,
            ActivityLabel(data.ActivityType),
            WorkTypeLabel(data.WorkType),
            data.Name,
            data.Date.ToString("dd.MM.yyyy"),
            data.Destination,
            data.Remarks
        ];

        for (int i = 0; i < values.Length; i++)
        {
            var cell = ws.Cell(row, ColLp + i);
            cell.Value = XLCellValue.FromObject(values[i]);

            if (bg != XLColor.NoColor)
                cell.Style.Fill.BackgroundColor = bg;

            cell.Style.Font.FontSize          = 8;
            cell.Style.Border.BottomBorder    = XLBorderStyleValues.Hair;
            cell.Style.Border.BottomBorderColor = XLColor.Gray;
            cell.Style.Alignment.WrapText     = true;
        }

        // Lp. centred
        ws.Cell(row, ColLp).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        // Date centred
        ws.Cell(row, ColDate).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        // URL — make it a hyperlink when valid
        var urlCell = ws.Cell(row, ColUrl);
        if (Uri.TryCreate(data.Destination, UriKind.Absolute, out var uri))
            urlCell.SetHyperlink(new XLHyperlink(uri.ToString()));
    }

    private static void WriteSignatureFooter(IXLWorksheet ws, int startRow)
    {
        // Disclaimer
        var disclaimerRange = ws.Range(startRow, ColLp, startRow, LastCol);
        disclaimerRange.Merge();
        disclaimerRange.FirstCell().Value = "Utwory zostały / nie zostały* zaakceptowane przez pracodawcę.\n(* niepotrzebne skreślić)";
        disclaimerRange.Style.Font.FontSize = 9;
        disclaimerRange.Style.Alignment.WrapText = true;
        ws.Row(startRow).Height = 28;

        int r = startRow + 2;

        WriteSignatureLine(ws, r, "Podpis pracodawcy:", "________________________", "Data:", "____________");
        r += 3;
        WriteSignatureLine(ws, r, "Podpis pracownika:", "________________________", "Data:", "____________");
    }

    private static void WriteSignatureLine(IXLWorksheet ws, int row,
        string nameLabel, string nameLine, string dateLabel, string dateLine)
    {
        // Name label + line spans 6 cols
        var nameRange = ws.Range(row, ColLp, row, ColUrl);
        nameRange.Merge();
        nameRange.FirstCell().Value = $"{nameLabel}  {nameLine}";
        nameRange.Style.Font.FontSize = 9;

        // Date label + line in last 2 cols
        var dateRange = ws.Range(row, ColUrl + 1, row, LastCol);
        dateRange.Merge();
        dateRange.FirstCell().Value = $"{dateLabel}  {dateLine}";
        dateRange.Style.Font.FontSize = 9;
    }

    // ── Display name helpers ──────────────────────────────────────────────────

    private static string ActivityLabel(ActivityType t) => t switch
    {
        ActivityType.Programming     => "Programowanie",
        ActivityType.Documentation   => "Dokumentacja",
        ActivityType.AutomationTests => "Testy automatyczne",
        ActivityType.Other           => "Inne",
        _                            => t.ToString()
    };

    private static string WorkTypeLabel(WorkType w) => w switch
    {
        WorkType.New      => "Nowy utwór",
        WorkType.Existing => "Istniejący utwór",
        _                 => w.ToString()
    };
}
