using KUPer2.Models;
using KUPer2.Services;

namespace KUPer2.Tests;

/// <summary>
/// Tests for <see cref="AzureDevOpsService.BuildFileUrl"/> — pure URL construction, no HTTP calls.
/// </summary>
public class AzureDevOpsServiceUrlTests
{
    private static AzureDevOpsService MakeService(string org, string project)
    {
        var cfg = new AppConfig { Organization = org, Project = project };
        return new AzureDevOpsService(cfg, "dummy-pat");
    }

    // ── Structure of the returned URL ────────────────────────────────────────

    [Fact]
    public void BuildFileUrl_ContainsOrganization()
    {
        using var svc = MakeService("my-org", "my-proj");

        var url = svc.BuildFileUrl("repo", "/src/File.cs", "abc123");

        Assert.Contains("my-org", url);
    }

    [Fact]
    public void BuildFileUrl_ContainsProject()
    {
        using var svc = MakeService("org", "my-project");

        var url = svc.BuildFileUrl("repo", "/src/File.cs", "abc123");

        Assert.Contains("my-project", url);
    }

    [Fact]
    public void BuildFileUrl_ContainsRepository()
    {
        using var svc = MakeService("org", "proj");

        var url = svc.BuildFileUrl("my-repo", "/src/File.cs", "abc123");

        Assert.Contains("my-repo", url);
    }

    [Fact]
    public void BuildFileUrl_ContainsCommitId_AsVersionParam()
    {
        using var svc = MakeService("org", "proj");

        var url = svc.BuildFileUrl("repo", "/src/File.cs", "deadbeef");

        Assert.Contains("GCdeadbeef", url);
    }

    [Fact]
    public void BuildFileUrl_StartsWithAzureDevOpsBase()
    {
        using var svc = MakeService("org", "proj");

        var url = svc.BuildFileUrl("repo", "/src/File.cs", "abc123");

        Assert.StartsWith("https://dev.azure.com/", url);
    }

    // ── Encoding ──────────────────────────────────────────────────────────────

    [Fact]
    public void BuildFileUrl_EncodesRepoNameWithSpaces()
    {
        using var svc = MakeService("org", "proj");

        var url = svc.BuildFileUrl("my repo", "/src/File.cs", "abc123");

        Assert.Contains("my%20repo", url);
        Assert.DoesNotContain("my repo", url);
    }

    [Fact]
    public void BuildFileUrl_EncodesProjectNameWithSpaces()
    {
        using var svc = MakeService("org", "my project");

        var url = svc.BuildFileUrl("repo", "/src/File.cs", "abc123");

        // Project is encoded in the constructor; ensure it appears encoded in the URL
        Assert.Contains("my%20project", url);
        Assert.DoesNotContain("my project", url);
    }

    [Fact]
    public void BuildFileUrl_EncodesFilePathWithSpaces()
    {
        using var svc = MakeService("org", "proj");

        var url = svc.BuildFileUrl("repo", "/src/my file.cs", "abc123");

        Assert.Contains("my%20file.cs", url);
        Assert.DoesNotContain("my file.cs", url);
    }

    [Fact]
    public void BuildFileUrl_EncodesFilePathWithHash()
    {
        using var svc = MakeService("org", "proj");

        var url = svc.BuildFileUrl("repo", "/src/C#/File.cs", "abc123");

        Assert.Contains("C%23", url);
    }

    // ── Determinism ───────────────────────────────────────────────────────────

    [Fact]
    public void BuildFileUrl_IsDeterministic()
    {
        using var svc = MakeService("org", "proj");

        var url1 = svc.BuildFileUrl("repo", "/src/File.cs", "abc123");
        var url2 = svc.BuildFileUrl("repo", "/src/File.cs", "abc123");

        Assert.Equal(url1, url2);
    }
}
