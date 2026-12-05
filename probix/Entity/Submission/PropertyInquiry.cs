using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Submission
{
    /// A buyer / tenant enquiry sent from a public property page (call me back, site visit, price details, message).
    /// Staff work these from the inbox in the admin app. Only the visitor's name + a valid phone are required.
    [Table("property_inquiries")]
    public class PropertyInquiry : BaseEntity
    {
        [Required, MaxLength(20), Column("code")]
        public string Code { get; set; } = string.Empty;

        /// Public Property ID the visitor was looking at (e.g. "PI 690").
        [Required, MaxLength(50), Column("property_id")]
        public string PropertyId { get; set; } = string.Empty;

        /// Title at the time of the enquiry, so staff see what was asked about even if the listing changes later.
        [MaxLength(300), Column("property_title")]
        public string? PropertyTitle { get; set; }

        [Column("kind")]
        public EInquiryKind Kind { get; set; }

        [Required, MaxLength(120), Column("name")]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(20), Column("phone")]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(1000), Column("message")]
        public string? Message { get; set; }

        /// Free text from a fixed list on the website ("morning", "evening", a date...).
        [MaxLength(100), Column("preferred_time")]
        public string? PreferredTime { get; set; }

        [Column("status")]
        public EInquiryStatus Status { get; set; } = EInquiryStatus.New;

        /// Staff note (internal).
        [MaxLength(1000), Column("note")]
        public string? Note { get; set; }

        [Column("contacted_at")]
        public long? ContactedAt { get; set; }
    }

    public enum EInquiryKind { Callback = 1, SiteVisit = 2, PriceDetails = 3, Message = 4 }

    public enum EInquiryStatus { New = 1, Contacted = 2, Qualified = 3, Closed = 4, Spam = 5 }
}
