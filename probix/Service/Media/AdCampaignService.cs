using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Media;
using ProBix.Entity.Notification;
using ProBix.Model.Media;
using ProBix.Service.Media.Meta;
using System.Security.Claims;
using System.Text.Json;

namespace ProBix.Service.Media
{
    /// SEO's ad campaigns. Ads are created in Meta; Probix only reads them: it imports every ad of the ad account, follows
    /// its delivery status and pulls daily performance (cost, clicks, CTA, leads, messages). A plan made in Probix can be
    /// linked to its Meta ad, and an imported ad can be attached to a property. Errors are MediaWorkflowException (→ 4xx).
    public interface IAdCampaignService
    {
        Task<AdCampaign> CreateAsync(ClaimsPrincipal actor, AdCampaignSaveRequest input);
        Task<AdCampaign> UpdateAsync(ClaimsPrincipal actor, int campaignId, AdCampaignSaveRequest input);
        Task<AdCampaign> CancelAsync(ClaimsPrincipal actor, int campaignId);

        /// Pulls every ad of the Meta ad account (name, campaign, budget, CTA, delivery status) into Probix.
        Task<int> ImportAdsAsync(CancellationToken ct = default);

        /// Attaches an imported Meta ad (and its numbers) to a plan SEO made for a property.
        Task<AdCampaign> LinkMetaAdAsync(ClaimsPrincipal actor, int planId, int importedId);

        /// Attaches an imported Meta ad to the property of a shoot request.
        Task<AdCampaign> AssignPropertyAsync(ClaimsPrincipal actor, int campaignId, int productId);

        /// Pulls insights + delivery status from Meta. All live campaigns when campaignId is null.
        Task<int> SyncInsightsAsync(int? campaignId = null, CancellationToken ct = default);
    }

    public class AdCampaignService : IAdCampaignService
    {
        public static readonly MediaRequestStatus[] PlannableStatuses =
        {
            MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.EditingScheduled, MediaRequestStatus.EditingDone,
            MediaRequestStatus.MediaUploaded, MediaRequestStatus.Completed,
        };

        private static readonly AdCampaignStatus[] EditableStatuses =
            { AdCampaignStatus.Draft, AdCampaignStatus.Planned, AdCampaignStatus.ReadyToPublish, AdCampaignStatus.Failed };

        public static readonly AdCampaignStatus[] LiveStatuses = { AdCampaignStatus.Published, AdCampaignStatus.Paused };

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly INotificationService _notifications;
        private readonly MetaGraphClient _meta;
        private readonly ILogger<AdCampaignService> _logger;

        public AdCampaignService(AppDbContext db, IMenuPermissionChecker permissions, INotificationService notifications,
            MetaGraphClient meta, ILogger<AdCampaignService> logger)
        {
            _db = db;
            _permissions = permissions;
            _notifications = notifications;
            _meta = meta;
            _logger = logger;
        }

        public async Task<AdCampaign> CreateAsync(ClaimsPrincipal actor, AdCampaignSaveRequest input)
        {
            await RequireWriteAsync(actor);

            var request = await _db.MediaRequests.FirstOrDefaultAsync(r => r.Id == input.RequestId)
                ?? throw new MediaWorkflowException("Shoot request not found.", 404);
            if (!PlannableStatuses.Contains(request.Status))
                throw new MediaWorkflowException("Campaigns can be planned once the property has its PI code.", 409);

            var campaign = new AdCampaign { RequestId = request.Id, ProductId = request.ProductId, Status = AdCampaignStatus.Planned };
            await ApplyAsync(campaign, input);

            _db.AdCampaigns.Add(campaign);
            await _db.SaveChangesAsync();
            return campaign;
        }

        public async Task<AdCampaign> UpdateAsync(ClaimsPrincipal actor, int campaignId, AdCampaignSaveRequest input)
        {
            await RequireWriteAsync(actor);
            var campaign = await LoadAsync(campaignId);
            if (!EditableStatuses.Contains(campaign.Status))
                throw new MediaWorkflowException("A published campaign can't be re-planned. Change it in Meta Ads Manager.", 409);
            if (campaign.Source != "plan")
                throw new MediaWorkflowException("This ad comes from Meta. Change it in Ads Manager.", 409);

            await ApplyAsync(campaign, input);
            if (campaign.Status == AdCampaignStatus.Failed) campaign.Status = AdCampaignStatus.Planned;
            await _db.SaveChangesAsync();
            return campaign;
        }

