using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;

namespace ProBix.Service
{
    public interface ILeadFollowUpSlaService
    {
        /// <summary>Starts the follow-up clock for freshly assigned/transferred leads.</summary>

        Task StartAsync(IEnumerable<int> leadIds, int assigneeId, long dueAt);

        /// <summary>The follow-up deadline (Unix ms) for a lead assigned right now: the configured limit counted in office time. Read-only.</summary>
        Task<long> GetDueAtAsync();

        /// <summary>Records the seller's first follow-up on a lead (no-op if none is pending for them).</summary>
        Task MarkFollowedUpAsync(int leadId, int userId);

        /// <summary>Flags every pending row whose deadline has passed as missed. Returns each (LeadId, previous AssigneeId) so the caller can notify Customer Care to reassign.</summary>
        Task<List<(int LeadId, int AssigneeId)>> ExpireOverdueAsync(CancellationToken ct = default);

        /// <summary>Builds SLA rows for assignments made before the feature existed (idempotent). Returns rows created.</summary>
        Task<int> BackfillAsync(CancellationToken ct = default);
    }

    public class LeadFollowUpSlaService : ILeadFollowUpSlaService
    {
        private readonly AppDbContext _db;

        public LeadFollowUpSlaService(AppDbContext db) => _db = db;

        private static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();
        private static DateTime FromMs(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime;

        public async Task<long> GetDueAtAsync()
        {
            var schedule = await OfficeSchedule.LoadAsync(_db);
            return ToMs(schedule.AddOfficeMinutes(DateTime.Now, Math.Round(schedule.LeadFollowUpHours * 60)));
        }

        public async Task StartAsync(IEnumerable<int> leadIds, int assigneeId, long dueAt)
        {
            var ids = leadIds.Distinct().ToList();
            if (ids.Count == 0) return;

            var schedule = await OfficeSchedule.LoadAsync(_db);
            var limitMinutes = (int)Math.Round(schedule.LeadFollowUpHours * 60);
            var nowLocal = DateTime.Now;
            var nowMs = ToMs(nowLocal);

            // A lead handed on before its deadline no longer counts against the previous seller.
            var open = await _db.LeadFollowUpSla
                .Where(s => ids.Contains(s.LeadId) && s.Status == ELeadFollowUpSlaStatus.Pending)
                .ToListAsync();
            foreach (var s in open) s.Status = ELeadFollowUpSlaStatus.Superseded;

            foreach (var leadId in ids)
            {
                var activityId = await _db.LeadActivities
                    .Where(a => a.LeadId == leadId && a.AssignTo == assigneeId
                        && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(a => (int?)a.Id)
                    .FirstOrDefaultAsync();

                _db.LeadFollowUpSla.Add(new LeadFollowUpSla
                {
                    LeadId = leadId,
                    LeadActivityId = activityId,
                    AssignedTo = assigneeId,
                    AssignedAt = nowMs,
                    DueAt = dueAt,
                    LimitMinutes = limitMinutes,
                    Status = ELeadFollowUpSlaStatus.Pending
                });
            }

            await _db.SaveChangesAsync();
        }

        public async Task MarkFollowedUpAsync(int leadId, int userId)
        {
            var sla = await _db.LeadFollowUpSla
                .Where(s => s.LeadId == leadId && s.AssignedTo == userId && s.Status == ELeadFollowUpSlaStatus.Pending)
                .OrderByDescending(s => s.AssignedAt)
                .FirstOrDefaultAsync();
            if (sla == null) return;

            var schedule = await OfficeSchedule.LoadAsync(_db);
            var nowLocal = DateTime.Now;
            sla.Status = ELeadFollowUpSlaStatus.FollowedUp;
            sla.FollowedUpAt = ToMs(nowLocal);
            sla.ResponseMinutes = (int)Math.Round(schedule.OfficeMinutesBetween(FromMs(sla.AssignedAt), nowLocal));

            await _db.SaveChangesAsync();
        }


        public async Task<int> BackfillAsync(CancellationToken ct = default)
        {
            // Only assignments older than the first live SLA row are historical; newer ones are tracked live.
            var firstLive = await _db.LeadFollowUpSla
                .Where(s => !s.IsBackfilled)
                .MinAsync(s => (long?)s.AssignedAt, ct);
            var cutoffMs = firstLive ?? ToMs(DateTime.Now);

            var covered = _db.LeadFollowUpSla.Where(s => s.LeadActivityId != null).Select(s => s.LeadActivityId!.Value);
            var leadIds = await _db.LeadActivities
                .Where(a => a.AssignTo != null && a.CreatedAt < cutoffMs
                    && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer)
                    && !covered.Contains(a.Id))
                .Select(a => a.LeadId).Distinct().ToListAsync(ct);
            if (leadIds.Count == 0) return 0;

            var schedule = await OfficeSchedule.LoadAsync(_db, ct);
            var limitMinutes = (int)Math.Round(schedule.LeadFollowUpHours * 60);
            var created = 0;

            foreach (var chunk in leadIds.Chunk(500))
            {
                var activities = await _db.LeadActivities.AsNoTracking()
                    .Where(a => chunk.Contains(a.LeadId)).ToListAsync(ct);
                var followUps = await _db.LeadFollowUp.AsNoTracking()
                    .Where(f => chunk.Contains(f.LeadId) && f.IsCompleted && f.CompletedDate != null)
                    .ToListAsync(ct);
                var coveredIds = (await _db.LeadFollowUpSla.Where(s => chunk.Contains(s.LeadId) && s.LeadActivityId != null)
                    .Select(s => s.LeadActivityId!.Value).ToListAsync(ct)).ToHashSet();

                foreach (var lead in activities.GroupBy(a => a.LeadId))
                {
                    var assigns = lead.Where(a => a.AssignTo != null && a.CreatedAt < cutoffMs
                            && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                        .OrderBy(a => a.CreatedAt).ThenBy(a => a.Id).ToList();

                    foreach (var a in assigns)
                    {
                        if (coveredIds.Contains(a.Id)) continue;
                        var user = a.AssignTo!.Value;
                        var t = a.CreatedAt;

                        var next = assigns.Where(x => x.CreatedAt > t || (x.CreatedAt == t && x.Id > a.Id))
                            .Select(x => (long?)x.CreatedAt).FirstOrDefault();

                        // Seller's first follow-up: progress they recorded, or a follow-up they completed.
                        var candidates = lead
                            .Where(x => x.CreatedBy == user && x.CreatedAt > t
                                && x.Status != LeadActivityStatus.Assign && x.Status != LeadActivityStatus.Transfer
                                && x.Status != LeadActivityStatus.LeadEntry)
                            .Select(x => x.CreatedAt)
                            .Concat(followUps
                                .Where(f => f.LeadId == lead.Key && f.UpdatedBy == user && f.CompletedDate > t
                                    && f.CompletedNote != "Lead reassigned" && f.CompletedNote != "Lead transferred")
                                .Select(f => f.CompletedDate!.Value))
                            .ToList();
                        long? first = candidates.Count > 0 ? candidates.Min() : null;

                        var dueLocal = schedule.AddOfficeMinutes(FromMs(t), limitMinutes);
                        var dueMs = ToMs(dueLocal);

                        var row = new LeadFollowUpSla
                        {
                            LeadId = lead.Key,
                            LeadActivityId = a.Id,
                            AssignedTo = user,
                            AssignedAt = t,
                            DueAt = dueMs,
                            LimitMinutes = limitMinutes,
                            IsBackfilled = true
                        };
                        if (first != null)
                        {
                            row.FollowedUpAt = first;
                            row.ResponseMinutes = (int)Math.Round(schedule.OfficeMinutesBetween(FromMs(t), FromMs(first.Value)));
                        }

                        if (first != null && first <= dueMs) row.Status = ELeadFollowUpSlaStatus.FollowedUp;
                        else if (next != null && next <= dueMs) row.Status = ELeadFollowUpSlaStatus.Superseded;
                        else
                        {
                            row.Status = ELeadFollowUpSlaStatus.MissedHistorical;
                            row.MissedAt = dueMs;
                        }

                        _db.LeadFollowUpSla.Add(row);
                        created++;
                    }
                }
                await _db.SaveChangesAsync(ct);
            }
            return created;
        }
        public async Task<List<(int LeadId, int AssigneeId)>> ExpireOverdueAsync(CancellationToken ct = default)
        {
            var nowMs = ToMs(DateTime.Now);
            var overdue = await _db.LeadFollowUpSla
                .Where(s => s.Status == ELeadFollowUpSlaStatus.Pending && s.DueAt <= nowMs)
                .ToListAsync(ct);
            if (overdue.Count == 0) return new List<(int, int)>();

            foreach (var s in overdue)
            {
                s.Status = ELeadFollowUpSlaStatus.Missed;
                s.MissedAt = nowMs;
            }

            await _db.SaveChangesAsync(ct);
            return overdue.Select(s => (s.LeadId, s.AssignedTo)).ToList();
        }
    }

    /// <summary>Checks once a minute for assignments whose follow-up deadline has passed.</summary>
    public class LeadFollowUpSlaBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<LeadFollowUpSlaBackgroundService> _logger;

        public LeadFollowUpSlaBackgroundService(IServiceScopeFactory scopeFactory, ILogger<LeadFollowUpSlaBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sla = scope.ServiceProvider.GetRequiredService<ILeadFollowUpSlaService>();
                var created = await sla.BackfillAsync(stoppingToken);
                if (created > 0) _logger.LogInformation("Lead follow-up SLA: backfilled {Count} historical assignment(s)", created);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Lead follow-up SLA backfill failed");
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var sla = scope.ServiceProvider.GetRequiredService<ILeadFollowUpSlaService>();
                    var missed = await sla.ExpireOverdueAsync(stoppingToken);
                    if (missed.Count > 0)
                    {
                        _logger.LogInformation("Lead follow-up SLA: {Count} assignment(s) missed", missed.Count);
                        var wa = scope.ServiceProvider.GetRequiredService<IWhatsAppNotificationService>();
                        await wa.NotifyFollowUpMissedAsync(missed);
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lead follow-up SLA check failed");
                }

                try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }
    }
}
