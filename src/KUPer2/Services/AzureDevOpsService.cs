using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KUPer2.Models;
using Serilog;

namespace KUPer2.Services;

// ── Azure DevOps response DTOs ────────────────────────────────────────────────

file record CommitListResponse(
    [property: JsonPropertyName("value")] List<CommitRef>? Value,
    [property: JsonPropertyName("count")] int Count);

file record CommitRef(
    [property: JsonPropertyName("commitId")]  string CommitId,
    [property: JsonPropertyName("comment")]   string Comment,
    [property: JsonPropertyName("author")]    CommitIdentity Author);

file record CommitIdentity(
    [property: JsonPropertyName("name")]  string Name,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("date")]  DateTime Date);

file record CommitChangesResponse(
    [property: JsonPropertyName("changes")] List<CommitChange>? Changes);

file record CommitChange(
    [property: JsonPropertyName("item")]       ChangeItem Item,
    [property: JsonPropertyName("changeType")] string ChangeType);

file record ChangeItem(
    [property: JsonPropertyName("path")]      string Path,
    [property: JsonPropertyName("gitObjectType")] string? GitObjectType);

// ── Public model returned by the service ─────────────────────────────────────

public record CommitInfo(
    string CommitId,
    string Comment,
    DateTime AuthorDate,
    string Repository);

public record CommitFileChange(
    string FilePath,
    string ChangeType,    // add | edit | rename | delete | merge
    string CommitId,
    string Repository);

// ── Service ───────────────────────────────────────────────────────────────────

public class AzureDevOpsService : IDisposable
{
    private readonly HttpClient _http;
    private readonly string _organization;
    private readonly string _project;
    private readonly AppConfig _config;
    private static readonly JsonSerializerOptions JsonOpts =
        new() { PropertyNameCaseInsensitive = true };

    private const int PageSize = 1000;

    public AzureDevOpsService(AppConfig config, string pat)
        : this(config, pat, new HttpClient()) { }

