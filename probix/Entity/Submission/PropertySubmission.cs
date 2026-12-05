using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Submission
{
    /// Where a submission came from.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ESubmissionSource
    {
        Website,
        Manual,
        // Appended last: stored as int.
        /// A Meta lead-ad form of a campaign whose goal is "Owners".
        MetaAd
    }

    /// Pre-conversion lifecycle only. Once a submission is Converted the existing ProductOnboardStatus
    /// workflow (approval, listing, follow-up) owns the property — we deliberately do not duplicate it here.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ESubmissionStatus
    {
        New,
        Contacted,
        InformationCollection,
        Qualified,
        Converted,
        Rejected,
        Duplicate
    }

    /// How much the public user told us. Calculated on the server by SubmissionClassifier.
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ESubmissionLevel
    {
        ContactOnly,
        MinimalInfo,
        Partial,
        NearComplete,
        Complete
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ESubmissionHistoryType
    {
        Created,
        Assigned,
        StatusChanged,
        Contacted,
        Note,
        Updated,
        DuplicateFlagged,
        ImageAdded,
        Converted,
        Rejected,
        // Appended last: stored as int.
        SentToOnboarding
    }

    /// An unverified property submitted through the public website. Almost every property field is nullable on
    /// purpose: a seller who only leaves a phone number is still a valid lead. It never becomes a published
    /// listing by itself — staff convert it into a ProductBasicInfo through the normal DC onboarding flow.
    [Table("property_submissions")]
    [Index(nameof(Code), IsUnique = true)]
    [Index(nameof(PhoneKey))]
    [Index(nameof(Status))]
    public class PropertySubmission : BaseEntity
    {
        [Required]
        [Column("code", TypeName = "varchar(32)")]
        [MaxLength(32)]
        public string Code { get; set; } = string.Empty;

        [Column("source")]
        public ESubmissionSource Source { get; set; } = ESubmissionSource.Website;

        // ── Meta lead ad (Source = MetaAd) ──────────────────────────────────────
        /// The campaign whose lead form collected this owner.
        [Column("ad_campaign_id")]
        public int? AdCampaignId { get; set; }
        public virtual ProBix.Entity.Media.AdCampaign? AdCampaign { get; set; }

        /// Meta's leadgen id; unique so a re-delivered webhook never creates a second submission.
        [Column("meta_leadgen_id", TypeName = "varchar(50)")]
        [MaxLength(50)]
        public string? MetaLeadgenId { get; set; }

        [Column("status")]
        public ESubmissionStatus Status { get; set; } = ESubmissionStatus.New;

        [Column("level")]
        public ESubmissionLevel Level { get; set; } = ESubmissionLevel.ContactOnly;

        /// 0-100, how much of the applicable property information was provided.
        [Column("completion_score")]
        public int CompletionScore { get; set; }

        // ── Contact ─────────────────────────────────────────────────────────────
        [Required]
        [Column("name", TypeName = "nvarchar(255)")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        /// Local format, e.g. 01712345678.
        [Required]
        [Column("phone", TypeName = "varchar(20)")]
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        /// MSISDN form (8801712345678) used for duplicate detection.
        [Column("phone_key", TypeName = "varchar(20)")]
        [MaxLength(20)]
        public string? PhoneKey { get; set; }

        [Column("whatsapp", TypeName = "varchar(20)")]
        [MaxLength(20)]
        public string? Whatsapp { get; set; }

        [Column("email", TypeName = "varchar(255)")]
        [MaxLength(255)]
        public string? Email { get; set; }

        /// call | whatsapp | email
        [Column("preferred_contact", TypeName = "varchar(16)")]
        [MaxLength(16)]
        public string? PreferredContact { get; set; }

        // ── Property (all optional) ─────────────────────────────────────────────
        [Column("purpose")]
        public PurposeType? Purpose { get; set; }

        [Column("property_type_id")]
        public int? PropertyTypeId { get; set; }
        public virtual PropertyType? PropertyType { get; set; }

        [Column("city_id")]
        public int? CityId { get; set; }
        public virtual City? City { get; set; }

        [Column("area_id")]
        public int? AreaId { get; set; }
        public virtual Area? Area { get; set; }

        /// What the user typed when the area isn't in our master list ("Bashundhara R/A, Block D").
        [Column("location_text", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? LocationText { get; set; }

        [Column("address", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? Address { get; set; }

        [Column("latitude", TypeName = "decimal(9,6)")]
        public decimal? Latitude { get; set; }

        [Column("longitude", TypeName = "decimal(9,6)")]
        public decimal? Longitude { get; set; }

        [Column("size", TypeName = "decimal(18,2)")]
        public decimal? Size { get; set; }

        [Column("measurement_unit_id")]
        public int? MeasurementUnitId { get; set; }
        public virtual MeasurementUnit? MeasurementUnit { get; set; }

        [Column("price", TypeName = "decimal(18,2)")]
        public decimal? Price { get; set; }

        [Column("price_negotiable")]
        public bool? PriceNegotiable { get; set; }

        [Column("bedrooms")]
        public int? Bedrooms { get; set; }

        [Column("bathrooms")]
        public int? Bathrooms { get; set; }

        [Column("balconies")]
        public int? Balconies { get; set; }

        [Column("floor", TypeName = "nvarchar(50)")]
        [MaxLength(50)]
        public string? Floor { get; set; }

        [Column("facing", TypeName = "nvarchar(50)")]
        [MaxLength(50)]
        public string? Facing { get; set; }

        [Column("condition")]
        public ConstructionStatus? Condition { get; set; }

        [Column("ownership_type")]
        public OwnershipType? OwnershipType { get; set; }

        [Column("description", TypeName = "nvarchar(max)")]
        [MaxLength(4000)]
        public string? Description { get; set; }

        /// JSON array of amenity keys (see AmenityCatalog).
        [Column("amenities", TypeName = "nvarchar(max)")]
        public string? Amenities { get; set; }

        [Column("ai_assisted")]
        public bool AiAssisted { get; set; }

        // ── CRM handling ────────────────────────────────────────────────────────
        [Column("assigned_to")]
        public int? AssignedTo { get; set; }
        public virtual User? AssignedUser { get; set; }

        /// 0 normal, 1 high.
        [Column("priority")]
        public int Priority { get; set; }

        [Column("next_action_at")]
        public long? NextActionAt { get; set; }

        /// The overdue alert for the current NextActionAt has been sent (reset whenever the next call is rescheduled).
        [Column("overdue_notified")]
        public bool OverdueNotified { get; set; }

        [Column("first_contact_at")]
        public long? FirstContactAt { get; set; }

        [Column("last_contact_at")]
        public long? LastContactAt { get; set; }

        [Column("contact_count")]
        public int ContactCount { get; set; }

        // ── Hand-off to onboarding ──────────────────────────────────────────────
        /// The product person the call center sent this to. They create the property from the prefilled DC form.
        [Column("onboarding_assignee_id")]
        public int? OnboardingAssigneeId { get; set; }
        public virtual User? OnboardingAssignee { get; set; }

        [Column("onboarding_assigned_at")]
        public long? OnboardingAssignedAt { get; set; }

        /// Who sent it to onboarding (the call-center person).
        [Column("onboarding_assigned_by")]
        public int? OnboardingAssignedBy { get; set; }

        [Column("onboarding_note", TypeName = "nvarchar(1000)")]
        [MaxLength(1000)]
        public string? OnboardingNote { get; set; }

        [Column("rejected_reason", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? RejectedReason { get; set; }

        [Column("is_possible_duplicate")]
        public bool IsPossibleDuplicate { get; set; }

        [Column("duplicate_reason", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? DuplicateReason { get; set; }

        [Column("duplicate_of_id")]
        public int? DuplicateOfId { get; set; }

        /// Set when staff convert the submission through the DC form. Property → submission is traceable from here.
        [Column("converted_product_id")]
        public int? ConvertedProductId { get; set; }
        public virtual ProductBasicInfo? ConvertedProduct { get; set; }

        /// SHA-256 of the client IP + salt: lets us spot abuse without storing the address.
        [Column("client_hash", TypeName = "varchar(64)")]
        [MaxLength(64)]
        public string? ClientHash { get; set; }

        public virtual ICollection<PropertySubmissionImage>? Images { get; set; }
        public virtual ICollection<PropertySubmissionHistory>? History { get; set; }
    }

    [Table("property_submission_images")]
    public class PropertySubmissionImage : BaseEntity
    {
        [Column("submission_id")]
        public int SubmissionId { get; set; }

        [JsonIgnore]
        public virtual PropertySubmission? Submission { get; set; }

        /// GUID file name under private-storage/submissions — never served from the public /uploads folder.
        [Required]
        [Column("file_name", TypeName = "varchar(100)")]
        [MaxLength(100)]
        public string FileName { get; set; } = string.Empty;

        [Column("original_name", TypeName = "nvarchar(255)")]
        [MaxLength(255)]
        public string? OriginalName { get; set; }

        [Column("content_type", TypeName = "varchar(50)")]
        [MaxLength(50)]
        public string? ContentType { get; set; }

        [Column("size_bytes")]
        public long SizeBytes { get; set; }

        [Column("sort")]
        public int Sort { get; set; }
    }

    [Table("property_submission_history")]
    public class PropertySubmissionHistory : BaseEntity
    {
        [Column("submission_id")]
        public int SubmissionId { get; set; }

        [JsonIgnore]
        public virtual PropertySubmission? Submission { get; set; }

        [Column("type")]
        public ESubmissionHistoryType Type { get; set; }

        [Column("from_status")]
        public ESubmissionStatus? FromStatus { get; set; }

        [Column("to_status")]
        public ESubmissionStatus? ToStatus { get; set; }

        [Column("note", TypeName = "nvarchar(2000)")]
        [MaxLength(2000)]
        public string? Note { get; set; }

        /// For contact attempts / notes that schedule the next call.
        [Column("next_action_at")]
        public long? NextActionAt { get; set; }

        /// Id of the related user (e.g. the new assignee) when relevant.
        [Column("related_user_id")]
        public int? RelatedUserId { get; set; }
    }
}
