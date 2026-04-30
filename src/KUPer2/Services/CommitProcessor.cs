using System.Text.RegularExpressions;
using KUPer2.Models;
using Serilog;

namespace KUPer2.Services;

/// <summary>
/// Maps raw Azure DevOps commit + file-change data into sorted <see cref="ReportRow"/> list.
/// </summary>
public partial class CommitProcessor
{
    // Test-file patterns checked before the extension map
    private static readonly Regex[] TestPatterns =
    [
        TestFileRegex(),        // *Test.cs / *Tests.cs
        SpecTsRegex(),          // *.spec.ts / *.spec.js
        TestTsRegex(),          // *.test.ts / *.test.js
        GoTestRegex(),          // *_test.go
    ];

    [GeneratedRegex(@"[Tt]ests?\.cs$", RegexOptions.IgnoreCase)]
    private static partial Regex TestFileRegex();

    [GeneratedRegex(@"\.spec\.(ts|js)$", RegexOptions.IgnoreCase)]
    private static partial Regex SpecTsRegex();

    [GeneratedRegex(@"\.test\.(ts|js)$", RegexOptions.IgnoreCase)]
    private static partial Regex TestTsRegex();

    [GeneratedRegex(@"_test\.go$", RegexOptions.IgnoreCase)]
    private static partial Regex GoTestRegex();

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the final sorted, numbered list of <see cref="ReportRow"/> objects.
    /// </summary>
    /// <param name="commits">All commits (already deduplicated) for all repos.</param>
    /// <param name="changes">All file changes, keyed by (repo, commitId).</param>
    /// <param name="config">App configuration carrying mapping rules and filter settings.</param>
    /// <param name="azureService">Used to build web URLs per file.</param>
    public IReadOnlyList<ReportRow> Process(
        IEnumerable<CommitInfo> commits,
        ILookup<(string Repo, string CommitId), CommitFileChange> changes,
        AppConfig config,
        AzureDevOpsService azureService)
    {
        var rows = new List<ReportRow>();
        var excluded = new HashSet<string>(
            config.ExcludedExtensions.Select(e => e.ToLowerInvariant()),
            StringComparer.OrdinalIgnoreCase);

        // Deduplicates rows that represent the same logical change rewritten by a
        // rebase or cherry-pick (same project + file path + calendar day + message).
        var seen = new HashSet<(string Project, string FilePath, DateOnly Day, string Remarks)>(
            EqualityComparer<(string, string, DateOnly, string)>.Default);

        foreach (var commit in commits)
        {
            var fileChanges = changes[(commit.Repository, commit.CommitId)];

            foreach (var change in fileChanges)
            {
                var changeType = change.ChangeType.ToLowerInvariant();

                // Skip deleted files unless explicitly included
                if (changeType == "delete" && !config.IncludeDeletedFiles)
                    continue;

                // Skip merge pseudo-changes
                if (changeType == "merge")
                    continue;

                var ext = Path.GetExtension(change.FilePath).ToLowerInvariant();

                // Skip excluded extensions
                if (excluded.Contains(ext))
                    continue;

                var remarks = commit.Comment.Split('\n')[0].Trim();
                if (remarks.Length > 200)
                    remarks = remarks[..200];

                // Skip rows that are duplicates caused by rebasing / cherry-picking:
                // same file touched in multiple commits that carry the same message on the same day.
                var dedupeKey = (commit.Repository, change.FilePath, DateOnly.FromDateTime(commit.AuthorDate), remarks);
                if (!seen.Add(dedupeKey))
                {
                    Log.Debug("Skipping duplicate row (rebase/merge): repo={Repo} file={File} date={Date} msg={Msg}",
                        commit.Repository, change.FilePath, commit.AuthorDate.ToString("yyyy-MM-dd"), remarks);
                    continue;
                }

                var activityType = DetermineActivityType(change.FilePath, ext, config.ExtensionMapping);
                var workType     = DetermineWorkType(changeType);
                var url          = azureService.BuildFileUrl(commit.Repository, change.FilePath, change.CommitId);

                rows.Add(new ReportRow
                {
                    Project      = commit.Repository,
                    ActivityType = activityType,
                    WorkType     = workType,
                    Name         = Path.GetFileName(change.FilePath),
                    Date         = commit.AuthorDate,
                    Destination  = url,
                    Remarks      = remarks,
                });
            }
        }

        // Sort: project (alphabetical) → date (ascending)
        rows.Sort((a, b) =>
        {
            int cmp = string.Compare(a.Project, b.Project, StringComparison.OrdinalIgnoreCase);
            return cmp != 0 ? cmp : a.Date.CompareTo(b.Date);
        });

        // Assign sequential Lp.
        for (int i = 0; i < rows.Count; i++)
            rows[i].Lp = i + 1;

        Log.Information("CommitProcessor produced {Count} rows", rows.Count);
        return rows;
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private static ActivityType DetermineActivityType(
        string filePath,
        string ext,
        Dictionary<string, string> extensionMap)
    {
        // 1. Test filename patterns take priority
        foreach (var pattern in TestPatterns)
        {
            if (pattern.IsMatch(filePath))
                return ActivityType.AutomationTests;
        }

        // 2. Extension map lookup
        if (extensionMap.TryGetValue(ext, out var mapped))
        {
            if (Enum.TryParse<ActivityType>(mapped, ignoreCase: true, out var result))
                return result;
        }

        // 3. Fallback
        return ActivityType.Other;
    }

    private static WorkType DetermineWorkType(string changeType) =>
        changeType == "add" ? WorkType.New : WorkType.Existing;
}
