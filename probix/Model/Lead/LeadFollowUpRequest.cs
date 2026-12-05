using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Lead
{
    public class LeadFollowUpRequest
    {
        [Required]
        [JsonPropertyName("lead_id")]
        public int LeadId { get; set; }

        [Required]
        [JsonPropertyName("follow_up_type")]
        public FollowUpType FollowUpType { get; set; }

        [Required]
        [JsonPropertyName("follow_up_date")]
        public long FollowUpDate { get; set; }

        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }
    }

    public class LeadFollowUpCompletedRequest
    {
        [Key]
        [Required]
        [FromForm(Name = "id")]
        public int Id { get; set; }

        [Required]
        [FromForm(Name = "completed_note")]
        public string? CompletedNote { get; set; }

        [FromForm(Name = "property_ids")]
        public List<int> PropertyIds { get; set; } = new();

        /// <summary>Set when the seller closes the lead as junk: the visit may not have happened, so no products are required.</summary>
        [FromForm(Name = "closing_as_junk")]
        public bool ClosingAsJunk { get; set; }

        /// <summary>Set when a scheduled visit did not take place (client postponed): the follow-up is closed without products.</summary>
        [FromForm(Name = "visit_postponed")]
        public bool VisitPostponed { get; set; }

        [FromForm(Name = "file")]
        public IFormFile? File { get; set; }

        /// <summary>
        /// The next follow-up, saved together with this completion. Required from a sales advisor when this is the lead's
        /// last open follow-up and the lead is still in the pipeline: only Registration and Junk end the follow-ups.
        /// </summary>
        [FromForm(Name = "next_follow_up_type")]
        public int? NextFollowUpType { get; set; }

        [FromForm(Name = "next_follow_up_date")]
        public long? NextFollowUpDate { get; set; }

        [FromForm(Name = "next_remarks")]
        public string? NextRemarks { get; set; }
    }
}