        public async Task<AdCampaign> CancelAsync(ClaimsPrincipal actor, int campaignId)
        {
            await RequireWriteAsync(actor);
            var campaign = await LoadAsync(campaignId);
            if (campaign.MetaAdId != null || !EditableStatuses.Contains(campaign.Status))
                throw new MediaWorkflowException("Only a plan without a Meta ad can be cancelled.", 409);
            campaign.Status = AdCampaignStatus.Cancelled;
            await _db.SaveChangesAsync();
            return campaign;
        }

        public async Task<AdCampaign> LinkMetaAdAsync(ClaimsPrincipal actor, int planId, int importedId)
        {
            await RequireWriteAsync(actor);
            if (planId == importedId) throw new MediaWorkflowException("Pick a different ad.");
            var plan = await LoadAsync(planId);
            var ad = await LoadAsync(importedId);
            if (plan.Source != "plan" || plan.MetaAdId != null)
                throw new MediaWorkflowException("This plan is already linked to a Meta ad.", 409);
            if (ad.Source != "meta" || ad.RequestId != null)
                throw new MediaWorkflowException("That Meta ad is already attached to a property.", 409);

            // The plan takes over the Meta ids and numbers; the imported row disappears (its performance moves with it).
            var performance = await _db.AdPerformanceDaily.Where(p => p.CampaignId == ad.Id).ToListAsync();
            foreach (var p in performance) p.CampaignId = plan.Id;
            var leads = await _db.Leads.Where(l => l.AdCampaignId == ad.Id).ToListAsync();
            foreach (var l in leads) l.AdCampaignId = plan.Id;

            plan.MetaAdId = ad.MetaAdId;
            plan.MetaCampaignId = ad.MetaCampaignId;
            plan.MetaAdSetId = ad.MetaAdSetId;
            plan.MetaCampaignName = ad.MetaCampaignName;
            plan.MetaAdSetName = ad.MetaAdSetName;
            plan.MetaEffectiveStatus = ad.MetaEffectiveStatus;
            plan.Currency = ad.Currency;
            plan.Cta ??= ad.Cta;
            plan.Status = ad.Status;
            plan.PublishedAt = ad.PublishedAt;
            plan.LastSyncedAt = ad.LastSyncedAt;
            ad.MetaAdId = null; // free the unique index before the plan claims it
            await _db.SaveChangesAsync();
            _db.AdCampaigns.Remove(ad);
            await _db.SaveChangesAsync();
            return plan;
        }

        /// Any property can be advertised, not only those that went through the media workflow: the shoot request is
        /// linked when the property has one.
        public async Task<AdCampaign> AssignPropertyAsync(ClaimsPrincipal actor, int campaignId, int productId)
        {
            await RequireWriteAsync(actor);
            var campaign = await LoadAsync(campaignId);
            if (campaign.Source != "meta")
                throw new MediaWorkflowException("Only an ad imported from Meta can be attached to a property.", 409);
            if (!await _db.ProductBasicInfo.AnyAsync(p => p.Id == productId))
                throw new MediaWorkflowException("Property not found.", 404);
            campaign.ProductId = productId;
            campaign.RequestId = await _db.MediaRequests.Where(r => r.ProductId == productId).OrderByDescending(r => r.Id)
                .Select(r => (int?)r.Id).FirstOrDefaultAsync();
            await _db.SaveChangesAsync();
            return campaign;
        }

        // ── Import + insights ────────────────────────────────────────────────────

