using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    /// A Property Index development project shown on the public site (list + a landing page per project).
    /// The repeating parts (specs, distances, floor plans, gallery, highlights) are small JSON arrays edited as rows in the admin and saved with the project:
    ///   specs         [{ label_en, label_bn, value_en, value_bn, icon }]
    ///   distances     [{ place_en, place_bn, time_en, time_bn }]
    ///   floor_plans   [{ label_en, label_bn, image }]
    ///   gallery       [{ image, caption_en, caption_bn }]
    ///   highlights    [{ title_en, title_bn, body_en, body_bn, icon }]
    [Table("projects")]
    public class Project : BaseEntity
    {
        public const string Upcoming = "upcoming", Ongoing = "ongoing", Completed = "completed";
        public static readonly string[] Statuses = { Upcoming, Ongoing, Completed };

        [Required, MaxLength(150)] [Column("slug")] [JsonPropertyName("slug")] public string Slug { get; set; } = string.Empty;
        [Required, MaxLength(300)] [Column("title_en")] [JsonPropertyName("title_en")] public string TitleEn { get; set; } = string.Empty;
        [MaxLength(300)] [Column("title_bn")] [JsonPropertyName("title_bn")] public string? TitleBn { get; set; }
        [MaxLength(400)] [Column("tagline_en")] [JsonPropertyName("tagline_en")] public string? TaglineEn { get; set; }
        [MaxLength(400)] [Column("tagline_bn")] [JsonPropertyName("tagline_bn")] public string? TaglineBn { get; set; }
        [Column("summary_en")] [JsonPropertyName("summary_en")] public string? SummaryEn { get; set; }
        [Column("summary_bn")] [JsonPropertyName("summary_bn")] public string? SummaryBn { get; set; }

        /// upcoming | ongoing | completed
        [Required, MaxLength(20)] [Column("project_status")] [JsonPropertyName("project_status")] public string ProjectStatus { get; set; } = Ongoing;
        [MaxLength(200)] [Column("location_en")] [JsonPropertyName("location_en")] public string? LocationEn { get; set; }
        [MaxLength(200)] [Column("location_bn")] [JsonPropertyName("location_bn")] public string? LocationBn { get; set; }
        [MaxLength(500)] [Column("address_en")] [JsonPropertyName("address_en")] public string? AddressEn { get; set; }
        [MaxLength(500)] [Column("address_bn")] [JsonPropertyName("address_bn")] public string? AddressBn { get; set; }
        [MaxLength(1000)] [Column("map_url")] [JsonPropertyName("map_url")] public string? MapUrl { get; set; }

        [MaxLength(500)] [Column("hero_image")] [JsonPropertyName("hero_image")] public string? HeroImage { get; set; }
        [MaxLength(500)] [Column("hero_video")] [JsonPropertyName("hero_video")] public string? HeroVideo { get; set; }
        /// The project's brand colour (e.g. #0b4d2e): the landing page uses it for its hero and accents.
        [MaxLength(20)] [Column("theme_color")] [JsonPropertyName("theme_color")] public string? ThemeColor { get; set; }

        [MaxLength(100)] [Column("land_size")] [JsonPropertyName("land_size")] public string? LandSize { get; set; }
        [MaxLength(100)] [Column("apartment_size")] [JsonPropertyName("apartment_size")] public string? ApartmentSize { get; set; }
        [MaxLength(100)] [Column("building_size")] [JsonPropertyName("building_size")] public string? BuildingSize { get; set; }
        [Column("bedrooms")] [JsonPropertyName("bedrooms")] public int? Bedrooms { get; set; }
        [Column("bathrooms")] [JsonPropertyName("bathrooms")] public int? Bathrooms { get; set; }
        [Column("balconies")] [JsonPropertyName("balconies")] public int? Balconies { get; set; }
        [Column("has_parking")] [JsonPropertyName("has_parking")] public bool HasParking { get; set; }
        [MaxLength(100)] [Column("handover_en")] [JsonPropertyName("handover_en")] public string? HandoverEn { get; set; }
        [MaxLength(100)] [Column("handover_bn")] [JsonPropertyName("handover_bn")] public string? HandoverBn { get; set; }
        [Column("starting_price", TypeName = "decimal(18,2)")] [JsonPropertyName("starting_price")] public decimal? StartingPrice { get; set; }
        [MaxLength(200)] [Column("price_note_en")] [JsonPropertyName("price_note_en")] public string? PriceNoteEn { get; set; }
        [MaxLength(200)] [Column("price_note_bn")] [JsonPropertyName("price_note_bn")] public string? PriceNoteBn { get; set; }
        [MaxLength(500)] [Column("brochure_url")] [JsonPropertyName("brochure_url")] public string? BrochureUrl { get; set; }
        [MaxLength(30)] [Column("contact_phone")] [JsonPropertyName("contact_phone")] public string? ContactPhone { get; set; }
        [MaxLength(30)] [Column("contact_whatsapp")] [JsonPropertyName("contact_whatsapp")] public string? ContactWhatsapp { get; set; }

        [Column("specs_json")] [JsonPropertyName("specs_json")] public string? SpecsJson { get; set; }
        [Column("distances_json")] [JsonPropertyName("distances_json")] public string? DistancesJson { get; set; }
        [Column("floor_plans_json")] [JsonPropertyName("floor_plans_json")] public string? FloorPlansJson { get; set; }
        [Column("gallery_json")] [JsonPropertyName("gallery_json")] public string? GalleryJson { get; set; }
        [Column("highlights_json")] [JsonPropertyName("highlights_json")] public string? HighlightsJson { get; set; }

        [MaxLength(300)] [Column("meta_description")] [JsonPropertyName("meta_description")] public string? MetaDescription { get; set; }
        [Column("is_featured")] [JsonPropertyName("is_featured")] public bool IsFeatured { get; set; }
        [Column("serial_no")] [JsonPropertyName("serial_no")] public int SerialNo { get; set; } = 1;
        /// Published = visible on the website.
        [Column("status")] [JsonPropertyName("status")] public bool Status { get; set; } = true;
    }

    /// "Book your share" / "Send now" from a project page. Staff follow it up from Website management > Project inquiries.
    [Table("project_inquiries")]
    public class ProjectInquiry : BaseEntity
    {
        public static readonly string[] Statuses = { "New", "Contacted", "Closed" };

        [Column("project_id")] [JsonPropertyName("project_id")] public int ProjectId { get; set; }
        [MaxLength(300)] [Column("project_title")] [JsonPropertyName("project_title")] public string? ProjectTitle { get; set; }
        [Required, MaxLength(120)] [Column("name")] [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [Required, MaxLength(30)] [Column("phone")] [JsonPropertyName("phone")] public string Phone { get; set; } = string.Empty;
        [MaxLength(200)] [Column("email")] [JsonPropertyName("email")] public string? Email { get; set; }
        [MaxLength(1000)] [Column("message")] [JsonPropertyName("message")] public string? Message { get; set; }
        [MaxLength(20)] [Column("inquiry_status")] [JsonPropertyName("inquiry_status")] public string InquiryStatus { get; set; } = "New";
        [MaxLength(1000)] [Column("note")] [JsonPropertyName("note")] public string? Note { get; set; }
    }
}
