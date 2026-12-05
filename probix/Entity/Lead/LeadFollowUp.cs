using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Product;
using ProBix.Model;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Lead
{
    [Table("lead_follow_up")]
    public class LeadFollowUp : BaseEntity
    {
        [Required]
        [Column("lead_id")]
        public int LeadId { get; set; }

        [ForeignKey("LeadId")]
        public virtual Lead? Lead { get; set; }

        [Required]
        [Column("follow_up_type")]
        public FollowUpType FollowUpType { get; set; }

        [Required]
        [Column("follow_up_date")]
        public long FollowUpDate { get; set; }

        [Required]
        [Column("is_completed")]
        [DefaultValue(false)]
        public bool IsCompleted { get; set; }

        [Column("property_ids")]
        public int[]? PropertyIds { get; set; }

        [Column("completed_note")]
        public string? CompletedNote { get; set; }

        [Column("completed_date")]
        public long? CompletedDate { get; set; }

        [Column("url")]
        public string? Url { get; set; }

        [Column("remarks")]
        public string? Remarks { get; set; }

        /// <summary>Created by the system when the lead was assigned; its date is the SLA follow-up deadline.</summary>
        [Column("is_auto_created")]
        public bool IsAutoCreated { get; set; }
    }
}
