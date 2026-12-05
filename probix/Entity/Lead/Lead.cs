using ProBix.Entity.Master;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Lead
{
    [Table("leads")]
    public class Lead : BaseEntity
    {
        [Required]
        [Column("client_id")]
        public int ClientId { get; set; }

        [ForeignKey("ClientId")]
        public virtual ClientInformation? ClientInformation { get; set; }

        [Required]
        [Column("client_requirement_id")]
        public int ClientRequirementId { get; set; }

        [ForeignKey("ClientRequirementId")]
        public virtual ClientRequirment? ClientRequirment { get; set; }

        [Column("ClientType")]
        public ClientType? ClientType { get; set; }

        [Required]
        [Column("source_id")]
        public int SourceId { get; set; }

        [ForeignKey("SourceId")]
        public virtual LeadSource? Source { get; set; }

        [Column("affiliate_name")]
        [MaxLength(500)]
        public string? AffiliateName { get; set; }

        [Column("affiliate_phone")]
        [MaxLength(500)]
        public string? AffiliatePhone { get; set; }

        [Column("comment")]
        public string? Comment { get; set; }

        /// Set when the lead came from a Meta lead-ad form (see MetaLeadIngestService).
        [Column("ad_campaign_id")]
        public int? AdCampaignId { get; set; }

        [Column("meta_ad_id")]
        [MaxLength(50)]
        public string? MetaAdId { get; set; }

        /// Meta's leadgen id; unique, so a re-delivered webhook never creates a second lead.
        [Column("meta_leadgen_id")]
        [MaxLength(50)]
        public string? MetaLeadgenId { get; set; }

        /// Optional voice note the call center recorded when it made this lead from a form query (file under private-storage/lead-voice).
        [Column("voice_note_file")]
        [MaxLength(64)]
        public string? VoiceNoteFile { get; set; }

        public virtual ICollection<LeadActivity>? leadActivities { get; set; }
    }

    public enum ClientType
    {
        Individual = 1,
        Group = 2
    }
}
