namespace KUPer2.Models;

public class AppConfig
{
    // Azure DevOps connection
    public string Organization { get; set; } = string.Empty;
    public string Project { get; set; } = string.Empty;
    public List<string> Repositories { get; set; } = [];
    public byte[]? PatEncrypted { get; set; }    // DPAPI-encrypted

    // Filtering
    public List<string> UserEmailAliases { get; set; } = [];

    /// <summary>
    /// When non-empty, only commits reachable from these branch names are fetched.
    /// Prevents cross-branch duplicates caused by rebasing / cherry-picking.
    /// Leave empty to fetch from all branches (legacy behaviour).
    /// </summary>
    public List<string> IncludedBranches { get; set; } = [];

    public List<string> ExcludedExtensions { get; set; } =
    [
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".svg",
        ".zip", ".tar", ".gz", ".7z",
        ".dll", ".exe", ".pdb",
        ".lock", ".sum",
        ".json", ".sln"
    ];
    public bool IncludeDeletedFiles { get; set; } = false;

    // Report identity
    public string EmployeeName { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public string ContractDate { get; set; } = string.Empty;   // "dd.MM.yyyy"

    // Extension → ActivityType mapping (extension key includes leading dot, lower-case)
    public Dictionary<string, string> ExtensionMapping { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        // Programming
        [".cs"]     = nameof(ActivityType.Programming),
        [".vb"]     = nameof(ActivityType.Programming),
        [".fs"]     = nameof(ActivityType.Programming),
        [".ts"]     = nameof(ActivityType.Programming),
        [".js"]     = nameof(ActivityType.Programming),
        [".tsx"]    = nameof(ActivityType.Programming),
        [".jsx"]    = nameof(ActivityType.Programming),
        [".html"]   = nameof(ActivityType.Programming),
        [".cshtml"] = nameof(ActivityType.Programming),
        [".razor"]  = nameof(ActivityType.Programming),
        [".scss"]   = nameof(ActivityType.Programming),
        [".css"]    = nameof(ActivityType.Programming),
        [".py"]     = nameof(ActivityType.Programming),
        [".cpp"]    = nameof(ActivityType.Programming),
        [".c"]      = nameof(ActivityType.Programming),
        [".h"]      = nameof(ActivityType.Programming),
        [".java"]   = nameof(ActivityType.Programming),
        [".go"]     = nameof(ActivityType.Programming),
        [".rs"]     = nameof(ActivityType.Programming),
        [".php"]    = nameof(ActivityType.Programming),
        [".rb"]     = nameof(ActivityType.Programming),
        [".swift"]  = nameof(ActivityType.Programming),
        [".kt"]     = nameof(ActivityType.Programming),
        [".dart"]   = nameof(ActivityType.Programming),
        [".proto"]  = nameof(ActivityType.Programming),
        [".csproj"]  = nameof(ActivityType.Programming),
        [".yaml"]  = nameof(ActivityType.Programming),
        // Documentation
        [".md"]     = nameof(ActivityType.Documentation),
        [".txt"]    = nameof(ActivityType.Documentation),
        [".docx"]   = nameof(ActivityType.Documentation),
        [".doc"]    = nameof(ActivityType.Documentation),
        [".pdf"]    = nameof(ActivityType.Documentation),
        [".rst"]    = nameof(ActivityType.Documentation),
        [".adoc"]   = nameof(ActivityType.Documentation),
    };

    // Last used date
    public int LastYear { get; set; } = DateTime.Today.Year;
    public int LastMonth { get; set; } = DateTime.Today.Month;
}
