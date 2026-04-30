using KUPer2.Models;
using KUPer2.Services;

namespace KUPer2.Tests;

/// <summary>
/// Tests for <see cref="CommitProcessor"/> covering extension mapping,
/// test-file pattern detection, WorkType, deleted-file filtering,
/// sorting, and Lp. assignment.
/// </summary>
public class CommitProcessorTests
{
    // ── Test fixture helpers ──────────────────────────────────────────────────

    private static AppConfig DefaultConfig() => new()
    {
        Organization = "org",
        Project = "proj",
        Repositories = ["repo1"],
        IncludeDeletedFiles = false,
        ExcludedExtensions = [".png", ".zip"],
        ExtensionMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".cs"]  = nameof(ActivityType.Programming),
            [".md"]  = nameof(ActivityType.Documentation),
            [".ts"]  = nameof(ActivityType.Programming),
        }
    };

    /// <summary>
    /// Creates a real AzureDevOpsService with a dummy PAT (no HTTP calls made in tests).
    /// </summary>
    private static AzureDevOpsService DummyService(AppConfig? cfg = null)
        => new(cfg ?? DefaultConfig(), "dummy-pat");

    private static CommitInfo Commit(string id, string repo = "repo1", string comment = "fix: something")
        => new(id, comment, new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc), repo);

    private static CommitFileChange Change(string path, string changeType, string commitId, string repo = "repo1")
        => new(path, changeType, commitId, repo);

    private static ILookup<(string Repo, string CommitId), CommitFileChange> ToLookup(
        IEnumerable<CommitFileChange> changes)
        => changes.ToLookup(c => (c.Repository, c.CommitId));

    private readonly CommitProcessor _processor = new();

    // ── ActivityType detection ────────────────────────────────────────────────

    [Theory]
    [InlineData("Program.cs",       ActivityType.Programming)]
    [InlineData("ReadMe.md",        ActivityType.Documentation)]
    [InlineData("App.ts",           ActivityType.Programming)]
    [InlineData("deploy.yaml",      ActivityType.Other)]
    public void DeterminesActivityType_FromExtensionMap(string fileName, ActivityType expected)
    {
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change($"/src/{fileName}", "edit", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Single(rows);
        Assert.Equal(expected, rows[0].ActivityType);
    }

    [Theory]
    [InlineData("UserServiceTests.cs")]
    [InlineData("UserServiceTest.cs")]
    [InlineData("login.spec.ts")]
    [InlineData("login.test.ts")]
    [InlineData("login.spec.js")]
    [InlineData("login.test.js")]
    [InlineData("handler_test.go")]
    public void DeterminesActivityType_TestPatternTakesPriorityOverExtension(string fileName)
    {
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change($"/tests/{fileName}", "add", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Single(rows);
        Assert.Equal(ActivityType.AutomationTests, rows[0].ActivityType);
    }

    // ── WorkType mapping ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("add",    WorkType.New)]
    [InlineData("edit",   WorkType.Existing)]
    [InlineData("rename", WorkType.Existing)]
    public void DeterminesWorkType_FromChangeType(string changeType, WorkType expected)
    {
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change("/src/Foo.cs", changeType, "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Single(rows);
        Assert.Equal(expected, rows[0].WorkType);
    }

    // ── Excluded extensions ───────────────────────────────────────────────────

    [Theory]
    [InlineData(".png")]
    [InlineData(".zip")]
    public void ExcludesFiles_WithConfiguredExtensions(string ext)
    {
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change($"/assets/image{ext}", "add", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Empty(rows);
    }

    // ── Deleted file filtering ────────────────────────────────────────────────

    [Fact]
    public void SkipsDeleted_WhenIncludeDeletedFalse()
    {
        var cfg = DefaultConfig();
        cfg.IncludeDeletedFiles = false;
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change("/src/Old.cs", "delete", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), cfg, DummyService(cfg));

        Assert.Empty(rows);
    }

    [Fact]
    public void IncludesDeleted_WhenIncludeDeletedTrue()
    {
        var cfg = DefaultConfig();
        cfg.IncludeDeletedFiles = true;
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change("/src/Old.cs", "delete", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), cfg, DummyService(cfg));

        Assert.Single(rows);
    }

    // ── Merge changes skipped ─────────────────────────────────────────────────

    [Fact]
    public void SkipsMerge_Changes()
    {
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change("/src/Foo.cs", "merge", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Empty(rows);
    }

    // ── Sorting & Lp. assignment ──────────────────────────────────────────────

    [Fact]
    public void SortsRows_ByProjectThenDate_AndAssignsLp()
    {
        var commits = new[]
        {
            new CommitInfo("c1", "fix", new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), "beta"),
            new CommitInfo("c2", "feat", new DateTime(2026, 1, 05, 0, 0, 0, DateTimeKind.Utc), "alpha"),
            new CommitInfo("c3", "chore", new DateTime(2026, 1, 20, 0, 0, 0, DateTimeKind.Utc), "alpha"),
        };
        var changes = new[]
        {
            Change("/src/B.cs", "edit", "c1", "beta"),
            Change("/src/A1.cs", "add",  "c2", "alpha"),
            Change("/src/A2.cs", "edit", "c3", "alpha"),
        };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Equal(3, rows.Count);
        // alpha comes before beta
        Assert.Equal("alpha", rows[0].Project);
        Assert.Equal("alpha", rows[1].Project);
        Assert.Equal("beta",  rows[2].Project);
        // Within alpha: earlier date first
        Assert.True(rows[0].Date < rows[1].Date);
        // Lp. is sequential from 1
        Assert.Equal(1, rows[0].Lp);
        Assert.Equal(2, rows[1].Lp);
        Assert.Equal(3, rows[2].Lp);
    }

    // ── ReportRow fields ──────────────────────────────────────────────────────

    [Fact]
    public void PopulatesName_AsBareFilename()
    {
        var commits = new[] { Commit("c1") };
        var changes = new[] { Change("/deeply/nested/path/MyFile.cs", "add", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Equal("MyFile.cs", rows[0].Name);
    }

    [Fact]
    public void TruncatesRemarks_To200Chars()
    {
        var longComment = new string('x', 300);
        var commits = new[] { new CommitInfo("c1", longComment, DateTime.UtcNow, "repo1") };
        var changes = new[] { Change("/src/Foo.cs", "edit", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Equal(200, rows[0].Remarks.Length);
    }

    [Fact]
    public void UsesFirstLine_OfMultilineComment()
    {
        var commits = new[]
        {
            new CommitInfo("c1", "first line\nsecond line\nthird line", DateTime.UtcNow, "repo1")
        };
        var changes = new[] { Change("/src/Foo.cs", "edit", "c1") };

        var rows = _processor.Process(commits, ToLookup(changes), DefaultConfig(), DummyService());

        Assert.Equal("first line", rows[0].Remarks);
    }
}
