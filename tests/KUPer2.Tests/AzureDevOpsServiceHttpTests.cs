using System.Net;
using System.Text;
using KUPer2.Models;
using KUPer2.Services;

namespace KUPer2.Tests;

/// <summary>
/// Tests for <see cref="AzureDevOpsService"/> HTTP methods using a fake
/// <see cref="HttpMessageHandler"/> — no real network calls.
/// </summary>
public class AzureDevOpsServiceHttpTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Returns an HttpClient whose handler always responds with the given status and body.</summary>
    private static HttpClient FakeClient(HttpStatusCode status, string body = "")
    {
        var handler = new FakeHttpHandler(status, body);
        return new HttpClient(handler);
    }

    private static AzureDevOpsService MakeService(HttpStatusCode status, string body = "")
    {
        var cfg = new AppConfig { Organization = "org", Project = "proj" };
        return new AzureDevOpsService(cfg, "dummy-pat", FakeClient(status, body));
    }

    // ── GetCommitChangesAsync — happy path ───────────────────────────────────

    [Fact]
    public async Task GetCommitChangesAsync_ReturnsFileChanges()
    {
        const string json = """
            {
              "changes": [
                {
                  "item": { "path": "/src/Foo.cs", "gitObjectType": "blob" },
                  "changeType": "edit"
                },
                {
                  "item": { "path": "/src/Bar.cs", "gitObjectType": "blob" },
                  "changeType": "add"
                }
              ]
            }
            """;

        using var svc = MakeService(HttpStatusCode.OK, json);

        var result = await svc.GetCommitChangesAsync("repo", "abc123");

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.FilePath == "/src/Foo.cs" && c.ChangeType == "edit");
        Assert.Contains(result, c => c.FilePath == "/src/Bar.cs" && c.ChangeType == "add");
    }

    [Fact]
    public async Task GetCommitChangesAsync_MapsRepositoryAndCommitId()
    {
        const string json = """
            {
              "changes": [
                { "item": { "path": "/src/File.cs", "gitObjectType": "blob" }, "changeType": "edit" }
              ]
            }
            """;

        using var svc = MakeService(HttpStatusCode.OK, json);

        var result = await svc.GetCommitChangesAsync("my-repo", "deadbeef");

        Assert.Single(result);
        Assert.Equal("my-repo", result[0].Repository);
        Assert.Equal("deadbeef", result[0].CommitId);
    }

    [Fact]
    public async Task GetCommitChangesAsync_NormalizesChangeTypeToLowerCase()
    {
        const string json = """
            {
              "changes": [
                { "item": { "path": "/src/File.cs", "gitObjectType": "blob" }, "changeType": "Edit" }
              ]
            }
            """;

        using var svc = MakeService(HttpStatusCode.OK, json);

        var result = await svc.GetCommitChangesAsync("repo", "abc123");

        Assert.Equal("edit", result[0].ChangeType);
    }

    // ── GetCommitChangesAsync — blob filtering ────────────────────────────────

    [Fact]
    public async Task GetCommitChangesAsync_ExcludesTreeEntries()
    {
        const string json = """
            {
              "changes": [
                { "item": { "path": "/src",        "gitObjectType": "tree" }, "changeType": "edit" },
                { "item": { "path": "/src/File.cs", "gitObjectType": "blob" }, "changeType": "add" }
              ]
            }
            """;

        using var svc = MakeService(HttpStatusCode.OK, json);

        var result = await svc.GetCommitChangesAsync("repo", "abc123");

        Assert.Single(result);
        Assert.Equal("/src/File.cs", result[0].FilePath);
    }

    [Fact]
    public async Task GetCommitChangesAsync_EmptyChanges_ReturnsEmptyList()
    {
        const string json = """{ "changes": [] }""";

        using var svc = MakeService(HttpStatusCode.OK, json);

        var result = await svc.GetCommitChangesAsync("repo", "abc123");

        Assert.Empty(result);
    }

    // ── GetCommitChangesAsync — error responses ───────────────────────────────

    [Fact]
    public async Task GetCommitChangesAsync_401_ThrowsAzureDevOpsException()
    {
        using var svc = MakeService(HttpStatusCode.Unauthorized);

        var ex = await Assert.ThrowsAsync<AzureDevOpsException>(
            () => svc.GetCommitChangesAsync("repo", "abc123"));

        Assert.Equal(401, ex.StatusCode);
    }

    [Fact]
    public async Task GetCommitChangesAsync_403_ThrowsAzureDevOpsException()
    {
        using var svc = MakeService(HttpStatusCode.Forbidden);

        var ex = await Assert.ThrowsAsync<AzureDevOpsException>(
            () => svc.GetCommitChangesAsync("repo", "abc123"));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task GetCommitChangesAsync_500_ThrowsAzureDevOpsException()
    {
        using var svc = MakeService(HttpStatusCode.InternalServerError);

        var ex = await Assert.ThrowsAsync<AzureDevOpsException>(
            () => svc.GetCommitChangesAsync("repo", "abc123"));

        Assert.Equal(500, ex.StatusCode);
    }

    // ── GetCommitsAsync — deduplication ──────────────────────────────────────

    [Fact]
    public async Task GetCommitsAsync_DeduplicatesCommitsAcrossAliases()
    {
        // Both aliases return the same commitId — should appear only once in the result
        const string json = """
            {
              "value": [
                {
                  "commitId": "same-id",
                  "comment": "fix: thing",
                  "author": { "name": "Dev", "email": "dev@example.com", "date": "2026-01-15T12:00:00Z" }
                }
              ],
              "count": 1
            }
            """;

        var cfg = new AppConfig { Organization = "org", Project = "proj" };
        // Use a handler that always returns the same commit regardless of query params
        using var svc = new AzureDevOpsService(cfg, "dummy-pat", FakeClient(HttpStatusCode.OK, json));

        var from = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to   = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc);

        var result = await svc.GetCommitsAsync("repo", from, to, ["alias1", "alias2"]);

        Assert.Single(result);
        Assert.Equal("same-id", result[0].CommitId);
    }

    [Fact]
    public async Task GetCommitsAsync_401_ThrowsAzureDevOpsException()
    {
        using var svc = MakeService(HttpStatusCode.Unauthorized);

        var from = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to   = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc);

        var ex = await Assert.ThrowsAsync<AzureDevOpsException>(
            () => svc.GetCommitsAsync("repo", from, to, ["alias1"]));

        Assert.Equal(401, ex.StatusCode);
    }
}

// ── Fake handler ──────────────────────────────────────────────────────────────

file sealed class FakeHttpHandler(HttpStatusCode status, string body) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        return Task.FromResult(response);
    }
}