        public async Task<int> ImportAdsAsync(CancellationToken ct = default)
        {
            if (!_meta.IsConfigured)
                throw new MediaWorkflowException("Meta access isn't set up yet (MetaMarketing:AccessToken).", 503);

            var account = await _meta.GetAccountAsync(ct);
            var ads = await _meta.GetAccountAdsAsync(ct);
            var existing = await _db.AdCampaigns.Where(c => c.MetaAdId != null).ToDictionaryAsync(c => c.MetaAdId!, ct);

            foreach (var ad in ads)
            {
                if (!existing.TryGetValue(ad.Id, out var row))
                {
                    row = new AdCampaign { Source = "meta", MetaAdId = ad.Id, Name = Truncate(ad.Name, 300)!, PublishMode = AdPublishMode.Manual };
                    _db.AdCampaigns.Add(row);
                    existing[ad.Id] = row;
                }

                row.Currency = ad.Currency ?? account.Currency;
                row.MetaCampaignId = ad.CampaignId;
                row.MetaAdSetId = ad.AdSetId;
                row.MetaCampaignName = Truncate(ad.CampaignName, 300);
                row.MetaAdSetName = Truncate(ad.AdSetName, 300);
                row.MetaEffectiveStatus = ad.EffectiveStatus;
                row.PublishedAt ??= ad.CreatedTime;
                row.Status = StatusFor(ad.EffectiveStatus, row.Status);

                // Meta owns an imported ad's description; a plan keeps SEO's own wording.
                if (row.Source == "meta")
                {
                    row.Name = Truncate(ad.Name, 300) ?? row.Name;
                    row.Objective = ObjectiveFor(ad.Objective);
                    row.BudgetType = ad.LifetimeBudget.HasValue && !ad.DailyBudget.HasValue ? AdBudgetType.Lifetime : AdBudgetType.Daily;
                    row.BudgetAmount = ad.DailyBudget ?? ad.LifetimeBudget ?? 0;
                    row.PlannedStartAt = ad.StartTime;
                    row.PlannedEndAt = ad.EndTime;
                    row.Cta = Truncate(ad.Cta, 50);
                    row.Headline = Truncate(ad.Headline, 255);
                    row.PrimaryText = Truncate(ad.Body, 2000);
                }
                else
                {
                    row.Cta ??= Truncate(ad.Cta, 50);
                }
            }

            await _db.SaveChangesAsync(ct);
            return ads.Count;
        }

        private static AdObjective ObjectiveFor(string? metaObjective) => metaObjective?.ToUpperInvariant() switch
        {
            "OUTCOME_LEADS" or "LEAD_GENERATION" => AdObjective.Leads,
            "OUTCOME_TRAFFIC" or "LINK_CLICKS" => AdObjective.Traffic,
            "OUTCOME_AWARENESS" or "BRAND_AWARENESS" or "REACH" => AdObjective.Awareness,
            "MESSAGES" => AdObjective.Messages,
            _ => AdObjective.Engagement,
        };

        private static AdCampaignStatus StatusFor(string? effective, AdCampaignStatus current) => effective switch
        {
            "ACTIVE" => AdCampaignStatus.Published,
            "PAUSED" or "CAMPAIGN_PAUSED" or "ADSET_PAUSED" => AdCampaignStatus.Paused,
            "ARCHIVED" or "DELETED" => AdCampaignStatus.Completed,
            _ => current == AdCampaignStatus.Draft || current == AdCampaignStatus.Planned ? AdCampaignStatus.Published : current, // in review / issues: keep, effective status is shown
        };

        // ── Insights ─────────────────────────────────────────────────────────────

        /// All ads: import the account, back-fill new ones per ad, then one account-level call for the recent days.
        /// One campaign: just that ad.
        public async Task<int> SyncInsightsAsync(int? campaignId = null, CancellationToken ct = default)
        {
            if (!_meta.IsConfigured)
                throw new MediaWorkflowException("Meta access isn't set up yet (MetaMarketing:AccessToken).", 503);

            var local = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(6)); // ad account runs on Asia/Dhaka
            var until = DateOnly.FromDateTime(local.DateTime);

            if (campaignId.HasValue)
            {
                var one = await _db.AdCampaigns.FirstOrDefaultAsync(c => c.Id == campaignId.Value && c.MetaAdId != null, ct)
                    ?? throw new MediaWorkflowException("This campaign has no Meta ad to sync.", 409);
                await SyncAdAsync(one, until, ct);
                await _db.SaveChangesAsync(ct);
                return 1;
            }

            await ImportAdsAsync(ct);

            var campaigns = await _db.AdCampaigns
                .Where(c => c.MetaAdId != null && c.Status != AdCampaignStatus.Cancelled)
                .ToListAsync(ct);

            var synced = 0;
            foreach (var fresh in campaigns.Where(c => c.LastSyncedAt == null))
            {
                try
                {
                    await SyncAdAsync(fresh, until, ct);
                    synced++;
                }
                catch (MetaGraphException ex)
                {
                    fresh.LastError = Truncate(ex.Message, 2000);
                    _logger.LogWarning("Insights back-fill failed for ad {AdId}: {Message}", fresh.MetaAdId, ex.Message);
                }
                await _db.SaveChangesAsync(ct);
            }

