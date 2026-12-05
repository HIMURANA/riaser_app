namespace ProBix.Model.Report
{
    public class FollowUpReportDto
    {
        public string? User { get; set; }
        public int? BranchId { get; set; }
        public DateTime? ReportDate { get; set; }

        public int Call { get; set; }
        public int Meeting { get; set; }
        public int Visit { get; set; }
        public int PictureVideo { get; set; }
        public int Other { get; set; }
    }
}
