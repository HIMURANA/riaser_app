using ProBix.Entity.Media;
using System.ComponentModel.DataAnnotations;

namespace ProBix.Model.Media
{
    public class AdCampaignSaveRequest
    {
        /// Required on create; ignored on update (a campaign never moves to another request).
        public int RequestId { get; set; }

        [Required, MaxLength(300)] public string Name { get; set; } = string.Empty;
        public AdPlatform Platform { get; set; } = AdPlatform.Both;
        public AdObjective Objective { get; set; } = AdObjective.Leads;
        public AdBudgetType BudgetType { get; set; } = AdBudgetType.Daily;
        [Range(0, 100_000_000)] public decimal BudgetAmount { get; set; }
        public long? PlannedStartAt { get; set; }
        public long? PlannedEndAt { get; set; }

        public List<AdLocationTarget>? Locations { get; set; }
        [Range(13, 65)] public int? AgeMin { get; set; }
        [Range(13, 65)] public int? AgeMax { get; set; }
        public AdGender Gender { get; set; } = AdGender.All;
        public List<AdInterestTarget>? Interests { get; set; }
        [MaxLength(2000)] public string? AudienceNote { get; set; }

        [MaxLength(2000)] public string? PrimaryText { get; set; }
        [MaxLength(255)] public string? Headline { get; set; }
        [MaxLength(500)] public string? Description { get; set; }
        [MaxLength(50)] public string? Cta { get; set; }
        public List<int>? ImageIds { get; set; }
        [MaxLength(1000)] public string? VideoLink { get; set; }
        [MaxLength(50)] public string? LeadFormId { get; set; }
    }

    public class AdLocationTarget
    {
        [MaxLength(100)] public string? Key { get; set; }
        [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
        /// "city" | "region" | "custom" (lat/lng + radius)
        [MaxLength(20)] public string Type { get; set; } = "city";
        [Range(1, 80)] public int RadiusKm { get; set; } = 15;
    }

    public class AdInterestTarget
    {
        [MaxLength(50)] public string? Id { get; set; }
        [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    }

    public class AdCampaignListQuery
    {
        /// Comma-separated AdCampaignStatus values.
        public string? Statuses { get; set; }
        public int? RequestId { get; set; }
        public string? Search { get; set; }
        /// Imported Meta ads that no property is attached to yet.
        public bool Unlinked { get; set; }
        /// live = Meta delivers it right now (effective status ACTIVE); attention = published or paused ads that are not
        /// delivering (paused, disapproved, with issues, in review...).
        public string? Delivery { get; set; }
    }

    public class AdLinkRequest
    {
        /// LinkMetaAd: the imported ad (campaign id of the imported row). AssignProperty: the property (product) id.
        public int Id { get; set; }
    }
}