            var known = campaigns.Where(c => c.LastSyncedAt != null && c.Status != AdCampaignStatus.Completed).ToList();
            if (known.Count > 0)
            {
                var lookback = Math.Max(2, _meta.Options.SyncLookbackDays);
                var rows = await _meta.GetAccountInsightsAsync(until.AddDays(-lookback), until, ct);
                var byAd = rows.GroupBy(r => r.AdId).ToDictionary(g => g.Key, g => g.Select(r => r.Day).ToList());
                var ids = known.Select(c => c.Id).ToList();
                var oldest = until.AddDays(-lookback);
                var minDate = oldest.Year * 10000 + oldest.Month * 100 + oldest.Day;
                var existing = await _db.AdPerformanceDaily.Where(p => ids.Contains(p.CampaignId) && p.Date >= minDate).ToListAsync(ct);

                foreach (var campaign in known)
                {
                    if (byAd.TryGetValue(campaign.MetaAdId!, out var days))
                        Upsert(campaign, days, existing.Where(p => p.CampaignId == campaign.Id).ToList());
                    campaign.LastSyncedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    campaign.LastError = null;
                    synced++;
                }
                await _db.SaveChangesAsync(ct);
            }
            return synced;
        }

        private async Task SyncAdAsync(AdCampaign campaign, DateOnly until, CancellationToken ct)
        {
            var created = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(campaign.PublishedAt ?? campaign.CreatedAt).ToOffset(TimeSpan.FromHours(6)).DateTime);
            // First sync reads everything since the ad was created (at most 90 days); later ones re-read the last week.
            var since = campaign.LastSyncedAt == null ? Max(created, until.AddDays(-90)) : Max(created, until.AddDays(-7));

            var days = await _meta.GetAdInsightsAsync(campaign.MetaAdId!, since, until, ct);
            var dates = days.Select(d => d.Date).ToList();
            var existing = await _db.AdPerformanceDaily.Where(p => p.CampaignId == campaign.Id && dates.Contains(p.Date)).ToListAsync(ct);
            Upsert(campaign, days, existing);

