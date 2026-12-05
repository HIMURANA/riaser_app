using System.Text;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Master;
using ProBix.Entity.Media;
using ProBix.Entity.Notification;
using ProBix.Entity.Product;
using LeadEntity = ProBix.Entity.Lead.Lead;

namespace ProBix.Service.Media.Meta
{
    /// Lead-ad submissions -> call-center queries (AdQueryService). Was: straight into CRM leads (plan §8 C). Fed by the leadgen webhook (through MetaLeadQueue) and by the
    /// nightly reconciliation. Idempotent on leads.meta_leadgen_id, so both paths can see the same lead safely.
    public interface IMetaLeadIngestService
    {
        /// Fetches the lead from Meta and creates it unless it already exists. True when a lead was created.
        Task<bool> IngestAsync(string leadgenId, CancellationToken ct = default);

        /// Creates a lead already fetched from Meta unless it already exists. True when a lead was created.
        Task<bool> IngestAsync(MetaLead metaLead, CancellationToken ct = default);

        /// Re-reads recent leads of every live campaign's lead form and ingests the ones the webhook missed.
        Task<int> ReconcileAsync(CancellationToken ct = default);
    }

    public class MetaLeadIngestService : IMetaLeadIngestService
    {
        public const string FacebookAdSourceName = "Facebook Ad";

        private static readonly AdCampaignStatus[] LiveStatuses = { AdCampaignStatus.Published, AdCampaignStatus.Paused };

        // Fields that land on ClientInformation; every other answer goes into the lead comment.
        private static readonly string[] NameFields = { "full_name", "name" };
        private static readonly string[] PhoneFields = { "phone_number", "phone" };
        private static readonly string[] EmailFields = { "email" };

        private readonly AppDbContext _db;
        private readonly MetaGraphClient _meta;
        private readonly INotificationService _notifications;
        private readonly IMediaActorResolver _actors;
        private readonly IAdQueryService _queries;
        private readonly ProBix.Service.Submission.ISubmissionService _submissions;
        private readonly MetaMarketingOptions _options;
        private readonly ILogger<MetaLeadIngestService> _logger;

        public MetaLeadIngestService(AppDbContext db, MetaGraphClient meta, INotificationService notifications,
            IMediaActorResolver actors, IAdQueryService queries, ProBix.Service.Submission.ISubmissionService submissions, IOptions<MetaMarketingOptions> options, ILogger<MetaLeadIngestService> logger)
        {
            _db = db;
            _meta = meta;
            _notifications = notifications;
            _actors = actors;
            _queries = queries;
            _submissions = submissions;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<bool> IngestAsync(string leadgenId, CancellationToken ct = default)
        {
            if (await ExistsAsync(leadgenId, ct)) return false;
            var metaLead = await _meta.GetLeadAsync(leadgenId, ct);
            return await IngestAsync(metaLead, ct);
        }

        public async Task<bool> IngestAsync(MetaLead metaLead, CancellationToken ct = default)
        {
            if (await ExistsAsync(metaLead.Id, ct)) return false;

            var campaign = string.IsNullOrEmpty(metaLead.AdId) ? null : await _db.AdCampaigns
                .Where(c => c.MetaAdId == metaLead.AdId)
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync(ct);

            try
            {
                // An "Owners" campaign collects people who want to list a property: they go to the Owner Follow-up panel, not to Form Queries.
                if (campaign?.LeadGoal == AdLeadGoal.Owners)
                {
                    var submission = await _submissions.CreateFromMetaAsync(metaLead, campaign, ct);
                    if (submission == null) return false;
                    _logger.LogInformation("Meta lead {LeadgenId} -> owner submission {Code} (campaign {CampaignId}).", metaLead.Id, submission.Code, campaign.Id);
                    return true;
                }

                // The call center follows the query up; a promising one is converted into a lead from the Queries screen.
                var query = await _queries.CreateFromMetaAsync(metaLead, campaign, ct);
                _logger.LogInformation("Meta lead {LeadgenId} -> query {QueryId} (campaign {CampaignId}).", metaLead.Id, query.Id, campaign?.Id);
                return true;
            }
            catch (DbUpdateException)
            {
                // The webhook worker and the reconciliation picked up the same lead at once; the other one won.
                _db.ChangeTracker.Clear();
                if (await ExistsAsync(metaLead.Id, CancellationToken.None)) return false;
                throw;
            }
        }

        public async Task<int> ReconcileAsync(CancellationToken ct = default)
        {
            if (!_meta.IsConfigured) return 0;

            var formIds = await _db.AdCampaigns
                .Where(c => LiveStatuses.Contains(c.Status) && c.LeadFormId != null && c.LeadFormId != "")
                .Select(c => c.LeadFormId!)
                .Distinct()
                .ToListAsync(ct);

            var since = DateTimeOffset.UtcNow.AddDays(-Math.Max(1, _options.LeadReconcileLookbackDays)).ToUnixTimeSeconds();
            var created = 0;
            foreach (var formId in formIds)
            {
                try
                {
                    var leads = await _meta.GetFormLeadsAsync(formId, since, ct);
                    var ids = leads.Select(l => l.Id).ToList();
                    var known = (await _db.AdQueries.Where(q => ids.Contains(q.MetaLeadgenId)).Select(q => q.MetaLeadgenId).ToListAsync(ct))
                        .Concat(await _db.Leads.Where(l => l.MetaLeadgenId != null && ids.Contains(l.MetaLeadgenId)).Select(l => l.MetaLeadgenId!).ToListAsync(ct))
                        .Concat(await _db.PropertySubmissions.Where(s => s.MetaLeadgenId != null && ids.Contains(s.MetaLeadgenId)).Select(s => s.MetaLeadgenId!).ToListAsync(ct))
                        .ToHashSet();

                    foreach (var metaLead in leads.Where(l => !known.Contains(l.Id)))
                    {
                        try
                        {
                            if (await IngestAsync(metaLead with { FormId = metaLead.FormId ?? formId }, ct)) created++;
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            _logger.LogError(ex, "Reconciling Meta lead {LeadgenId} failed.", metaLead.Id);
                            _db.ChangeTracker.Clear();
                        }
                    }
                }
                catch (MetaGraphException ex)
                {
                    _logger.LogError("Reading leads of Meta form {FormId} failed: {Message}", formId, ex.Message);
                }
            }
            return created;
        }

        private async Task<bool> ExistsAsync(string leadgenId, CancellationToken ct) =>
            await _db.AdQueries.AnyAsync(q => q.MetaLeadgenId == leadgenId, ct)
            || await _db.Leads.AnyAsync(l => l.MetaLeadgenId == leadgenId, ct)
            || await _db.PropertySubmissions.AnyAsync(s => s.MetaLeadgenId == leadgenId, ct);
    }

