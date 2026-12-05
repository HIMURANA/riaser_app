using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Media
{
    /// One day of Meta insights for an AdCampaign. Upserted by the insights sync on (CampaignId, Date).
    [Table("ad_performance_daily")]
    public class AdPerformanceDaily : BaseEntity
    {
        [Required]
        [Column("campaign_id")]
        public int CampaignId { get; set; }

        [JsonIgnore]
        public virtual AdCampaign? Campaign { get; set; }

        /// yyyyMMdd, in the ad account's time zone (as Meta reports it).
        [Required]
        [Column("date")]
        public int Date { get; set; }

        [Column("impressions")]
        public long Impressions { get; set; }

        [Column("reach")]
        public long Reach { get; set; }

        [Column("clicks")]
        public long Clicks { get; set; }

        [Column("ctr")]
        public decimal Ctr { get; set; }

        /// Ad account currency (USD).
        [Column("spend")]
        public decimal Spend { get; set; }

        [Column("leads")]
        public int Leads { get; set; }

        [Column("cost_per_lead")]
        public decimal? CostPerLead { get; set; }

        [Column("cpc")]
        public decimal Cpc { get; set; }

        [Column("cpm")]
        public decimal Cpm { get; set; }

        [Column("frequency")]
        public decimal Frequency { get; set; }

        /// Clicks on the ad's link / call-to-action button.
        [Column("link_clicks")]
        public long LinkClicks { get; set; }

        [Column("outbound_clicks")]
        public long OutboundClicks { get; set; }

        /// Messaging conversations started (click-to-WhatsApp / Messenger ads).
        [Column("messages")]
        public int Messages { get; set; }

        /// The result the campaign objective optimises for: leads, else messages, else link clicks.
        [Column("results")]
        public int Results { get; set; }

        [Column("cost_per_result")]
        public decimal? CostPerResult { get; set; }

        [Column("raw_json", TypeName = "nvarchar(max)")]
        public string? RawJson { get; set; }
    }
}