    /// <summary>For unit testing — injects a pre-configured <see cref="HttpClient"/>.</summary>
    internal AzureDevOpsService(AppConfig config, string pat, HttpClient httpClient)
    {
        _config       = config;
        _organization = config.Organization;
        _project      = Uri.EscapeDataString(config.Project);

        _http = httpClient;
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.ASCII.GetBytes($":{pat}")));
        _http.DefaultRequestHeaders.Accept
            .Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _http.Timeout = TimeSpan.FromSeconds(60);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Fetches all commits across all aliases for the given repository and date range.
    /// Commits from multiple aliases are deduplicated by commitId.
    /// </summary>
    public async Task<IReadOnlyList<CommitInfo>> GetCommitsAsync(
        string repository,
        DateTime from,
        DateTime to,
        IEnumerable<string> aliases,
        CancellationToken ct = default)
    {
        var seen = new Dictionary<string, CommitInfo>(StringComparer.OrdinalIgnoreCase);

        // If branch filters are configured, query each branch × alias combination.
        // This scopes the history to commits reachable from those branches only,
        // which eliminates duplicates introduced by rebasing / cherry-picking.
        var branches = _config.IncludedBranches.Count > 0
            ? _config.IncludedBranches
            : (IEnumerable<string>)[null!];   // null → no branch filter (fetch all)

        foreach (var alias in aliases)
        {
            foreach (var branch in branches)
            {
                var page    = await FetchCommitsForAliasAsync(repository, from, to, alias, branch, ct);
                int fetched = page.Count;
                foreach (var c in page)
                    seen.TryAdd(c.CommitId, c);

                Log.Debug("GetCommits repo={Repo} alias={Alias} branch={Branch} fetched={Fetched}",
                    repository, alias, branch ?? "(all)", fetched);
            }
        }

        Log.Information("GetCommits repo={Repo} totalUnique={Count}", repository, seen.Count);
        return seen.Values.ToList();
    }

    /// <summary>
    /// Fetches the list of changed files for a specific commit.
    /// Returns only blob (file) changes, skipping tree/folder entries.
    /// </summary>
    public async Task<IReadOnlyList<CommitFileChange>> GetCommitChangesAsync(
        string repository,
        string commitId,
        CancellationToken ct = default)
    {
        var repo = Uri.EscapeDataString(repository);
        var url  = $"https://dev.azure.com/{_organization}/{_project}" +
                   $"/_apis/git/repositories/{repo}/commits/{commitId}/changes" +
                   $"?api-version=7.1";

        var resp = await _http.GetAsync(url, ct);

        if (!resp.IsSuccessStatusCode)
        {
            Log.Warning("GetCommitChanges {Status} for commit {CommitId}: {Url}",
                (int)resp.StatusCode, commitId, url);
            throw AzureDevOpsException.FromStatusCode((int)resp.StatusCode, url);
        }

        var body    = await resp.Content.ReadAsStringAsync(ct);
        var payload = JsonSerializer.Deserialize<CommitChangesResponse>(body, JsonOpts);
        var changes = payload?.Changes ?? [];

        var result = changes
            .Where(c => c.Item?.GitObjectType?.Equals("blob", StringComparison.OrdinalIgnoreCase) != false)
            .Select(c => new CommitFileChange(
                FilePath:   c.Item.Path,
                ChangeType: c.ChangeType.ToLowerInvariant(),
                CommitId:   commitId,
                Repository: repository))
            .ToList();

        Log.Debug("GetCommitChanges commitId={CommitId} changes={Count}", commitId, result.Count);
        return result;
    }

    /// <summary>Builds the Azure DevOps web URL for a file at a specific commit.</summary>
    public string BuildFileUrl(string repository, string filePath, string commitId)
    {
        var repo     = Uri.EscapeDataString(repository);
        var pathEnc  = Uri.EscapeDataString(filePath);
        return $"https://dev.azure.com/{_organization}/{_project}" +
               $"/_git/{repo}?path={pathEnc}&version=GC{commitId}";
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task<List<CommitInfo>> FetchCommitsForAliasAsync(
        string repository, DateTime from, DateTime to,
        string alias, string? branch, CancellationToken ct)
    {
        var all  = new List<CommitInfo>();
        int skip = 0;
        var repo = Uri.EscapeDataString(repository);

        while (true)
        {
            // Azure DevOps expects ISO 8601 with timezone
            var fromStr = from.ToString("yyyy-MM-ddTHH:mm:ssZ");
            var toStr   = to.ToString("yyyy-MM-ddTHH:mm:ssZ");

            var url = $"https://dev.azure.com/{_organization}/{_project}" +
                      $"/_apis/git/repositories/{repo}/commits" +
                      $"?searchCriteria.fromDate={Uri.EscapeDataString(fromStr)}" +
                      $"&searchCriteria.toDate={Uri.EscapeDataString(toStr)}" +
                      $"&searchCriteria.author={Uri.EscapeDataString(alias)}" +
                      (branch is not null
                          ? $"&searchCriteria.itemVersion.version={Uri.EscapeDataString(branch)}&searchCriteria.itemVersion.versionType=Branch"
                          : string.Empty) +
                      $"&$top={PageSize}&$skip={skip}&api-version=7.1";

            Log.Debug("FetchCommits GET {Url}", url);

            var resp = await _http.GetAsync(url, ct);

            if (!resp.IsSuccessStatusCode)
            {
                // 404 with a branch filter simply means this repo doesn't have that
                // branch — treat as no commits rather than a fatal error.
                if ((int)resp.StatusCode == 404 && branch is not null)
                {
                    Log.Debug("FetchCommits branch={Branch} not found in repo={Repo}, skipping",
                        branch, repository);
                    return all;
                }

                Log.Warning("FetchCommits {Status}: {Url}", (int)resp.StatusCode, url);
                throw AzureDevOpsException.FromStatusCode((int)resp.StatusCode, url);
            }

            var body    = await resp.Content.ReadAsStringAsync(ct);
            var payload = JsonSerializer.Deserialize<CommitListResponse>(body, JsonOpts);
            var page    = payload?.Value ?? [];

            foreach (var c in page)
                all.Add(new CommitInfo(c.CommitId, c.Comment, c.Author.Date, repository));

            if (page.Count < PageSize)
                break;

            skip += PageSize;
        }

        return all;
    }

    public void Dispose() => _http.Dispose();
}