    /// Hands leadgen ids from the webhook (which must answer Meta within 5 s) to MetaLeadWebhookWorker.
    public class MetaLeadQueue
    {
        private readonly Channel<string> _channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });

        public bool Enqueue(string leadgenId) => _channel.Writer.TryWrite(leadgenId);

        public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
    }

    /// Ingests queued webhook leads one at a time. A failure is only logged; the nightly reconciliation retries it.
    public class MetaLeadWebhookWorker : BackgroundService
    {
        private readonly MetaLeadQueue _queue;
        private readonly IServiceProvider _services;
        private readonly IOptionsMonitor<MetaMarketingOptions> _options;
        private readonly ILogger<MetaLeadWebhookWorker> _logger;

        public MetaLeadWebhookWorker(MetaLeadQueue queue, IServiceProvider services,
            IOptionsMonitor<MetaMarketingOptions> options, ILogger<MetaLeadWebhookWorker> logger)
        {
            _queue = queue;
            _services = services;
            _options = options;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await foreach (var leadgenId in _queue.ReadAllAsync(stoppingToken))
                {
                    if (!_options.CurrentValue.IsConfigured)
                    {
                        _logger.LogWarning("Meta lead {LeadgenId} not fetched: MetaMarketing:AccessToken is not set.", leadgenId);
                        continue;
                    }

                    try
                    {
                        using var scope = _services.CreateScope();
                        var ingest = scope.ServiceProvider.GetRequiredService<IMetaLeadIngestService>();
                        await ingest.IngestAsync(leadgenId, stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogError(ex, "Ingesting Meta lead {LeadgenId} failed; the nightly reconciliation will retry.", leadgenId);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        }
    }

    /// Nightly at 02:00 local time: pulls recent leads of every live campaign's form and ingests any the webhook missed.
    /// Idle (but alive) until MetaMarketing:AccessToken is configured.
    public class MetaLeadReconciliationService : BackgroundService
    {
        private const int RunHourLocal = 2;

        private readonly IServiceProvider _services;
        private readonly IOptionsMonitor<MetaMarketingOptions> _options;
        private readonly ILogger<MetaLeadReconciliationService> _logger;

        public MetaLeadReconciliationService(IServiceProvider services, IOptionsMonitor<MetaMarketingOptions> options,
            ILogger<MetaLeadReconciliationService> logger)
        {
            _services = services;
            _options = options;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var target = now.Date.AddHours(RunHourLocal);
                if (now >= target) target = target.AddDays(1);
                await Task.Delay(target - now, stoppingToken);

                if (!_options.CurrentValue.IsConfigured) continue;

                try
                {
                    using var scope = _services.CreateScope();
                    var ingest = scope.ServiceProvider.GetRequiredService<IMetaLeadIngestService>();
                    var created = await ingest.ReconcileAsync(stoppingToken);
                    _logger.LogInformation("Meta lead reconciliation done: {Count} missed lead(s) ingested.", created);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Meta lead reconciliation failed.");
                }
            }
        }
    }
}
