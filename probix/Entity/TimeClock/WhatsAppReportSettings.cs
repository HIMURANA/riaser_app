using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.TimeClock
{
    [Table("whatsapp_report_settings")]
    public class WhatsAppReportSettings : BaseEntity
    {
        [Column("company_name")]
        public string? CompanyName { get; set; }

        [Column("company_logo_url")]
        public string? CompanyLogoUrl { get; set; }

        [Column("md_whatsapp_number")]
        public string? MdWhatsAppNumber { get; set; }

        [Column("chairman_whatsapp_number")]
        public string? ChairmanWhatsAppNumber { get; set; }

        [Column("additional_numbers")]
        public string? AdditionalNumbers { get; set; } // comma-separated

        [Column("report_enabled")]
        public bool ReportEnabled { get; set; } = true;

        [Column("report_time_hour")]
        public int ReportTimeHour { get; set; } = 10;

        // Management report (PDF) delivery: reuses the recipients above. Off until management switches it on.
        [Column("mgmt_daily_enabled")]
        public bool ManagementDailyEnabled { get; set; }

        [Column("mgmt_weekly_enabled")]
        public bool ManagementWeeklyEnabled { get; set; }

        [Column("mgmt_monthly_enabled")]
        public bool ManagementMonthlyEnabled { get; set; }

        /// <summary>Local hour (0-23) the management reports are sent.</summary>
        [Column("mgmt_report_hour")]
        public int ManagementReportHour { get; set; } = 9;

        /// <summary>Day of week (0 = Sunday) the weekly report goes out; it covers the 7 days before.</summary>
        [Column("mgmt_weekly_day")]
        public int ManagementWeeklyDay { get; set; } = 0;
    }
}
