using ProBix.Entity.Media;

namespace ProBix.Model.Media.Dto
{
    public class AdCampaignListDto
    {
        public int Id { get; set; }
        /// Null for an ad imported from Meta that isn't attached to a property yet.
        public int? RequestId { get; set; }
        public int? ProductId { get; set; }
        public string? PiCode { get; set; }
        public string? HouseNo { get; set; }
        public string? Road { get; set; }
        public string? AreaName { get; set; }
        public MediaRequestStatus? RequestStatus { get; set; }
        /// "plan" | "meta"
        public string Source { get; set; } = "plan";
        /// Ad account currency (USD); budget and spend are in it.
        public string? Currency { get; set; }
        public string? Cta { get; set; }
        public string? MetaCampaignName { get; set; }
        public string? MetaAdSetName { get; set; }
        /// Latest editor estimate — the earliest a campaign should start.
        public long? EditingReadyAt { get; set; }

        public string Name { get; set; } = string.Empty;
        public AdPlatform Platform { get; set; }
        public AdObjective Objective { get; set; }
        public AdBudgetType BudgetType { get; set; }
        public decimal BudgetAmount { get; set; }
        public long? PlannedStartAt { get; set; }
        public long? PlannedEndAt { get; set; }
        public AdCampaignStatus Status { get; set; }
        public AdPublishMode? PublishMode { get; set; }
        public string? MetaAdId { get; set; }
        public string? MetaEffectiveStatus { get; set; }
        public string? LastError { get; set; }
        public long? PublishedAt { get; set; }
        public long? LastSyncedAt { get; set; }
        public UserRefDto? CreatedBy { get; set; }
        public long CreatedAt { get; set; }

        public decimal Spend { get; set; }
        public long Impressions { get; set; }
        public long Clicks { get; set; }
        /// Form submissions Meta reports (its "leads").
        public int MetaLeads { get; set; }
        /// Form submissions received in Probix as queries.
        public int Queries { get; set; }
        /// Real leads: queries a sales person took over after follow-up.
        public int CrmLeads { get; set; }
        /// Call-center person who follows up this ad's queries (null = anyone).
        public int? QueryAssigneeId { get; set; }
        public List<int> QueryAssigneeIds { get; set; } = new();
        /// What leads made from this ad's queries are (purpose 1 sell / 2 rent / 3 land, property type, area); null = not set.
        /// What this ad's form collects: 1 buyers (form queries), 2 owners selling / letting (Owner Follow-up).
        public int LeadGoal { get; set; } = 1;
        public int? QueryPurpose { get; set; }
        public int? QueryPropertyTypeId { get; set; }
        public int? QueryAreaId { get; set; }
        public long LinkClicks { get; set; }
        public int Results { get; set; }
        public decimal? CostPerResult { get; set; }
    }

    public class AdCampaignDetailDto : AdCampaignListDto
    {
        public List<Model.Media.AdLocationTarget> Locations { get; set; } = new();
        public int? AgeMin { get; set; }
        public int? AgeMax { get; set; }
        public AdGender Gender { get; set; }
        public List<Model.Media.AdInterestTarget> Interests { get; set; } = new();
        public string? AudienceNote { get; set; }
        public string? PrimaryText { get; set; }
        public string? Headline { get; set; }
        public string? Description { get; set; }
        public List<int> ImageIds { get; set; } = new();
        public string? VideoLink { get; set; }
        public string? LeadFormId { get; set; }
        public string? MetaCampaignId { get; set; }
        public string? MetaAdSetId { get; set; }
    }

    /// A shoot request SEO can plan a campaign for (PI code assigned, not closed).
    /// A property an ad can be attached to.
    public class AdPropertyOptionDto
    {
        public int ProductId { get; set; }
        public string? PiCode { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    public class AdPlanningOptionDto
    {
        public int RequestId { get; set; }
        public int ProductId { get; set; }
        public string Label { get; set; } = string.Empty;
        public string? PiCode { get; set; }
        public MediaRequestStatus Status { get; set; }
        public long? EditingReadyAt { get; set; }
        public int CampaignCount { get; set; }
    }

    public class AdPerformanceDayDto
    {
        public int Date { get; set; }
        public long Impressions { get; set; }
        public long Reach { get; set; }
        public long Clicks { get; set; }
        public decimal Ctr { get; set; }
        public decimal Spend { get; set; }
        public int Leads { get; set; }
        public decimal? CostPerLead { get; set; }
        public decimal Cpc { get; set; }
        public decimal Cpm { get; set; }
        public long LinkClicks { get; set; }
        public int Messages { get; set; }
        public int Results { get; set; }
        public decimal? CostPerResult { get; set; }
    }

    public class AdCampaignLeadDto
    {
        public int LeadId { get; set; }
        public string? ClientName { get; set; }
        public string? Phone { get; set; }
        public long CreatedAt { get; set; }
    }

    /// A form submission (query) that came from the campaign.
    public class AdCampaignQueryDto
    {
        public int Id { get; set; }
        public string? ClientName { get; set; }
        public string? Phone { get; set; }
        public long ReceivedAt { get; set; }
        /// AdQueryStatus: 1 open, 2 became a lead, 3 junk
        public int Status { get; set; }
        /// AdQueryStage: 1 normal, 2 prospect, 3 high prospect
        public int? Stage { get; set; }
        public string? AssigneeName { get; set; }
        /// True for an owner submission (Owners campaign) instead of a buyer form query.
        public bool IsOwner { get; set; }
    }

    public class AdPerformanceDto
    {
        /// 1 buyers, 2 owners: tells the screen what to call the form results.
        public int LeadGoal { get; set; } = 1;
        public List<AdPerformanceDayDto> Days { get; set; } = new();
        public decimal Spend { get; set; }
        public long Impressions { get; set; }
        /// Sum of daily reach — an upper bound, since Meta de-duplicates reach across days.
        public long Reach { get; set; }
        public long Clicks { get; set; }
        public decimal? Ctr { get; set; }
        public int MetaLeads { get; set; }
        public int CrmLeads { get; set; }
        /// Spend / CRM leads (the leads the sales team actually received).
        public decimal? CostPerLead { get; set; }
        public int Queries { get; set; }
        public int QueriesOpen { get; set; }
        public int QueriesJunk { get; set; }
        public decimal? CostPerQuery { get; set; }
        public List<AdCampaignQueryDto> QueryRows { get; set; } = new();
        /// Ad account currency (USD) and the configured USD -> BDT estimate (null = not set).
        public string Currency { get; set; } = "USD";
        public decimal? UsdToBdt { get; set; }
        public decimal? Cpc { get; set; }
        public decimal? Cpm { get; set; }
        public decimal? AvgFrequency { get; set; }
        public long LinkClicks { get; set; }
        public int Messages { get; set; }
        public int Results { get; set; }
        public decimal? CostPerResult { get; set; }
        public string? Cta { get; set; }
        public List<AdCampaignLeadDto> Leads { get; set; } = new();
        public long? LastSyncedAt { get; set; }
        public bool SyncConfigured { get; set; }
    }
}
