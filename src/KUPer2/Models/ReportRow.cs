namespace KUPer2.Models;

public class ReportRow
{
    public int Lp { get; set; }
    public string Project { get; set; } = string.Empty;       // repository name
    public ActivityType ActivityType { get; set; }
    public WorkType WorkType { get; set; }                     // New / Existing
    public string Name { get; set; } = string.Empty;          // bare filename
    public DateTime Date { get; set; }                         // commit author date
    public string Destination { get; set; } = string.Empty;   // Azure DevOps web URL
    public string Remarks { get; set; } = string.Empty;        // commit message excerpt
}
