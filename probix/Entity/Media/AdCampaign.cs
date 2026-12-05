using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Media
{
    /// SEO's ad plan for a property, and once published, its link to the Meta campaign / ad set / ad.
    [Table("ad_campaign")]
    public class AdCampaign : BaseEntity
    {
        /// Null for an ad imported from Meta that isn't linked to a property's shoot request yet.
        [Column("request_id")]
        public int? RequestId { get; set; }

        [JsonIgnore]
        public virtual MediaRequest? Request { get; set; }

        [Column("product_id")]
        public int? ProductId { get; set; }

        public virtual ProductBasicInfo? Product { get; set; }

        [Required]
        [Column("name")]
        [MaxLength(300)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Column("platform")]
        public AdPlatform Platform { get; set; } = AdPlatform.Both;

        [Required]
        [Column("objective")]
        public AdObjective Objective { get; set; } = AdObjective.Leads;

        [Required]
        [Column("budget_type")]
        public AdBudgetType BudgetType { get; set; } = AdBudgetType.Daily;

        /// BDT.
        [Required]
        [Column("budget_amount")]
        public decimal BudgetAmount { get; set; }

        [Column("planned_start_at")]
        public long? PlannedStartAt { get; set; }

        [Column("planned_end_at")]
        public long? PlannedEndAt { get; set; }

        // ── Audience ──────────────────────────────────────────────
        /// JSON: [{ "key": "...", "name": "...", "type": "city", "radius_km": 15 }]
        [Column("audience_locations", TypeName = "nvarchar(max)")]
        public string? AudienceLocations { get; set; }

        [Column("age_min")]
        public int? AgeMin { get; set; }

        [Column("age_max")]
        public int? AgeMax { get; set; }

        [Column("gender")]
        public AdGender Gender { get; set; } = AdGender.All;

        /// JSON: [{ "id": "...", "name": "..." }] from Meta targeting search.
        [Column("audience_interests", TypeName = "nvarchar(max)")]
        public string? AudienceInterests { get; set; }

        [Column("audience_note")]
        [MaxLength(2000)]
        public string? AudienceNote { get; set; }

        // ── Creative ──────────────────────────────────────────────
        [Column("primary_text")]
        [MaxLength(2000)]
        public string? PrimaryText { get; set; }

        [Column("headline")]
        [MaxLength(255)]
        public string? Headline { get; set; }

        [Column("description")]
        [MaxLength(500)]
        public string? Description { get; set; }

        [Column("cta")]
        [MaxLength(50)]
        public string? Cta { get; set; }

        /// JSON array of product_image_video ids used in the creative.
        [Column("image_ids", TypeName = "nvarchar(max)")]
        public string? ImageIds { get; set; }

        [Column("video_link")]
        [MaxLength(1000)]
        public string? VideoLink { get; set; }

        [Column("lead_form_id")]
        [MaxLength(50)]
        public string? LeadFormId { get; set; }

        // ── Lifecycle / Meta ──────────────────────────────────────
        [Required]
        [Column("status")]
        public AdCampaignStatus Status { get; set; } = AdCampaignStatus.Draft;

        [Column("publish_mode")]
        public AdPublishMode? PublishMode { get; set; }

        [Column("meta_campaign_id")]
        [MaxLength(50)]
        public string? MetaCampaignId { get; set; }

        [Column("meta_adset_id")]
        [MaxLength(50)]
        public string? MetaAdSetId { get; set; }

        [Column("meta_creative_id")]
        [MaxLength(50)]
        public string? MetaCreativeId { get; set; }

        [Column("meta_ad_id")]
        [MaxLength(50)]
        public string? MetaAdId { get; set; }

        [Column("meta_effective_status")]
        [MaxLength(50)]
        public string? MetaEffectiveStatus { get; set; }

        [Column("last_error")]
        [MaxLength(2000)]
        public string? LastError { get; set; }

        [Column("published_at")]
        public long? PublishedAt { get; set; }

        [Column("published_by")]
        public int? PublishedBy { get; set; }

        /// "plan" = planned in Probix by SEO; "meta" = imported from the Meta ad account.
        [Column("source")]
        [MaxLength(10)]
        public string Source { get; set; } = "plan";

        /// ISO currency of the Meta ad account (budget and spend are in it). Null for plans that aren't linked to an ad yet.
        [Column("currency")]
        [MaxLength(3)]
        public string? Currency { get; set; }

        /// What this ad's lead form collects. Owners = property owners who want to list (go to the Owner Follow-up panel), Buyers = form queries.
        [Column("lead_goal")]
        public AdLeadGoal LeadGoal { get; set; } = AdLeadGoal.Buyers;

        /// Call-center person who follows up this ad's form queries. Null = spread over everyone who works queries.
        [Column("query_assignee_id")]
        public int? QueryAssigneeId { get; set; }

        /// Call-center people who follow up this ad's form queries (new queries go to the least busy of them). Empty = use QueryAssigneeId, else everyone who works queries.
        [Column("query_assignee_ids")]
        public List<int> QueryAssigneeIds { get; set; } = new();

        /// What a lead made from this ad's form queries is: set by SEO, never guessed. Null = not set yet (then a lead can only be made if the ad has a property).
        [Column("query_purpose")]
        public PurposeType? QueryPurpose { get; set; }

        [Column("query_property_type_id")]
        public int? QueryPropertyTypeId { get; set; }

        [Column("query_area_id")]
        public int? QueryAreaId { get; set; }

        [Column("meta_campaign_name")]
        [MaxLength(300)]
        public string? MetaCampaignName { get; set; }

        [Column("meta_adset_name")]
        [MaxLength(300)]
        public string? MetaAdSetName { get; set; }

        [Column("last_synced_at")]
        public long? LastSyncedAt { get; set; }

        public virtual ICollection<AdPerformanceDaily>? Performance { get; set; }
    }
}
