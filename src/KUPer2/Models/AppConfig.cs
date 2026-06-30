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

    // Output file name template
    // Supported variables: {EmployeeName}, {ManagerName}, {Year}, {Month}
    // {Month} is always zero-padded (e.g. 02). Extension is appended automatically.
    public string FileNameTemplate { get; set; } = "rejestr_{EmployeeName}_{Year}_{Month}";

    public static string ResolveFileNameTemplate(string template, string employeeName, string managerName, int year, int month)
    {
        var name      = string.IsNullOrWhiteSpace(employeeName) ? "report" : employeeName.Replace(" ", "_");
        var mgr       = string.IsNullOrWhiteSpace(managerName)  ? ""       : managerName.Replace(" ", "_");
        var (firstName, lastName)   = SplitName(employeeName);
        var (mgrFirst, mgrLast)     = SplitName(managerName);
        return template
            .Replace("{EmployeeName}",    name,                StringComparison.OrdinalIgnoreCase)
            .Replace("{FirstName}",       firstName,           StringComparison.OrdinalIgnoreCase)
            .Replace("{LastName}",        lastName,            StringComparison.OrdinalIgnoreCase)
            .Replace("{ManagerName}",     mgr,                 StringComparison.OrdinalIgnoreCase)
            .Replace("{ManagerFirstName}", mgrFirst,           StringComparison.OrdinalIgnoreCase)
            .Replace("{ManagerLastName}",  mgrLast,            StringComparison.OrdinalIgnoreCase)
            .Replace("{Year}",            year.ToString(),      StringComparison.OrdinalIgnoreCase)
            .Replace("{Month}",           month.ToString("D2"), StringComparison.OrdinalIgnoreCase);
    }

    // Splits "Firstname Lastname" → ("Firstname", "Lastname").
    // If only one word, first name is that word and last name is empty.
    private static (string First, string Last) SplitName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return ("", "");
        var idx = fullName.IndexOf(' ');
        if (idx < 0) return (fullName, "");
        return (fullName[..idx], fullName[(idx + 1)..]);
    }

    // Last used date
    public int LastYear { get; set; } = DateTime.Today.Year;
    public int LastMonth { get; set; } = DateTime.Today.Month;
}
