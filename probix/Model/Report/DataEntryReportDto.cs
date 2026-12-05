namespace ProBix.Model.Report
{
    public class DataEntryReportDto
    {
        public string? User { get; set; }
        public int? BranchId { get; set; }
        public DateTime? ReportDate { get; set; }
        
        public int TotalEntry { get; set; }
    }
}