            campaign.MetaEffectiveStatus = await _meta.GetAdEffectiveStatusAsync(campaign.MetaAdId!, ct);
            campaign.Status = StatusFor(campaign.MetaEffectiveStatus, campaign.Status);
            campaign.LastSyncedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            campaign.LastError = null;
        }

        private void Upsert(AdCampaign campaign, List<MetaInsightDay> days, List<AdPerformanceDaily> existing)
        {
            foreach (var d in days)
            {
                var row = existing.FirstOrDefault(p => p.Date == d.Date);
                if (row == null)
                {
                    row = new AdPerformanceDaily { CampaignId = campaign.Id, Date = d.Date };
                    _db.AdPerformanceDaily.Add(row);
                    existing.Add(row);
                }
                row.Impressions = d.Impressions;
                row.Reach = d.Reach;
                row.Clicks = d.Clicks;
                row.Ctr = d.Ctr;
                row.Cpc = d.Cpc;
                row.Cpm = d.Cpm;
                row.Frequency = d.Frequency;
                row.Spend = d.Spend;
                row.Leads = d.Leads;
                row.Messages = d.Messages;
                row.LinkClicks = d.LinkClicks;
                row.OutboundClicks = d.OutboundClicks;
                row.CostPerLead = d.Leads > 0 ? Math.Round(d.Spend / d.Leads, 2) : null;
                row.Results = d.Leads > 0 ? d.Leads : d.Messages > 0 ? d.Messages : (int)d.LinkClicks;
                row.CostPerResult = row.Results > 0 ? Math.Round(d.Spend / row.Results, 2) : null;
                row.RawJson = d.RawJson;
            }
        }

        // ── Internals ────────────────────────────────────────────────────────────

        /// Copies the plan onto the entity after validating it. Real-estate ads run in Meta's Housing special ad
        /// category, so age/gender narrowing and radii under 15 km are rejected here rather than by Meta later.
        private async Task ApplyAsync(AdCampaign c, AdCampaignSaveRequest input)
        {
            if (string.IsNullOrWhiteSpace(input.Name)) throw new MediaWorkflowException("Give the campaign a name.");
            if (input.BudgetAmount <= 0) throw new MediaWorkflowException("Set a budget.");
            if (input.PlannedStartAt.HasValue && input.PlannedEndAt.HasValue && input.PlannedEndAt <= input.PlannedStartAt)
                throw new MediaWorkflowException("The end date must be after the start date.");
            if (input.BudgetType == AdBudgetType.Lifetime && !input.PlannedEndAt.HasValue)
                throw new MediaWorkflowException("A lifetime budget needs an end date.");

            if (input.Gender != AdGender.All)
                throw new MediaWorkflowException("Housing ads can't target by gender (Meta special ad category).");
            if ((input.AgeMin.HasValue && input.AgeMin != 18) || (input.AgeMax.HasValue && input.AgeMax != 65))
                throw new MediaWorkflowException("Housing ads must target ages 18–65+ (Meta special ad category).");
            if (input.Locations?.Any(l => l.RadiusKm < 15) == true)
                throw new MediaWorkflowException("Housing ads need a location radius of at least 15 km.");

            if (input.PlannedStartAt.HasValue)
            {
                var readyAt = await _db.MediaEditTasks.Where(t => t.RequestId == c.RequestId).MaxAsync(t => (long?)t.EstCompleteAt);
                if (readyAt.HasValue && input.PlannedStartAt < readyAt)
                    throw new MediaWorkflowException("The campaign can't start before editing is estimated to finish.");
            }

            if (input.ImageIds?.Count > 0)
            {
                var valid = await _db.ProductImageVideo.CountAsync(m => input.ImageIds.Contains(m.Id) && m.PropertyId == c.ProductId);
                if (valid != input.ImageIds.Distinct().Count())
                    throw new MediaWorkflowException("Some selected images don't belong to this property.");
            }

            c.Name = input.Name.Trim();
            c.Platform = input.Platform;
            c.Objective = input.Objective;
            c.BudgetType = input.BudgetType;
            c.BudgetAmount = Math.Round(input.BudgetAmount, 2);
            c.PlannedStartAt = input.PlannedStartAt;
            c.PlannedEndAt = input.PlannedEndAt;
            c.AudienceLocations = input.Locations?.Count > 0 ? JsonSerializer.Serialize(input.Locations, Json) : null;
            c.AgeMin = input.AgeMin;
            c.AgeMax = input.AgeMax;
            c.Gender = input.Gender;
            c.AudienceInterests = input.Interests?.Count > 0 ? JsonSerializer.Serialize(input.Interests, Json) : null;
            c.AudienceNote = input.AudienceNote;
            c.PrimaryText = input.PrimaryText;
            c.Headline = input.Headline;
            c.Description = input.Description;
            c.Cta = input.Cta;
            c.ImageIds = input.ImageIds?.Count > 0 ? JsonSerializer.Serialize(input.ImageIds.Distinct(), Json) : null;
            c.VideoLink = string.IsNullOrWhiteSpace(input.VideoLink) ? null : input.VideoLink.Trim();
            c.LeadFormId = string.IsNullOrWhiteSpace(input.LeadFormId) ? null : input.LeadFormId.Trim();
        }

        private async Task<AdCampaign> LoadAsync(int id) =>
            await _db.AdCampaigns.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new MediaWorkflowException("Campaign not found.", 404);

        private async Task<int> RequireWriteAsync(ClaimsPrincipal actor)
        {
            if (!int.TryParse(actor.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
                throw new MediaWorkflowException("Unauthorized User", 401);
            if (!await _permissions.HasAsync(actor, MediaContentKeys.AdCampaign, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to manage ad campaigns.", 403);
            return userId;
        }

        private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

        private static string? Truncate(string? s, int max) => s == null || s.Length <= max ? s : s[..max];
    }

    /// Runs the insights sync every MetaMarketing:SyncIntervalMinutes. Idle (but alive) until the token is configured.
    public class AdInsightsSyncService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<AdInsightsSyncService> _logger;
        private readonly Microsoft.Extensions.Options.IOptionsMonitor<MetaMarketingOptions> _options;

        public AdInsightsSyncService(IServiceProvider services, ILogger<AdInsightsSyncService> logger,
            Microsoft.Extensions.Options.IOptionsMonitor<MetaMarketingOptions> options)
        {
            _services = services;
            _logger = logger;
            _options = options;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); // let startup seeding finish

            while (!stoppingToken.IsCancellationRequested)
            {
                var options = _options.CurrentValue;
                if (options.IsConfigured)
                {
                    try
                    {
                        using var scope = _services.CreateScope();
                        var service = scope.ServiceProvider.GetRequiredService<IAdCampaignService>();
                        var synced = await service.SyncInsightsAsync(null, stoppingToken);
                        if (synced > 0) _logger.LogInformation("Meta insights synced for {Count} campaign(s).", synced);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Meta insights sync failed.");
                    }
                }

                await Task.Delay(TimeSpan.FromMinutes(Math.Max(15, options.SyncIntervalMinutes)), stoppingToken);
            }
        }
    }
}
