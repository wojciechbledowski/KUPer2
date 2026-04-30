using KUPer2.Models;
using KUPer2.Services;

namespace KUPer2.Tests;

/// <summary>
/// Tests for <see cref="ConfigService"/> — PAT helpers and Load/Save round-trips.
/// </summary>
public class ConfigServiceTests
{
    // ── SetPat / GetPat round-trip ────────────────────────────────────────────

    [Fact]
    public void SetPat_ThenGetPat_ReturnsOriginalValue()
    {
        var cfg = new AppConfig();

        ConfigService.SetPat(cfg, "my-secret-pat");
        var result = ConfigService.GetPat(cfg);

        Assert.Equal("my-secret-pat", result);
    }

    [Fact]
    public void SetPat_ThenGetPat_RoundTrips_UnicodeValue()
    {
        var cfg = new AppConfig();

        ConfigService.SetPat(cfg, "pät-wïth-ünïcödé-çhàrs");
        var result = ConfigService.GetPat(cfg);

        Assert.Equal("pät-wïth-ünïcödé-çhàrs", result);
    }

    [Fact]
    public void SetPat_StoresEncryptedBytes_NotPlainText()
    {
        var cfg = new AppConfig();

        ConfigService.SetPat(cfg, "plain-text-pat");

        // The stored bytes must not equal the UTF-8 encoding of the original string
        var plainBytes = System.Text.Encoding.UTF8.GetBytes("plain-text-pat");
        Assert.NotEqual(plainBytes, cfg.PatEncrypted);
    }

    // ── SetPat — empty / whitespace input ────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void SetPat_EmptyOrWhitespace_SetsPatEncryptedToNull(string input)
    {
        var cfg = new AppConfig();
        cfg.PatEncrypted = [1, 2, 3]; // pre-existing value

        ConfigService.SetPat(cfg, input);

        Assert.Null(cfg.PatEncrypted);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SetPat_EmptyOrWhitespace_GetPatReturnsNull(string input)
    {
        var cfg = new AppConfig();

        ConfigService.SetPat(cfg, input);
        var result = ConfigService.GetPat(cfg);

        Assert.Null(result);
    }

    // ── GetPat — missing / empty PatEncrypted ─────────────────────────────────

    [Fact]
    public void GetPat_WhenPatEncryptedIsNull_ReturnsNull()
    {
        var cfg = new AppConfig { PatEncrypted = null };

        var result = ConfigService.GetPat(cfg);

        Assert.Null(result);
    }

    [Fact]
    public void GetPat_WhenPatEncryptedIsEmptyArray_ReturnsNull()
    {
        var cfg = new AppConfig { PatEncrypted = [] };

        var result = ConfigService.GetPat(cfg);

        Assert.Null(result);
    }

    // ── GetPat — corrupt data ─────────────────────────────────────────────────

    [Fact]
    public void GetPat_WhenPatEncryptedIsCorrupt_ReturnsNull()
    {
        var cfg = new AppConfig { PatEncrypted = [0x00, 0x01, 0x02, 0x03] };

        // Should not throw — catch block returns null
        var result = ConfigService.GetPat(cfg);

        Assert.Null(result);
    }

    // ── Overwrite behaviour ───────────────────────────────────────────────────

    [Fact]
    public void SetPat_Twice_SecondValueWins()
    {
        var cfg = new AppConfig();

        ConfigService.SetPat(cfg, "first-pat");
        ConfigService.SetPat(cfg, "second-pat");
        var result = ConfigService.GetPat(cfg);

        Assert.Equal("second-pat", result);
    }

    // ── Load — file does not exist ────────────────────────────────────────────

    [Fact]
    public void Load_WhenFileDoesNotExist_ReturnsDefaultConfig()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");

        var cfg = ConfigService.Load(path);

        Assert.NotNull(cfg);
        Assert.Equal(string.Empty, cfg.Organization);
        Assert.Equal(string.Empty, cfg.Project);
    }

    // ── Load — corrupt JSON ───────────────────────────────────────────────────

    [Fact]
    public void Load_WhenFileIsCorrupt_ReturnsDefaultConfig()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        File.WriteAllText(path, "{ not valid json !!!");
        try
        {
            var cfg = ConfigService.Load(path);

            Assert.NotNull(cfg);
            Assert.Equal(string.Empty, cfg.Organization);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // ── Save / Load round-trip ────────────────────────────────────────────────

    [Fact]
    public void SaveThenLoad_RoundTrips_StringFields()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var original = new AppConfig
            {
                Organization = "my-org",
                Project      = "my-project",
                EmployeeName = "Anna Kowalska",
                ManagerName  = "Jan Nowak",
                ContractDate = "01.01.2025",
            };

            ConfigService.Save(original, path);
            var loaded = ConfigService.Load(path);

            Assert.Equal("my-org",        loaded.Organization);
            Assert.Equal("my-project",    loaded.Project);
            Assert.Equal("Anna Kowalska", loaded.EmployeeName);
            Assert.Equal("Jan Nowak",     loaded.ManagerName);
            Assert.Equal("01.01.2025",    loaded.ContractDate);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveThenLoad_RoundTrips_ListFields()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var original = new AppConfig
            {
                Repositories       = ["repo1", "repo2"],
                UserEmailAliases   = ["dev@example.com"],
                ExcludedExtensions = [".png", ".zip"],
            };

            ConfigService.Save(original, path);
            var loaded = ConfigService.Load(path);

            Assert.Equal(["repo1", "repo2"],    loaded.Repositories);
            Assert.Equal(["dev@example.com"],   loaded.UserEmailAliases);
            Assert.Equal([".png", ".zip"],      loaded.ExcludedExtensions);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SaveThenLoad_RoundTrips_BooleanField()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var original = new AppConfig { IncludeDeletedFiles = true };

            ConfigService.Save(original, path);
            var loaded = ConfigService.Load(path);

            Assert.True(loaded.IncludeDeletedFiles);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Save_OmitsPatEncrypted_WhenNull()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var cfg = new AppConfig { Organization = "org", PatEncrypted = null };

            ConfigService.Save(cfg, path);
            var json = File.ReadAllText(path);

            Assert.DoesNotContain("PatEncrypted", json);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Save_CreatesDirectoryIfMissing()
    {
        var dir  = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var path = Path.Combine(dir, "config.json");
        try
        {
            ConfigService.Save(new AppConfig(), path);

            Assert.True(File.Exists(path));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void SaveThenLoad_RoundTrips_ExtensionMapping()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var original = new AppConfig();
            original.ExtensionMapping.Clear();
            original.ExtensionMapping[".cs"] = "Programming";
            original.ExtensionMapping[".md"] = "Documentation";

            ConfigService.Save(original, path);
            var loaded = ConfigService.Load(path);

            Assert.Equal("Programming",   loaded.ExtensionMapping[".cs"]);
            Assert.Equal("Documentation", loaded.ExtensionMapping[".md"]);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
