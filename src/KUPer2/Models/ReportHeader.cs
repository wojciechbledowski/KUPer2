namespace KUPer2.Models;

public class ReportHeader
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public DateTime GenerationDate { get; set; }
    public string ContractDate { get; set; } = string.Empty;
}
