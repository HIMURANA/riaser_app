using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ProBix.Model.Media;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Media;
using ProBix.Service.Media.Meta;

namespace ProBix.Controllers.Media
{
    /// SEO ad campaigns: ads are created in Meta; this API imports them, links them to properties and tracks performance.
    /// Reads need ad_campaign Read; writes go through IAdCampaignService (ad_campaign Write). Writes return the refreshed detail.
    [Route("api/ad-campaign")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class AdCampaignController : ControllerBase
    {
        private readonly IAdCampaignService _campaigns;
        private readonly MetaGraphClient _graph;
        private readonly IAdCampaignRepository _repository;
        private readonly IMenuPermissionChecker _permissions;
        private readonly MetaMarketingOptions _meta;
        private readonly ILogger<AdCampaignController> _logger;

        public AdCampaignController(
            IAdCampaignService campaigns,
            MetaGraphClient graph,
            IAdCampaignRepository repository,
            IMenuPermissionChecker permissions,
            IOptions<MetaMarketingOptions> meta,
            ILogger<AdCampaignController> logger)
        {
            _campaigns = campaigns;
            _graph = graph;
            _repository = repository;
            _permissions = permissions;
            _meta = meta.Value;
            _logger = logger;
        }

        /// What the panel can do with Meta right now.
        [HttpGet("meta/config")]
        public Task<IActionResult> GetMetaConfig() => Run(async () =>
        {
            await RequireReadAsync();
            return new
            {
                insights = _meta.IsConfigured && _meta.AdAccountPath != null,
                missing = _graph.MissingSettings(),
                currency = "USD",
                usdToBdt = _meta.UsdToBdtRate > 0 ? _meta.UsdToBdtRate : (decimal?)null,
                apiVersion = _meta.ApiVersion,
            };
        });

        /// type = interest | location. Proxy to Meta targeting search for the audience pickers.
        [HttpGet("meta/targeting")]
        public Task<IActionResult> SearchTargeting([FromQuery] string q, [FromQuery] string type = "interest") => Run(async () =>
        {
            await RequireReadAsync();
            RequireMeta();
            if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2) return new List<MetaTargetingOption>();
            return await _graph.SearchTargetingAsync(type == "location" ? "location" : "interest", q.Trim(), HttpContext.RequestAborted);
        });

        /// The Page's lead forms, for Leads campaigns.
        [HttpGet("meta/lead-forms")]
        public Task<IActionResult> GetLeadForms() => Run(async () =>
        {
            await RequireReadAsync();
            RequireMeta();
            return await _graph.GetLeadFormsAsync(HttpContext.RequestAborted);
        });

        [HttpGet]
        public Task<IActionResult> GetList([FromQuery] AdCampaignListQuery query) => Run(async () =>
        {
            await RequireReadAsync();
            return await _repository.GetListAsync(query);
        });

        [HttpGet("counts")]
        public Task<IActionResult> GetCounts() => Run(async () =>
        {
            await RequireReadAsync();
            return await _repository.GetCountsAsync();
        });

        [HttpGet("{id:int}")]
        public Task<IActionResult> GetById(int id) => Run(async () =>
        {
            await RequireReadAsync();
            return await _repository.GetDetailAsync(id) ?? throw new MediaWorkflowException("Campaign not found.", 404);
        });

        /// Shoot requests a campaign can be planned for (PI code assigned, not closed).
        [HttpGet("planning-options")]
        public Task<IActionResult> GetPlanningOptions([FromQuery] string? search) => Run(async () =>
        {
            await RequireReadAsync();
            return await _repository.GetPlanningOptionsAsync(search);
        });

        /// from / to as yyyyMMdd.
        [HttpGet("{id:int}/performance")]
        public Task<IActionResult> GetPerformance(int id, [FromQuery] int? from, [FromQuery] int? to) => Run(async () =>
        {
            await RequireReadAsync();
            return await _repository.GetPerformanceAsync(id, from, to, _meta.IsConfigured, _meta.UsdToBdtRate)
                   ?? throw new MediaWorkflowException("Campaign not found.", 404);
        });

        [HttpPut]
        public Task<IActionResult> Create([FromBody] AdCampaignSaveRequest body) => Write(async () =>
            (await _campaigns.CreateAsync(User, body)).Id);

        [HttpPatch("{id:int}")]
        public Task<IActionResult> Update(int id, [FromBody] AdCampaignSaveRequest body) => Write(async () =>
            (await _campaigns.UpdateAsync(User, id, body)).Id);

        /// Cancels a plan that has no Meta ad.
        [HttpPost("{id:int}/cancel")]
        public Task<IActionResult> Cancel(int id) => Write(async () =>
            (await _campaigns.CancelAsync(User, id)).Id);

        /// Links an imported Meta ad (body.id) to this plan.
        [HttpPost("{id:int}/link-ad")]
        public Task<IActionResult> LinkAd(int id, [FromBody] AdLinkRequest body) => Write(async () =>
            (await _campaigns.LinkMetaAdAsync(User, id, body.Id)).Id);

        /// Properties an ad can be attached to: any property, newest first, narrowed by PI code, house, road or area.
        [HttpGet("properties")]
        public Task<IActionResult> GetProperties([FromQuery] string? search) => Run(async () =>
        {
            await RequireReadAsync();
            return await _repository.GetPropertyOptionsAsync(search);
        });

        /// Attaches this imported Meta ad to the property (product) body.id.
        [HttpPost("{id:int}/assign-property")]
        public Task<IActionResult> AssignProperty(int id, [FromBody] AdLinkRequest body) => Write(async () =>
            (await _campaigns.AssignPropertyAsync(User, id, body.Id)).Id);

        /// Re-reads the whole ad account now (the background sync does this every few hours).
        [HttpPost("import")]
        public Task<IActionResult> Import() => Run(async () =>
        {
            if (!await _permissions.HasAsync(User, MediaContentKeys.AdCampaign, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to manage ad campaigns.", 403);
            return new { synced = await _campaigns.SyncInsightsAsync(null, HttpContext.RequestAborted) };
        });

        [HttpPost("{id:int}/sync")]
        public Task<IActionResult> Sync(int id) => Write(async () =>
        {
            if (!await _permissions.HasAsync(User, MediaContentKeys.AdCampaign, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to manage ad campaigns.", 403);
            await _campaigns.SyncInsightsAsync(id);
            return id;
        });

        // ── Helpers ──────────────────────────────────────────────────────────────

        private Task<IActionResult> Write(Func<Task<int>> action) => Run(async () =>
        {
            var id = await action();
            return await _repository.GetDetailAsync(id);
        });

        private async Task<IActionResult> Run<T>(Func<Task<T>> action)
        {
            try
            {
                return Ok(new { success = true, data = await action() });
            }
            catch (MediaWorkflowException ex)
            {
                return StatusCode(ex.StatusCode, new { success = false, message = ex.Message });
            }
            catch (MetaGraphException ex)
            {
                return StatusCode(502, new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ad campaign API failed");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        private void RequireMeta()
        {
            if (!_meta.IsConfigured)
                throw new MediaWorkflowException("Meta access isn't set up yet (MetaMarketing:AccessToken).", 503);
        }

        private async Task RequireReadAsync()
        {
            if (!await _permissions.HasAsync(User, MediaContentKeys.AdCampaign, EPermissionType.Read))
                throw new MediaWorkflowException("You don't have access to ad campaigns.", 403);
        }
    }
}
