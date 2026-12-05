namespace ProBix.Repository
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

        public int Overdue { get; set; }
    }

    public class DcActivityDto
    {
        public string? User { get; set; }
        public int? BranchId { get; set; }
        public DateTime? ReportDate { get; set; }
        public int Listing { get; set; }
        public int Approve { get; set; }
        public int Onboard { get; set; }
    }
}