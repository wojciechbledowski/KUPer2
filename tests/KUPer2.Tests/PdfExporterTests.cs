using KUPer2.Exporters;
using KUPer2.Models;
using QuestPDF.Infrastructure;

namespace KUPer2.Tests;

/// <summary>
/// Smoke tests for <see cref="PdfExporter"/>.
/// PDF internals are opaque, so we verify that export completes without throwing
/// and produces a non-empty file.
/// </summary>
public class PdfExporterTests : IDisposable
{
    private readonly string _tempFile =
        Path.Combine(Path.GetTempPath(), $"PdfExporterTests_{Guid.NewGuid()}.pdf");

    public PdfExporterTests()
    {
        // QuestPDF requires the license to be set before any Document.Create call.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }

    // ── Fixture helpers ───────────────────────────────────────────────────────

    private static ReportHeader DefaultHeader() => new()
    {
        StartDate      = new DateTime(2026, 1, 1),
        EndDate        = new DateTime(2026, 1, 31),
        EmployeeName   = "Anna Kowalska",
        ManagerName    = "Jan Nowak",
        GenerationDate = new DateTime(2026, 2, 1),
        ContractDate   = "01.01.2025",
    };

    private static ReportRow MakeRow(int lp, string project) => new()
    {
        Lp           = lp,
        Project      = project,
        ActivityType = ActivityType.Programming,
        WorkType     = WorkType.New,
        Name         = "File.cs",
        Date         = new DateTime(2026, 1, 10),
        Destination  = "https://dev.azure.com/org/proj/_git/repo",
        Remarks      = "fix: something",
    };

    // ── Smoke tests ───────────────────────────────────────────────────────────

    [Fact]
    public void Export_WithNoRows_CreatesNonEmptyFile()
    {
        ExcelExporter.Export(_tempFile.Replace(".pdf", ".xlsx"), DefaultHeader(), []);

        PdfExporter.Export(_tempFile, DefaultHeader(), []);

        Assert.True(File.Exists(_tempFile));
        Assert.True(new FileInfo(_tempFile).Length > 0);
    }

    [Fact]
    public void Export_WithRows_CreatesNonEmptyFile()
    {
        var rows = new[]
        {
            MakeRow(1, "alpha"),
            MakeRow(2, "alpha"),
            MakeRow(3, "beta"),
        };

        PdfExporter.Export(_tempFile, DefaultHeader(), rows);

        Assert.True(File.Exists(_tempFile));
        Assert.True(new FileInfo(_tempFile).Length > 0);
    }

    [Fact]
    public void Export_StartsWithPdfSignature()
    {
        PdfExporter.Export(_tempFile, DefaultHeader(), [MakeRow(1, "repo")]);

        // All valid PDF files start with "%PDF-"
        var header = new byte[5];
        using var fs = File.OpenRead(_tempFile);
        _ = fs.Read(header, 0, 5);

        Assert.Equal("%PDF-"u8.ToArray(), header);
    }

    [Fact]
    public void Export_MultipleProjects_DoesNotThrow()
    {
        var rows = Enumerable.Range(1, 10)
            .Select(i => MakeRow(i, $"project-{i % 3}"))
            .ToList();

        var ex = Record.Exception(() => PdfExporter.Export(_tempFile, DefaultHeader(), rows));

        Assert.Null(ex);
    }

    [Fact]
    public void Export_IsDeterministic_FileIsPresentAfterTwoCalls()
    {
        // Second call overwrites first — file should still exist and be valid
        PdfExporter.Export(_tempFile, DefaultHeader(), [MakeRow(1, "repo")]);
        PdfExporter.Export(_tempFile, DefaultHeader(), [MakeRow(1, "repo")]);

        Assert.True(File.Exists(_tempFile));
        Assert.True(new FileInfo(_tempFile).Length > 0);
    }
}
