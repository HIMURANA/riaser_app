using ProBix.Entity.Auth;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Product
{
    [Table("product_onboard_activity")]
    public class ProductOnboardActivity : BaseEntity
    {
        [Required]
        [Column("product_id")]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        [JsonIgnore] // Prevent infinite loop
        public virtual ProductBasicInfo Product { get; set; } = null!;

        [Required]
        [Column("status")]
        public ProductOnboardStatus Status { get; set; }

        [Column("visited_at")]
        public long? VisitedAt { get; set; }

        [Column("is_published")]
        [DefaultValue(false)]
        public bool? IsPublished { get; set; } = false;

        [Column("remarks")]
        [MaxLength(1000)]
        public string? Remarks { get; set; }
    }
}

public enum ProductOnboardStatus
{
    All = 0,
    DataCollect = 1,
    ApproveForListing = 2,
    AddFeatureAndAmenities = 3,
    AddPricingAndCommission = 4,
    VisualDone = 5,
    MouDone = 6,
    OnboardRequest = 7,
    ApproveOnboard = 8,
    RejectListing = 9,
    RejectOnboard = 10,
    SoldOut = 11,
}
