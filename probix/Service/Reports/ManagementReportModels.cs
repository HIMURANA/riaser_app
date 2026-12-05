namespace ProBix.Service.Reports
{
    public enum ReportPeriod { Daily, Weekly, Monthly, Custom }

    /// <summary>Section keys a caller can ask for. "summary" is always included.</summary>
    public static class ReportSections
    {
        public const string Summary = "summary";
        public const string Sales = "sales";
        public const string Cost = "cost";
        public const string Marketing = "marketing";
        public const string Leads = "leads";
        public const string Owners = "owners";
        public const string Attendance = "attendance";
        public const string Leave = "leave";
        public const string Collectors = "collectors";
        public const string CustomerCare = "care";
        public const string Scorecard = "scorecard";

        public static readonly string[] All =
        {
            Summary, Sales, Cost, Marketing, Leads, Owners, Attendance, Leave, Collectors, CustomerCare, Scorecard
        };
    }

    /// <summary>One headline number. Tone drives the colour in the PDF: good, warn, bad or neutral.</summary>
    public sealed record ReportTile(string Label, string Value, string? Note = null, string Tone = "neutral");

    /// <summary>
    /// A generic table. The first <see cref="TextColumns"/> columns are text (left aligned), the rest are numbers (right aligned).
    /// A generic shape keeps the PDF layout independent of how many sections exist.
    /// </summary>
    public sealed class ReportTable
    {
        public string Title { get; init; } = "";
        public string[] Columns { get; init; } = Array.Empty<string>();
        public List<string[]> Rows { get; init; } = new();
        public int TextColumns { get; init; } = 1;
        public string? Note { get; init; }
        /// <summary>Optional footer row (totals).</summary>
        public string[]? Totals { get; init; }
    }

    public sealed class ReportSection
    {
        public string Key { get; init; } = "";
        public string Title { get; init; } = "";
        public string? Intro { get; set; }
        public List<ReportTile> Tiles { get; init; } = new();
        public List<ReportTable> Tables { get; init; } = new();
        /// <summary>Plain sentences for management: what stands out.</summary>
        public List<string> Highlights { get; init; } = new();
        public List<string> Notes { get; init; } = new();
    }

    public sealed class ManagementReportData
    {
        public string CompanyName { get; init; } = "ProBix";
        public string? CompanyLogoUrl { get; init; }
        public ReportPeriod Period { get; init; }
        public string PeriodLabel { get; init; } = "";
        public DateTime From { get; init; }
        public DateTime To { get; init; }
        public DateTime PrevFrom { get; init; }
        public DateTime PrevTo { get; init; }
        public string BranchName { get; init; } = "All branches";
        public DateTime GeneratedAt { get; init; } = DateTime.Now;
        public List<ReportSection> Sections { get; init; } = new();
    }

    public sealed class ReportRequestException : Exception
    {
        public ReportRequestException(string message) : base(message) { }
    }
}
