using KUPer2.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Serilog;

namespace KUPer2.Exporters;

public static class PdfExporter
{
    // ── Column widths (relative points) ──────────────────────────────────────

    private const float ColLp         = 28;
    private const float ColProject    = 75;
    private const float ColActivity   = 85;
    private const float ColWorkType   = 75;
    private const float ColName       = 95;
    private const float ColDate       = 55;
    private const float ColUrl        = 130;
    private const float ColRemarks    = 90;

    // ── Colours ───────────────────────────────────────────────────────────────

    private static readonly string GroupHeaderBg = "#D9D9D9";
    private static readonly string TableHeaderBg = "#454545";
    private static readonly string RowAltBg      = "#ededed";
    private static readonly string RowNormalBg   = "#FFFFFF";

    // ── Fonts / sizes ─────────────────────────────────────────────────────────

    private const int FontSizeNormal = 7;
    private const int FontSizeHeader = 9;
    private const int FontSizeTitle  = 12;

    // ── Public entry point ────────────────────────────────────────────────────

    public static void Export(string filePath, ReportHeader header, IReadOnlyList<ReportRow> rows)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(t => t.FontSize(FontSizeNormal).FontFamily("Arial"));

                page.Content().Element(c => BuildContent(c, header, rows));
                page.Footer().Element(BuildPageFooter);
            });
        })
        .GeneratePdf(filePath);

        Log.Information("PDF exported to {Path} ({Rows} rows)", filePath, rows.Count);
    }

    // ── Content (header + table + signature footer) ─────────────────────────

    private static void BuildContent(IContainer c, ReportHeader h, IReadOnlyList<ReportRow> rows)
    {
        c.Column(col =>
        {
            col.Item().Element(x => BuildPageHeader(x, h));
            col.Item().Element(x => BuildTable(x, rows));
            col.Item().Element(x => BuildSignatureFooter(x, h.GenerationDate));
        });
    }

    // ── Header block (first page only) ───────────────────────────────────────

    private static void BuildPageHeader(IContainer c, ReportHeader h)
    {
        c.PaddingBottom(8).Column(col =>
        {
            // Centred title — not bold
            col.Item().AlignCenter()
                .Text($"Rejestr utworów autorskich za okres {h.StartDate:dd.MM.yyyy} do {h.EndDate:dd.MM.yyyy}")
                .FontSize(FontSizeTitle);

            col.Item().PaddingTop(4).Element(x => HeaderLabelRow(x,
                "PRACOWNIK:", h.EmployeeName));
            col.Item().Element(x => HeaderLabelRow(x,
                "PRZEŁOŻONY AKCEPTUJĄCY REJESTR I UTWORY:", h.ManagerName));
            col.Item().Element(x => HeaderLabelRow(x,
                "DATA SPORZĄDZENIA REJESTRU:", h.GenerationDate.ToString("dd.MM.yyyy")));
            col.Item().Element(x => HeaderLabelRow(x,
                "KWOTA WYNAGRODZENIA ZA PRZENIESIENIE MAJĄTKOWYCH PRAW AUTORSKICH DO UTWORÓW:",
                $"Zgodnie z umową o pracę z dnia {h.ContractDate}"));
        });
    }

    private static void HeaderLabelRow(IContainer c, string label, string value)
    {
        c.Row(row =>
        {
            row.AutoItem().Text(label).Bold().FontSize(FontSizeHeader);
            row.ConstantItem(12);
            row.RelativeItem().AlignRight().Text(value).FontSize(FontSizeHeader).AlignRight();
        });
    }

    private static void BuildPageFooter(IContainer c)
    {
        c.AlignRight().Text(text =>
        {
            text.Span("Strona ");
            text.CurrentPageNumber();
            text.Span(" / ");
            text.TotalPages();
        });
    }

    // ── Table ─────────────────────────────────────────────────────────────────

    private static void BuildTable(IContainer c, IReadOnlyList<ReportRow> rows)
    {
        c.Table(table =>
        {
            // Column definitions
            table.ColumnsDefinition(cols =>
            {
                cols.ConstantColumn(ColLp);
                cols.ConstantColumn(ColProject);
                cols.ConstantColumn(ColActivity);
                cols.ConstantColumn(ColWorkType);
                cols.ConstantColumn(ColName);
                cols.ConstantColumn(ColDate);
                cols.RelativeColumn();       // URL — fills remaining space
                cols.ConstantColumn(ColRemarks);
            });

            // Table header row
            table.Header(header =>
            {
                HeaderCell(header, "Lp.");
                HeaderCell(header, "Projekt");
                HeaderCell(header, "Rodzaj działalności twórczej");
                HeaderCell(header, "Rodzaj utworu");
                HeaderCell(header, "Nazwa utworu");
                HeaderCell(header, "Data przekazania utworu");
                HeaderCell(header, "Miejsce przechowywania utworu");
                HeaderCell(header, "Uwagi");
            });

            // Data rows, grouped by project
            string? currentProject = null;
            bool odd = false;

            foreach (var row in rows)
            {
                // Group header when project changes
                if (row.Project != currentProject)
                {
                    currentProject = row.Project;
                    odd = false;

                    table.Cell().ColumnSpan(8)
                        .Background(GroupHeaderBg)
                        .Padding(3)
                        .Text($"Projekt: {currentProject}")
                        .Bold().FontSize(FontSizeNormal);
                }

                var bg = odd ? RowAltBg : RowNormalBg;
                odd = !odd;

                DataCell(table, row.Lp.ToString(), bg);
                DataCell(table, row.Project, bg);
                DataCell(table, ActivityLabel(row.ActivityType), bg);
                DataCell(table, WorkTypeLabel(row.WorkType), bg);
                DataCell(table, row.Name, bg);
                DataCell(table, row.Date.ToString("dd.MM.yyyy"), bg);
                // URL — smaller font + wrap
                table.Cell().Background(bg).BorderBottom(0.3f).BorderColor(Colors.Grey.Lighten2)
                    .Padding(2).AlignCenter().AlignMiddle()
                    .Text(row.Destination).FontSize(5).AlignCenter();
                DataCell(table, row.Remarks, bg);
            }
        });
    }

    private static void HeaderCell(TableCellDescriptor header, string text)
    {
        header.Cell()
            .Background(TableHeaderBg)
            .Border(0.3f).BorderColor(Colors.White)
            .Padding(3)
            .AlignCenter().AlignMiddle()
            .Text(text).FontColor(Colors.White).Bold().FontSize(FontSizeNormal).AlignCenter();
    }

    private static void DataCell(TableDescriptor table, string text, string bg)
    {
        table.Cell()
            .Background(bg)
            .BorderBottom(0.3f).BorderColor(Colors.Grey.Lighten2)
            .Padding(2)
            .AlignCenter().AlignMiddle()
            .Text(text).FontSize(FontSizeNormal).AlignCenter();
    }

    // ── Signature footer (flows after table) ─────────────────────────────────

    private static void BuildSignatureFooter(IContainer c, DateTime signatureDate)
    {
        var today = signatureDate.ToString("dd.MM.yyyy");

        c.PaddingTop(20).ShowEntire().Column(col =>
        {
            col.Item().Text(text =>
            {
                text.Span("Utwory zostały / ").FontSize(FontSizeHeader);
                text.Span("nie zostały").FontSize(FontSizeHeader).Strikethrough();
                text.Span("* zaakceptowane przez pracodawcę.").FontSize(FontSizeHeader);
            });

            col.Item().PaddingTop(20).Row(row =>
            {
                // Employer
                row.ConstantItem(200).Column(inner =>
                {
                    inner.Item().Text("Podpis pracodawcy:").Bold().FontSize(FontSizeHeader);
                    inner.Item().PaddingTop(30).Text(string.Empty); // space for signature
                    inner.Item().PaddingTop(4).Text($"Data: {today}").FontSize(FontSizeHeader);
                });

                row.ConstantItem(120); // gap between columns

                // Employee
                row.ConstantItem(200).Column(inner =>
                {
                    inner.Item().Text("Podpis pracownika:").Bold().FontSize(FontSizeHeader);
                    inner.Item().PaddingTop(30).Text(string.Empty); // space for signature
                    inner.Item().PaddingTop(4).Text($"Data: {today}").FontSize(FontSizeHeader);
                });
            });

            col.Item().PaddingTop(12).Text("* niepotrzebne skreślić").FontSize(FontSizeNormal);
        });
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
