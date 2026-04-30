using KUPer2.Services;

namespace KUPer2.Tests;

/// <summary>
/// Tests for <see cref="AzureDevOpsException"/> covering <see cref="AzureDevOpsException.FromStatusCode"/>
/// message mapping and the <see cref="AzureDevOpsException.StatusCode"/> property.
/// </summary>
public class AzureDevOpsExceptionTests
{
    private const string SampleUrl = "https://dev.azure.com/org/proj/_apis/git/repositories/repo/commits/abc/changes";

    // ── StatusCode property ───────────────────────────────────────────────────

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(400)]
    public void StatusCode_IsSetToPassedValue(int code)
    {
        var ex = AzureDevOpsException.FromStatusCode(code, SampleUrl);

        Assert.Equal(code, ex.StatusCode);
    }

    // ── Known status code messages ────────────────────────────────────────────

    [Fact]
    public void FromStatusCode_401_ContainsPATHint()
    {
        var ex = AzureDevOpsException.FromStatusCode(401, SampleUrl);

        Assert.Contains("Personal Access Token", ex.Message);
    }

    [Fact]
    public void FromStatusCode_403_ContainsScopeHint()
    {
        var ex = AzureDevOpsException.FromStatusCode(403, SampleUrl);

        Assert.Contains("Code (Read)", ex.Message);
    }

    [Fact]
    public void FromStatusCode_404_ContainsUrl()
    {
        var ex = AzureDevOpsException.FromStatusCode(404, SampleUrl);

        Assert.Contains(SampleUrl, ex.Message);
    }

    [Fact]
    public void FromStatusCode_429_ContainsRateLimitText()
    {
        var ex = AzureDevOpsException.FromStatusCode(429, SampleUrl);

        Assert.Contains("rate limit", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(504)]
    public void FromStatusCode_5xx_ContainsServerErrorText(int code)
    {
        var ex = AzureDevOpsException.FromStatusCode(code, SampleUrl);

        Assert.Contains("server error", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ── Unknown / fallback codes ──────────────────────────────────────────────

    [Theory]
    [InlineData(400)]
    [InlineData(409)]
    [InlineData(422)]
    public void FromStatusCode_Unknown_ContainsCodeAndUrl(int code)
    {
        var ex = AzureDevOpsException.FromStatusCode(code, SampleUrl);

        Assert.Contains(code.ToString(), ex.Message);
        Assert.Contains(SampleUrl, ex.Message);
    }

    // ── Exception hierarchy ───────────────────────────────────────────────────

    [Fact]
    public void IsException()
    {
        var ex = AzureDevOpsException.FromStatusCode(401, SampleUrl);

        Assert.IsAssignableFrom<Exception>(ex);
    }
}
