namespace KUPer2.Models;

public enum ActivityType
{
    Programming,
    Documentation,
    AutomationTests,
    Other
}

public enum WorkType
{
    New,       // Git change type: add
    Existing   // Git change type: edit / rename
}
