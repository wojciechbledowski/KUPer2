using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KUPer2.Models;

namespace KUPer2.Services;

/// <summary>
/// Loads and saves <see cref="AppConfig"/> to %APPDATA%\KUPer2\config.json.
/// The PAT is stored DPAPI-encrypted; all other fields are plain JSON.
/// </summary>
public static class ConfigService
{
    private static readonly string ConfigDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KUPer2");

    private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");

    /// <summary>Exposed for logging in Program.cs.</summary>
    public static string ConfigFilePath => ConfigPath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Public API ────────────────────────────────────────────────────────────

    public static AppConfig Load() => Load(ConfigPath);

    public static void Save(AppConfig config) => Save(config, ConfigPath);

    // ── Internal overloads (path-injectable for testing) ──────────────────────

    internal static AppConfig Load(string path)
    {
        if (!File.Exists(path))
            return new AppConfig();

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? new AppConfig();
        }
        catch
        {
            // Corrupt config — return defaults
            return new AppConfig();
        }
    }

    internal static void Save(AppConfig config, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(path, json);
    }

    // ── PAT helpers ───────────────────────────────────────────────────────────

    /// <summary>Encrypts a plain-text PAT using DPAPI (current user scope) and stores it in config.</summary>
    public static void SetPat(AppConfig config, string plainPat)
    {
        if (string.IsNullOrWhiteSpace(plainPat))
        {
            config.PatEncrypted = null;
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(plainPat);
        config.PatEncrypted = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
    }

    /// <summary>Decrypts and returns the plain-text PAT, or <c>null</c> if not set.</summary>
    public static string? GetPat(AppConfig config)
    {
        if (config.PatEncrypted is null or { Length: 0 })
            return null;

        try
        {
            var bytes = ProtectedData.Unprotect(config.PatEncrypted, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return null;
        }
    }
}
