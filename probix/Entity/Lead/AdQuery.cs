using ProBix.Entity.Media;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Lead
{
    /// Where a lead-form query stands. Open = the call center is working it; Converted = it became a CRM lead;
    /// Junk = closed as not a real enquiry.
    public enum AdQueryStatus
    {
        Open = 1,
        Converted = 2,
        Junk = 3,
        /// The same phone already has an earlier query or a lead; closed and linked to it (see LeadId / DuplicateOfQueryId).
        Duplicate = 4,
        /// Moved to the Owner Follow-up panel (the ad was switched to collect owners). Closed here, kept for history; the owner record carries the work on.
        Moved = 5,
    }

    /// How promising the caller judged an open query to be. Becomes the matching lead stage on conversion.
    /// Where the query came from.
    public enum AdQuerySource
    {
        /// A Meta lead-ad form (webhook / sync).
        Meta = 1,
        /// A buyer inquiry sent from a property page on the public website (PropertyInquiry).
        Website = 2,
    }

    public enum AdQueryStage
    {
        Normal = 1,
        Prospect = 2,
        HighProspect = 3,
    }

    public enum AdQueryActivityKind
    {
        Received = 1,
        Assigned = 2,
        Call = 3,
        Note = 4,
        Classified = 5,
        Converted = 6,
        Junk = 7,
        Reopened = 8,
        Scheduled = 9,
        Duplicate = 10,
    }

    /// One submission of a Meta lead-ad form. The call center follows it up (overdue after the office-time limit in
    /// Settings); a promising one is converted into a lead and handed to a sales person, the rest are marked junk.
    [Table("ad_queries")]
    public class AdQuery : BaseEntity
    {
        /// Meta's leadgen id; unique so a re-delivered webhook never creates a second query.
        [Required]
        [Column("meta_leadgen_id")]
        [MaxLength(50)]
        public string MetaLeadgenId { get; set; } = string.Empty;

        [Column("source")]
        public AdQuerySource Source { get; set; } = AdQuerySource.Meta;

        /// The website inquiry this query was made from (Source = Website). Website queries store "WEB-" + the inquiry code in MetaLeadgenId so it stays unique.
        [Column("property_inquiry_id")]
        public int? PropertyInquiryId { get; set; }

        [Column("meta_ad_id")]
        [MaxLength(50)]
        public string? MetaAdId { get; set; }

        [Column("meta_form_id")]
        [MaxLength(50)]
        public string? MetaFormId { get; set; }

        [Column("ad_campaign_id")]
        public int? AdCampaignId { get; set; }

        [JsonIgnore]
        public virtual AdCampaign? AdCampaign { get; set; }

        /// The advertised property, when the ad is attached to one.
        [Column("product_id")]
        public int? ProductId { get; set; }

        [Required]
        [Column("client_name")]
        [MaxLength(200)]
        public string ClientName { get; set; } = string.Empty;

        [Column("phone")]
        [MaxLength(30)]
        public string? Phone { get; set; }

        [Column("email")]
        [MaxLength(100)]
        public string? Email { get; set; }

        /// JSON object of every answer on the form (question -> answer).
        [Column("form_answers", TypeName = "nvarchar(max)")]
        public string? FormAnswers { get; set; }

        /// When the person submitted the form (unix ms).
        [Column("received_at")]
        public long ReceivedAt { get; set; }

        [Required]
        [Column("status")]
        public AdQueryStatus Status { get; set; } = AdQueryStatus.Open;

        [Column("stage")]
        public AdQueryStage? Stage { get; set; }

        /// The call-center person following it up.
        [Column("assignee_id")]
        public int? AssigneeId { get; set; }

        [Column("assigned_at")]
        public long? AssignedAt { get; set; }

        /// Next contact must happen by now (unix ms): office-time limit after receiving, or the time the caller promised.
        [Column("due_at")]
        public long? DueAt { get; set; }

        /// The overdue alert for the current DueAt has been sent.
        [Column("overdue_notified")]
        public bool OverdueNotified { get; set; }

        [Column("first_contact_at")]
        public long? FirstContactAt { get; set; }

        [Column("last_contact_at")]
        public long? LastContactAt { get; set; }

        [Column("contact_count")]
        public int ContactCount { get; set; }

        /// The lead made from this query, or, for a Duplicate, the lead that already exists for this phone.
        [Column("lead_id")]
        public int? LeadId { get; set; }

        /// Set on a Duplicate: the earlier query this one repeats.
        [Column("duplicate_of_query_id")]
        public int? DuplicateOfQueryId { get; set; }

        [Column("sales_person_id")]
        public int? SalesPersonId { get; set; }

        [Column("closed_at")]
        public long? ClosedAt { get; set; }

        [Column("remarks")]
        [MaxLength(1000)]
        public string? Remarks { get; set; }

        public virtual ICollection<AdQueryActivity>? Activities { get; set; }
    }

    [Table("ad_query_activities")]
    public class AdQueryActivity : BaseEntity
    {
        [Required]
        [Column("query_id")]
        public int QueryId { get; set; }

        [JsonIgnore]
        public virtual AdQuery? Query { get; set; }

        [Required]
        [Column("kind")]
        public AdQueryActivityKind Kind { get; set; }

        [Column("note")]
        [MaxLength(1000)]
        public string? Note { get; set; }

        /// Next follow-up promised in this activity (unix ms).
        [Column("next_follow_up_at")]
        public long? NextFollowUpAt { get; set; }

        [Column("assignee_id")]
        public int? AssigneeId { get; set; }
    }
}
