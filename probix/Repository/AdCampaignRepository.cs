using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Media;
using ProBix.Entity.Submission;
using ProBix.Model.Media;
using ProBix.Model.Media.Dto;
using ProBix.Service.Media;
using System.Text.Json;

namespace ProBix.Repository
{
    /// Read side of ad campaigns. Writes go through IAdCampaignService.
    public interface IAdCampaignRepository
    {
        Task<List<AdCampaignListDto>> GetListAsync(AdCampaignListQuery query);
        Task<object> GetCountsAsync();
        Task<List<AdPropertyOptionDto>> GetPropertyOptionsAsync(string? search);
        Task<AdCampaignDetailDto?> GetDetailAsync(int id);
        Task<List<AdPlanningOptionDto>> GetPlanningOptionsAsync(string? search);
        Task<AdPerformanceDto?> GetPerformanceAsync(int id, int? fromDate, int? toDate, bool syncConfigured, decimal usdToBdt);
    }

    public class AdCampaignRepository : IAdCampaignRepository
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly AppDbContext _db;

        public AdCampaignRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<AdCampaignListDto>> GetListAsync(AdCampaignListQuery q)
        {
            var query = _db.AdCampaigns.AsNoTracking();

            var statuses = (q.Statuses ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var v) ? (AdCampaignStatus?)v : null)
                .Where(s => s.HasValue).Select(s => s!.Value).ToList();
            if (statuses.Count > 0) query = query.Where(c => statuses.Contains(c.Status));
            if (q.RequestId.HasValue) query = query.Where(c => c.RequestId == q.RequestId.Value);
            query = ByDelivery(query, q.Delivery);
            if (q.Unlinked) query = query.Where(c => c.Source == "meta" && c.ProductId == null);
            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim();
                query = query.Where(c => c.Name.Contains(s) || c.MetaAdId!.Contains(s) || c.Product!.PropertyId!.Contains(s)
                                         || c.Product.Road.Contains(s) || c.Product.Area!.Name!.Contains(s));
            }

            return await Project<AdCampaignListDto>(query)
                .OrderByDescending(c => c.CreatedAt)
                .Take(500)
                .ToListAsync();
        }

        private static readonly AdCampaignStatus[] OnAir = { AdCampaignStatus.Published, AdCampaignStatus.Paused };

        /// Meta's effective statuses that mean something is wrong or being checked (as opposed to a plain pause).
        private static readonly string[] Troubled = { "DISAPPROVED", "WITH_ISSUES", "PENDING_REVIEW", "IN_PROCESS", "PENDING_BILLING_INFO" };
        private static readonly string[] SwitchedOff = { "PAUSED", "CAMPAIGN_PAUSED", "ADSET_PAUSED" };

        private static IQueryable<AdCampaign> ByDelivery(IQueryable<AdCampaign> query, string? delivery) => delivery switch
        {
            "live" => query.Where(c => c.MetaEffectiveStatus == "ACTIVE"),
            "attention" => query.Where(c => c.MetaEffectiveStatus != null && Troubled.Contains(c.MetaEffectiveStatus)),
            "paused" => query.Where(c => c.MetaEffectiveStatus != null && SwitchedOff.Contains(c.MetaEffectiveStatus)),
            _ => query,
        };

        /// Tab badges of the campaign screen.
        public async Task<object> GetCountsAsync()
        {
            var all = _db.AdCampaigns.AsNoTracking();
            var planned = new[] { AdCampaignStatus.Draft, AdCampaignStatus.Planned, AdCampaignStatus.ReadyToPublish, AdCampaignStatus.Failed };
            var ended = new[] { AdCampaignStatus.Completed, AdCampaignStatus.Cancelled };
            return new
            {
                live = await all.CountAsync(c => c.MetaEffectiveStatus == "ACTIVE"),
                attention = await all.CountAsync(c => c.MetaEffectiveStatus != null && Troubled.Contains(c.MetaEffectiveStatus)),
                paused = await all.CountAsync(c => c.MetaEffectiveStatus != null && SwitchedOff.Contains(c.MetaEffectiveStatus)),
                planned = await all.CountAsync(c => planned.Contains(c.Status)),
                ended = await all.CountAsync(c => ended.Contains(c.Status)),
                unlinked = await all.CountAsync(c => c.Source == "meta" && c.ProductId == null && c.MetaEffectiveStatus == "ACTIVE"),
            };
        }

        public async Task<AdCampaignDetailDto?> GetDetailAsync(int id)
        {
            var dto = await Project<AdCampaignDetailDto>(_db.AdCampaigns.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync();
            if (dto == null) return null;

            var c = await _db.AdCampaigns.AsNoTracking().FirstAsync(x => x.Id == id);
            dto.Locations = Parse<List<AdLocationTarget>>(c.AudienceLocations) ?? new();
            dto.Interests = Parse<List<AdInterestTarget>>(c.AudienceInterests) ?? new();
            dto.ImageIds = Parse<List<int>>(c.ImageIds) ?? new();
            dto.AgeMin = c.AgeMin;
            dto.AgeMax = c.AgeMax;
            dto.Gender = c.Gender;
            dto.AudienceNote = c.AudienceNote;
            dto.PrimaryText = c.PrimaryText;
            dto.Headline = c.Headline;
            dto.Description = c.Description;
            dto.VideoLink = c.VideoLink;
            dto.LeadFormId = c.LeadFormId;
            dto.MetaCampaignId = c.MetaCampaignId;
            dto.MetaAdSetId = c.MetaAdSetId;
            return dto;
        }

        public async Task<List<AdPropertyOptionDto>> GetPropertyOptionsAsync(string? search)
        {
            var query = _db.ProductBasicInfo.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(p => (p.PropertyId != null && p.PropertyId.Contains(s)) || p.HouseNo.Contains(s) || p.Road.Contains(s)
                                         || (p.Area != null && p.Area.Name != null && p.Area.Name.Contains(s)));
            }

            var rows = await query.OrderByDescending(p => p.Id).Take(50)
                .Select(p => new { p.Id, p.PropertyId, p.HouseNo, p.Road, Area = p.Area != null ? p.Area.Name : null })
                .ToListAsync();
            return rows.Select(r => new AdPropertyOptionDto
            {
                ProductId = r.Id,
                PiCode = r.PropertyId,
                Label = string.Join(" · ", new[]
                {
                    r.PropertyId,
                    string.Join(", ", new[] { string.IsNullOrWhiteSpace(r.HouseNo) ? null : $"House {r.HouseNo}", r.Road, r.Area }.Where(x => !string.IsNullOrWhiteSpace(x))),
                }.Where(x => !string.IsNullOrWhiteSpace(x))),
            }).ToList();
        }

        public async Task<List<AdPlanningOptionDto>> GetPlanningOptionsAsync(string? search)
        {
            var statuses = AdCampaignService.PlannableStatuses;
            var query = _db.MediaRequests.AsNoTracking().Where(r => statuses.Contains(r.Status));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(r => r.Product!.PropertyId!.Contains(s) || r.Product.HouseNo.Contains(s)
                                         || r.Product.Road.Contains(s) || r.Product.Area!.Name!.Contains(s));
            }

            var rows = await query
                .OrderByDescending(r => r.StatusChangedAt)
                .Take(100)
                .Select(r => new
                {
                    r.Id,
                    r.ProductId,
                    r.Status,
                    r.Product!.PropertyId,
                    r.Product.HouseNo,
                    r.Product.Road,
                    Area = r.Product.Area != null ? r.Product.Area.Name : null,
                    ReadyAt = r.EditTasks!.Max(t => (long?)t.EstCompleteAt),
                    Campaigns = r.Campaigns!.Count(c => c.Status != AdCampaignStatus.Cancelled),
                })
                .ToListAsync();

            return rows.Select(r => new AdPlanningOptionDto
            {
                RequestId = r.Id,
                ProductId = r.ProductId,
                PiCode = r.PropertyId,
                Status = r.Status,
                EditingReadyAt = r.ReadyAt,
                CampaignCount = r.Campaigns,
                Label = string.Join(" · ", new[]
                {
                    r.PropertyId,
                    string.Join(", ", new[] { $"House {r.HouseNo}", r.Road, r.Area }.Where(x => !string.IsNullOrWhiteSpace(x))),
                }.Where(x => !string.IsNullOrWhiteSpace(x))),
            }).ToList();
        }

        public async Task<AdPerformanceDto?> GetPerformanceAsync(int id, int? fromDate, int? toDate, bool syncConfigured, decimal usdToBdt)
        {
            var campaign = await _db.AdCampaigns.AsNoTracking().Where(c => c.Id == id)
                .Select(c => new { c.Id, c.LastSyncedAt, c.Currency, c.Cta, c.LeadGoal }).FirstOrDefaultAsync();
            if (campaign == null) return null;

            var daysQuery = _db.AdPerformanceDaily.AsNoTracking().Where(p => p.CampaignId == id);
            if (fromDate.HasValue) daysQuery = daysQuery.Where(p => p.Date >= fromDate.Value);
            if (toDate.HasValue) daysQuery = daysQuery.Where(p => p.Date <= toDate.Value);

            var days = await daysQuery.OrderBy(p => p.Date).Select(p => new AdPerformanceDayDto
            {
                Date = p.Date,
                Impressions = p.Impressions,
                Reach = p.Reach,
                Clicks = p.Clicks,
                Ctr = p.Ctr,
                Spend = p.Spend,
                Leads = p.Leads,
                CostPerLead = p.CostPerLead,
                Cpc = p.Cpc,
                Cpm = p.Cpm,
                LinkClicks = p.LinkClicks,
                Messages = p.Messages,
                Results = p.Results,
                CostPerResult = p.CostPerResult,
            }).ToListAsync();

            var leads = await _db.Leads.AsNoTracking()
                .Where(l => l.AdCampaignId == id)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new AdCampaignLeadDto
                {
                    LeadId = l.Id,
                    ClientName = l.ClientInformation != null ? l.ClientInformation.FullName : null,
                    Phone = l.ClientInformation != null ? l.ClientInformation.Phone : null,
                    CreatedAt = l.CreatedAt,
                })
                .ToListAsync();

            var queryRows = await _db.AdQueries.AsNoTracking()
                .Where(q => q.AdCampaignId == id && q.Status != AdQueryStatus.Moved)
                .OrderByDescending(q => q.ReceivedAt)
                .Select(q => new AdCampaignQueryDto
                {
                    Id = q.Id,
                    ClientName = q.ClientName,
                    Phone = q.Phone,
                    ReceivedAt = q.ReceivedAt,
                    Status = (int)q.Status,
                    Stage = q.Stage == null ? (int?)null : (int)q.Stage,
                    AssigneeName = _db.Users.Where(u => u.Id == q.AssigneeId).Select(u => u.Name).FirstOrDefault(),
                })
                .ToListAsync();

            // Owners campaigns: their submissions are listed beside (or instead of) form queries, and a converted one is a "lead".
            var ownerRows = await _db.PropertySubmissions.AsNoTracking()
                .Where(s => s.AdCampaignId == id)
                .OrderByDescending(s => s.CreatedAt)
                .Select(s => new AdCampaignQueryDto
                {
                    Id = s.Id,
                    ClientName = s.Name,
                    Phone = s.Phone,
                    ReceivedAt = s.CreatedAt,
                    Status = s.Status == ESubmissionStatus.Converted ? (int)AdQueryStatus.Converted
                        : (s.Status == ESubmissionStatus.Rejected || s.Status == ESubmissionStatus.Duplicate) ? (int)AdQueryStatus.Junk
                        : (int)AdQueryStatus.Open,
                    AssigneeName = s.AssignedUser != null ? s.AssignedUser.Name : null,
                    IsOwner = true,
                })
                .ToListAsync();
            var ownerConverted = ownerRows.Count(r => r.Status == (int)AdQueryStatus.Converted);
            queryRows = queryRows.Concat(ownerRows).OrderByDescending(r => r.ReceivedAt).ToList();
            var crmLeadCount = leads.Count + ownerConverted;

            var spend = days.Sum(d => d.Spend);
            var impressions = days.Sum(d => d.Impressions);
            var clicks = days.Sum(d => d.Clicks);
            var results = days.Sum(d => d.Results);
            var withFreq = await daysQuery.Where(p => p.Frequency > 0).Select(p => (decimal?)p.Frequency).ToListAsync();

            return new AdPerformanceDto
            {
                Days = days,
                Spend = spend,
                Impressions = impressions,
                Reach = days.Sum(d => d.Reach),
                Clicks = clicks,
                Ctr = impressions > 0 ? Math.Round(clicks * 100m / impressions, 2) : null,
                MetaLeads = days.Sum(d => d.Leads),
                LeadGoal = (int)campaign.LeadGoal,
                CrmLeads = crmLeadCount,
                CostPerLead = crmLeadCount > 0 ? Math.Round(spend / crmLeadCount, 2) : null,
                Queries = queryRows.Count,
                QueriesOpen = queryRows.Count(q => q.Status == (int)AdQueryStatus.Open),
                QueriesJunk = queryRows.Count(q => q.Status == (int)AdQueryStatus.Junk),
                // Probix only holds the forms filled after Meta was connected; against Meta's own count the figure would mislead.
                CostPerQuery = queryRows.Count > 0 && queryRows.Count * 10 >= days.Sum(d => d.Leads) * 9 ? Math.Round(spend / queryRows.Count, 2) : null,
                QueryRows = queryRows,
                Leads = leads,
                Currency = campaign.Currency ?? "USD",
                UsdToBdt = usdToBdt > 0 ? usdToBdt : null,
                Cpc = clicks > 0 ? Math.Round(spend / clicks, 4) : null,
                Cpm = impressions > 0 ? Math.Round(spend * 1000m / impressions, 4) : null,
                AvgFrequency = withFreq.Count > 0 ? Math.Round(withFreq.Average()!.Value, 2) : null,
                LinkClicks = days.Sum(d => d.LinkClicks),
                Messages = days.Sum(d => d.Messages),
                Results = results,
                CostPerResult = results > 0 ? Math.Round(spend / results, 2) : null,
                Cta = campaign.Cta,
                LastSyncedAt = campaign.LastSyncedAt,
                SyncConfigured = syncConfigured,
            };
        }

        private IQueryable<T> Project<T>(IQueryable<AdCampaign> query) where T : AdCampaignListDto, new()
        {
            return query.Select(c => new T
            {
                Id = c.Id,
                RequestId = c.RequestId,
                ProductId = c.ProductId,
                PiCode = c.Product!.PropertyId,
                HouseNo = c.Product.HouseNo,
                Road = c.Product.Road,
                AreaName = c.Product.Area != null ? c.Product.Area.Name : null,
                RequestStatus = c.Request != null ? c.Request.Status : (MediaRequestStatus?)null,
                EditingReadyAt = c.Request != null ? c.Request.EditTasks!.Max(t => (long?)t.EstCompleteAt) : null,
                Source = c.Source,
                Currency = c.Currency,
                Cta = c.Cta,
                MetaCampaignName = c.MetaCampaignName,
                MetaAdSetName = c.MetaAdSetName,
                Name = c.Name,
                Platform = c.Platform,
                Objective = c.Objective,
                BudgetType = c.BudgetType,
                BudgetAmount = c.BudgetAmount,
                PlannedStartAt = c.PlannedStartAt,
                PlannedEndAt = c.PlannedEndAt,
                Status = c.Status,
                PublishMode = c.PublishMode,
                MetaAdId = c.MetaAdId,
                MetaEffectiveStatus = c.MetaEffectiveStatus,
                LastError = c.LastError,
                PublishedAt = c.PublishedAt,
                LastSyncedAt = c.LastSyncedAt,
                CreatedAt = c.CreatedAt,
                CreatedBy = _db.Users.Where(u => u.Id == c.CreatedBy)
                    .Select(u => new UserRefDto { Id = u.Id, Name = u.Name, EmployeeId = u.EmployeeId, ImgUrl = u.ImgUrl })
                    .FirstOrDefault(),
                Spend = c.Performance!.Sum(p => (decimal?)p.Spend) ?? 0,
                Impressions = c.Performance!.Sum(p => (long?)p.Impressions) ?? 0,
                Clicks = c.Performance!.Sum(p => (long?)p.Clicks) ?? 0,
                MetaLeads = c.Performance!.Sum(p => (int?)p.Leads) ?? 0,
                Queries = _db.AdQueries.Count(q => q.AdCampaignId == c.Id && q.Status != AdQueryStatus.Moved) + _db.PropertySubmissions.Count(s => s.AdCampaignId == c.Id),
                // An owner who became a property counts like a buyer who became a lead.
                CrmLeads = _db.Leads.Count(l => l.AdCampaignId == c.Id) + _db.PropertySubmissions.Count(s => s.AdCampaignId == c.Id && s.Status == ESubmissionStatus.Converted),
                LeadGoal = (int)c.LeadGoal,
                QueryAssigneeId = c.QueryAssigneeId,
                QueryAssigneeIds = c.QueryAssigneeIds,
                QueryPurpose = (int?)c.QueryPurpose,
                QueryPropertyTypeId = c.QueryPropertyTypeId,
                QueryAreaId = c.QueryAreaId,
                LinkClicks = c.Performance!.Sum(p => (long?)p.LinkClicks) ?? 0,
                Results = c.Performance!.Sum(p => (int?)p.Results) ?? 0,
                CostPerResult = null,
            });
        }

        private static T? Parse<T>(string? json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonSerializer.Deserialize<T>(json, Json); }
            catch (JsonException) { return null; }
        }
    }
}
