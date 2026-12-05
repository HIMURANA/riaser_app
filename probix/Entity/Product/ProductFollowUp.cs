using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{
    [Table("product_follow_up")]
    public class ProductFollowUp : BaseEntity
    {
        [Required]
        [Column("property_id")]
        public int PropertyId { get; set; }

        [ForeignKey("PropertyId")]
        public virtual ProductBasicInfo? Product { get; set; }

        [Required]
        [Column("follow_up_type")]
        public FollowUpType FollowUpType { get; set; }

        [Required]
        [Column("follow_up_date")]
        public long FollowUpDate { get; set; }

        [Required]
        [Column("is_completed")]
        [DefaultValue(false)]
        public bool isCompleted { get; set; }

        [Column("completed_note")]
        public string? CompletedNote { get; set; }

        [Column("url")]
        public string? Url { get; set; }

        [Column("remarks")]
        public string? Remarks { get; set; }

        /// Set on "Picture & Video" follow-ups: the linked shoot request, which owns completion of this follow-up.
        [Column("media_request_id")]
        public int? MediaRequestId { get; set; }

        // Dashboard-only projection fields; they are populated from the latest onboarding activity.
        [NotMapped]
        public ProductOnboardStatus? CurrentStage { get; set; }

        [NotMapped]
        public string? CurrentStageLabel { get; set; }

    }

    public enum FollowUpType
    {
        Call = 1,
        Meeting = 2,
        Visit = 3,
        PictureAndVideo = 4,
        Token = 5,
        Registration = 6,
        Other = 7
    }
}
