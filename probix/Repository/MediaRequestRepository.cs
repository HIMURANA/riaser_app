using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Media;
using ProBix.Model.Media;
using ProBix.Model.Media.Dto;
using ProBix.Service.Media;

namespace ProBix.Repository
{
    /// Read side of the media workflow (lists, detail, dropdowns, calendar, dashboard). Writes go through MediaWorkflowService.
    public interface IMediaRequestRepository
    {
        Task<List<MediaRequestListDto>> GetListAsync(UserRole userRole, MediaRequestListQuery query);
        Task<MediaRequestDetailDto?> GetDetailAsync(int id);
        Task<List<MediaPropertyOptionDto>> GetPropertyOptionsAsync(UserRole userRole, string? search);
        Task<List<MediaCalendarEventDto>> GetCalendarAsync(long from, long to);
        Task<MediaDashboardDto> GetDashboardAsync();
        Task<List<UserRefDto>> GetUsersAsync(IEnumerable<int> userIds);
    }

    public class MediaRequestRepository : IMediaRequestRepository
    {
        private readonly AppDbContext _db;

        public MediaRequestRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<MediaRequestListDto>> GetListAsync(UserRole userRole, MediaRequestListQuery q)
        {
            var userId = userRole.UserId;
            var query = ScopeToProductRole(_db.MediaRequests.AsNoTracking(), userRole);

            var statuses = ParseStatuses(q.Statuses);
            if (statuses.Count > 0) query = query.Where(r => statuses.Contains(r.Status));
            else if (q.Status.HasValue) query = query.Where(r => r.Status == q.Status.Value);
            else if (!q.IncludeClosed) query = query.Where(r => !MediaWorkflowService.ClosedStatuses.Contains(r.Status));

            if (q.Priority.HasValue) query = query.Where(r => r.Priority == q.Priority.Value);
            if (q.From.HasValue) query = query.Where(r => (r.ScheduledDate ?? r.PreferredDate) >= q.From.Value);
            if (q.To.HasValue) query = query.Where(r => (r.ScheduledDate ?? r.PreferredDate) <= q.To.Value);

            if (q.Mine)
            {
                query = query.Where(r => r.RequestedBy == userId || r.AssigneeId == userId
                                         || r.EditTasks!.Any(t => t.AssigneeId == userId));
            }

            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim();
                query = query.Where(r => r.Product!.PropertyId!.Contains(s) || r.Product.HouseNo.Contains(s)
                                         || r.Product.Road.Contains(s) || r.Product.Area!.Name!.Contains(s));
            }

            var rows = await ProjectList<MediaRequestListDto>(query)
                .OrderByDescending(r => r.Priority)
                .ThenBy(r => r.ScheduledDate ?? r.PreferredDate)
                .Take(500)
                .ToListAsync();

            await AttachTasksAsync(rows);
            return rows;
        }

        public async Task<MediaRequestDetailDto?> GetDetailAsync(int id)
        {
            var detail = await ProjectList<MediaRequestDetailDto>(_db.MediaRequests.AsNoTracking().Where(r => r.Id == id)).FirstOrDefaultAsync();
            if (detail == null) return null;

            var extra = await _db.MediaRequests.AsNoTracking().Where(r => r.Id == id)
                .Select(r => new { r.PlanNote, r.Remarks, r.RawMediaLink, r.FollowUpId })
                .FirstAsync();

            detail.PlanNote = extra.PlanNote;
            detail.Remarks = extra.Remarks;
            detail.RawMediaLink = extra.RawMediaLink;
            detail.FollowUpId = extra.FollowUpId;

            var list = new List<MediaRequestListDto> { detail };
            await AttachTasksAsync(list);

            detail.Logs = await _db.MediaRequestLogs.AsNoTracking()
                .Where(l => l.RequestId == id)
                .OrderBy(l => l.CreatedAt)
                .Select(l => new MediaRequestLogDto
                {
                    Id = l.Id,
                    FromStatus = l.FromStatus,
                    ToStatus = l.ToStatus,
                    OldDate = l.OldDate,
                    NewDate = l.NewDate,
                    Reason = l.Reason,
                    Note = l.Note,
                    CreatedAt = l.CreatedAt,
                    CreatedBy = _db.Users.Where(u => u.Id == l.CreatedBy)
                        .Select(u => new UserRefDto { Id = u.Id, Name = u.Name, EmployeeId = u.EmployeeId, ImgUrl = u.ImgUrl })
                        .FirstOrDefault(),
                })
                .ToListAsync();

            detail.Campaigns = await _db.AdCampaigns.AsNoTracking()
                .Where(c => c.RequestId == id)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new AdCampaignSummaryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Status = c.Status,
                    MetaAdId = c.MetaAdId,
                    PlannedStartAt = c.PlannedStartAt,
                    PublishedAt = c.PublishedAt,
                })
                .ToListAsync();

            return detail;
        }

        /// Property dropdown for a new request: listing-approved (and not yet sold/rejected) properties the caller
        /// may see, without an open request.
        public async Task<List<MediaPropertyOptionDto>> GetPropertyOptionsAsync(UserRole userRole, string? search)
        {
            var products = ScopeProducts(_db.ProductBasicInfo.AsNoTracking(), userRole);

            var latestStatus = _db.ProductOnboardActivities
                .GroupBy(a => a.ProductId)
                .Select(g => new { ProductId = g.Key, Status = g.OrderByDescending(x => x.CreatedAt).First().Status });

            // One list for both "New shoot" and "Edit existing media": listing-approved properties without an open request.
            var query = from p in products
                        join ls in latestStatus on p.Id equals ls.ProductId
                        where ls.Status >= ProductOnboardStatus.ApproveForListing && ls.Status <= ProductOnboardStatus.ApproveOnboard
                              && !_db.MediaRequests.Any(r => r.ProductId == p.Id && !MediaWorkflowService.ClosedStatuses.Contains(r.Status))
                        select p;

            // Every word must match somewhere (PI code, listing id, type, house, road, zone or area), so
            // "gulshan apartment 12" or "listing id 3690" work. Words that only label a field are ignored.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var labelWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "pi", "listing", "id", "id:", "house", "road" };
                var terms = search.Split(new[] { ' ', ',', '·', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(t => !labelWords.Contains(t))
                    .Take(6);
                foreach (var term in terms)
                {
                    var s = term;
                    query = query.Where(p => p.PropertyId!.Contains(s) || p.Id.ToString().Contains(s) || p.HouseNo.Contains(s) || p.Road.Contains(s)
                                             || p.Area!.Name!.Contains(s) || p.Zone!.Name!.Contains(s) || p.PropertyType!.Name!.Contains(s));
                }
            }

            // The newest 100 are enough for a dropdown; typing narrows the search (1,000+ rows made phones slow).
            var rows = await query
                .OrderByDescending(p => p.Id)
                .Take(100)
                .Select(p => new
                {
                    p.Id,
                    p.PropertyId,
                    p.Purpose,
                    p.HouseNo,
                    p.Road,
                    Area = p.Area != null ? p.Area.Name : null,
                    Zone = p.Zone != null ? p.Zone.Name : null,
                    Type = p.PropertyType != null ? p.PropertyType.Name : null,
                    p.Size,
                    Unit = p.MeasurementUnit != null ? p.MeasurementUnit.ShortName : null,
                    p.BedRoom,
                    p.AskingPrice,
                })
                .ToListAsync();

            return rows.Select(p => new MediaPropertyOptionDto
            {
                Id = p.Id,
                PiCode = p.PropertyId,
                Purpose = p.Purpose,
                AreaName = p.Area,
                ZoneName = p.Zone,
                PropertyType = p.Type,
                HouseNo = p.HouseNo,
                Road = p.Road,
                Size = string.IsNullOrWhiteSpace(p.Size) ? null : $"{p.Size} {p.Unit}".Trim(),
                BedRoom = p.BedRoom,
                AskingPrice = p.AskingPrice,
                // "PI-1234 · Apartment · 1800 sqft · House 12, Road 5, Gulshan 2 · Sell"
                Label = string.Join(" · ", new[]
                {
                    string.IsNullOrWhiteSpace(p.PropertyId) ? $"Listing ID: {p.Id}" : p.PropertyId,
                    p.Type,
                    string.IsNullOrWhiteSpace(p.Size) ? null : $"{p.Size} {p.Unit}".Trim(),
                    string.Join(", ", new[] { string.IsNullOrWhiteSpace(p.HouseNo) ? null : $"House {p.HouseNo}", p.Road, p.Zone, p.Area }.Where(x => !string.IsNullOrWhiteSpace(x))),
                    p.Purpose.ToString(),
                }.Where(x => !string.IsNullOrWhiteSpace(x))),
            }).ToList();
        }

        public async Task<List<MediaCalendarEventDto>> GetCalendarAsync(long from, long to)
        {
            // Shoots: scheduled ones at their shoot time; requests nobody approved yet at the requester's preferred time.
            var shootRows = await _db.MediaRequests.AsNoTracking()
                .Where(r => r.Kind == MediaRequestKind.Shoot && r.Status != MediaRequestStatus.Rejected && r.Status != MediaRequestStatus.Cancelled
                            && ((r.ScheduledDate != null
                                ? r.ScheduledDate >= from && r.ScheduledDate <= to
                                : r.PreferredDate >= from && r.PreferredDate <= to)
                                // done early: it shows on the day it was done, which may be in this range though the plan is not
                                || (r.ShootDoneAt != null && r.ShootDoneAt >= from && r.ShootDoneAt <= to)))
                .Select(r => new
                {
                    r.Id,
                    Title = (r.Product!.PropertyId ?? ("House " + r.Product.HouseNo)) + (r.Product.Area != null ? ", " + r.Product.Area.Name : ""),
                    PiCode = r.Product!.PropertyId,
                    r.ScheduledDate,
                    r.PreferredDate,
                    r.ShootDoneAt,
                    r.Status,
                    r.Priority,
                    r.ShootType,
                    r.PlanNote,
                    r.RequestedBy,
                    r.CreatedAt,
                    AssigneeId = r.AssigneeId,
                    AssigneeName = r.Assignee != null ? r.Assignee.Name : null,
                })
                .ToListAsync();

            var editRows = await _db.MediaEditTasks.AsNoTracking()
                .Where(t => (t.EstCompleteAt >= from && t.EstStartAt <= to)
                            || (t.Status == MediaEditTaskStatus.Done && t.CompletedAt >= from && t.CompletedAt <= to))
                .Select(t => new
                {
                    t.Id,
                    t.RequestId,
                    t.Kind,
                    Title = (t.Request!.Product!.PropertyId ?? ("House " + t.Request.Product.HouseNo)) + " — " + (t.Kind == MediaEditKind.Photo ? "photo" : "video") + " edit",
                    PiCode = t.Request.Product!.PropertyId,
                    t.EstStartAt,
                    t.EstCompleteAt,
                    t.CompletedAt,
                    t.Status,
                    RequestStatus = t.Request.Status,
                    t.Request.Priority,
                    t.Request.RequestedBy,
                    t.CreatedAt,
                    t.AssigneeId,
                    AssigneeName = t.Assignee != null ? t.Assignee.Name : null,
                })
                .ToListAsync();

            var workRows = await _db.MediaWorkItems.AsNoTracking()
                .Where(w => w.Status != MediaWorkStatus.Cancelled
                            && ((w.StartAt <= to && (w.EndAt ?? w.StartAt) >= from)
                                || (w.Status == MediaWorkStatus.Done && w.CompletedAt >= from && w.CompletedAt <= to)))
                .Select(w => new
                {
                    w.Id, w.Title, w.Description, w.Kind, w.StartAt, w.EndAt, w.Status, w.CompletedAt, w.CreatedBy, w.CreatedAt, w.Quantity,
                    w.AssigneeId,
                    AssigneeName = w.Assignee != null ? w.Assignee.Name : null,
                    w.ProductId, w.OutputLink, w.DoneNote,
                })
                .ToListAsync();

            var workProductIds = workRows.Where(w => w.ProductId != null).Select(w => w.ProductId!.Value).Distinct().ToList();
            var workPiCodes = workProductIds.Count == 0
                ? new Dictionary<int, string?>()
                : await _db.ProductBasicInfo.AsNoTracking().Where(p => workProductIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.PropertyId);

            var userIds = shootRows.Select(r => r.RequestedBy).Concat(editRows.Select(t => t.RequestedBy)).Concat(workRows.Select(w => w.CreatedBy)).Distinct().ToList();
            var names = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
            string? Name(int id) => names.TryGetValue(id, out var n) ? n : null;

            var events = new List<MediaCalendarEventDto>();
            foreach (var r in shootRows)
            {
                var done = r.Status >= MediaRequestStatus.ShootDone && r.Status != MediaRequestStatus.ReshootRequested;
                var planned = r.ScheduledDate ?? r.PreferredDate;
                events.Add(new MediaCalendarEventDto
                {
                    Type = "shoot",
                    RequestId = r.Id,
                    Title = r.Title,
                    PiCode = r.PiCode,
                    Start = done && r.ShootDoneAt.HasValue && r.ShootDoneAt.Value < planned ? r.ShootDoneAt.Value : planned,
                    Status = r.Status,
                    Phase = done ? "done" : r.Status == MediaRequestStatus.Requested ? "pending" : "working",
                    Priority = r.Priority,
                    ShootType = r.ShootType,
                    Description = r.PlanNote,
                    RequestedByName = Name(r.RequestedBy),
                    RequestedAt = r.CreatedAt,
                    PreferredDate = r.PreferredDate,
                    ScheduledDate = r.ScheduledDate,
                    CompletedAt = r.ShootDoneAt,
                    AssigneeId = r.AssigneeId,
                    AssigneeName = r.AssigneeName,
                });
            }
            foreach (var t in editRows)
            {
                var (tStart, tEnd) = DonePlacement(t.Status == MediaEditTaskStatus.Done, t.EstStartAt ?? t.CompletedAt ?? 0, t.EstCompleteAt, t.CompletedAt);
                events.Add(new MediaCalendarEventDto
                {
                    Type = "edit",
                    RequestId = t.RequestId,
                    TaskId = t.Id,
                    Kind = t.Kind,
                    Title = t.Title,
                    PiCode = t.PiCode,
                    Start = tStart,
                    End = tEnd,
                    Status = t.RequestStatus,
                    Phase = t.Status == MediaEditTaskStatus.Done ? "done" : "working",
                    Priority = t.Priority,
                    RequestedByName = Name(t.RequestedBy),
                    RequestedAt = t.CreatedAt,
                    CompletedAt = t.CompletedAt,
                    AssigneeId = t.AssigneeId,
                    AssigneeName = t.AssigneeName,
                });
            }
            foreach (var w in workRows)
            {
                var (wStart, wEnd) = DonePlacement(w.Status == MediaWorkStatus.Done, w.StartAt, w.EndAt, w.CompletedAt);
                events.Add(new MediaCalendarEventDto
                {
                    Type = "work",
                    WorkId = w.Id,
                    WorkKind = w.Kind,
                    Quantity = w.Quantity,
                    ProductId = w.ProductId,
                    PiCode = w.ProductId != null && workPiCodes.TryGetValue(w.ProductId.Value, out var code) ? code : null,
                    OutputLink = w.OutputLink,
                    DoneNote = w.DoneNote,
                    Kind = w.Kind == MediaWorkKind.PhotoEdit ? MediaEditKind.Photo : w.Kind == MediaWorkKind.VideoEdit ? MediaEditKind.Video : null,
                    Title = w.Title,
                    Description = w.Description,
                    Start = wStart,
                    End = wEnd,
                    Phase = w.Status == MediaWorkStatus.Done ? "done" : w.Status == MediaWorkStatus.InProgress ? "working" : "pending",
                    CompletedAt = w.CompletedAt,
                    AssigneeId = w.AssigneeId,
                    AssigneeName = w.AssigneeName,
                    CreatedByName = Name(w.CreatedBy),
                    CreatedAt = w.CreatedAt,
                });
            }
            return events.OrderBy(e => e.Start).ToList();
        }

        /// Work finished before its estimated end ends on the day it was done (e.g. planned 10th-15th, done 12th: 10th-12th;
        /// planned 15th, done 12th: 12th). Unfinished or late work keeps its plan.
        private static (long Start, long? End) DonePlacement(bool done, long start, long? end, long? completedAt)
        {
            if (!done || completedAt is not long c || c >= (end ?? start)) return (start, end);
            return c < start ? (c, null) : (start, c);
        }

        public async Task<MediaDashboardDto> GetDashboardAsync()
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var day = TimeSpan.FromDays(1).TotalMilliseconds;
            var closed = MediaWorkflowService.ClosedStatuses;

            var open = await _db.MediaRequests.AsNoTracking()
                .Where(r => !closed.Contains(r.Status))
                .GroupBy(r => r.Status)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync();

            var completed = await _db.MediaRequests.AsNoTracking()
                .Where(r => r.Status == MediaRequestStatus.Completed && r.StatusChangedAt >= now - (long)(90 * day))
                .Select(r => new { r.CreatedAt, r.StatusChangedAt })
                .ToListAsync();

            return new MediaDashboardDto
            {
                OpenByStatus = open.ToDictionary(x => x.Key, x => x.Count),
                OverdueShoots = await _db.MediaRequests.CountAsync(r => r.Status == MediaRequestStatus.Scheduled && r.ScheduledDate < now),
                OverdueEdits = await _db.MediaEditTasks.CountAsync(t => t.Status == MediaEditTaskStatus.Scheduled && t.EstCompleteAt < now),
                UrgentOpen = await _db.MediaRequests.CountAsync(r => r.Priority == MediaPriority.Urgent && !closed.Contains(r.Status)),
                CompletedLast30Days = completed.Count(c => c.StatusChangedAt >= now - (long)(30 * day)),
                AvgTurnaroundHours = completed.Count == 0 ? null
                    : Math.Round(completed.Average(c => (c.StatusChangedAt - c.CreatedAt) / 3_600_000d), 1),
            };
        }

        public Task<List<UserRefDto>> GetUsersAsync(IEnumerable<int> userIds)
        {
            var ids = userIds.Distinct().ToList();
            return _db.Users.AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .OrderBy(u => u.Name)
                .Select(u => new UserRefDto { Id = u.Id, Name = u.Name, EmployeeId = u.EmployeeId, ImgUrl = u.ImgUrl })
                .ToListAsync();
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// Product-department roles see the same slice of requests as of properties (ProductRepository.GetProductBasicInfo):
        /// data collectors their own, product advisors their properties or their own requests, managers their branch.
        /// Everyone else (marketing, QC, designers, SEO, admins) sees all requests.
        private static IQueryable<MediaRequest> ScopeToProductRole(IQueryable<MediaRequest> query, UserRole userRole)
        {
            var role = userRole.Role;
            if (role?.DepartmentId != 3) return query;

            var userId = userRole.UserId;
            return role.AccessLevel switch
            {
                1 => query.Where(r => r.Product!.DcId == userId || r.RequestedBy == userId),
                2 => query.Where(r => r.Product!.ProductPersonId == userId || r.RequestedBy == userId),
                3 => query.Where(r => r.Product!.BranchId == userRole.BranchId || r.RequestedBy == userId),
                _ => query,
            };
        }

        private static IQueryable<Entity.Product.ProductBasicInfo> ScopeProducts(IQueryable<Entity.Product.ProductBasicInfo> query, UserRole userRole)
        {
            var role = userRole.Role;
            if (role?.DepartmentId != 3) return query;

            var userId = userRole.UserId;
            return role.AccessLevel switch
            {
                1 => query.Where(p => p.DcId == userId),
                2 => query.Where(p => p.ProductPersonId == userId),
                3 => query.Where(p => p.BranchId == userRole.BranchId),
                _ => query,
            };
        }

        private static IQueryable<T> ProjectList<T>(IQueryable<MediaRequest> query) where T : MediaRequestListDto, new()
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return query.Select(r => new T
            {
                Id = r.Id,
                ProductId = r.ProductId,
                PiCode = r.Product!.PropertyId,
                HouseNo = r.Product.HouseNo,
                Road = r.Product.Road,
                AreaName = r.Product.Area != null ? r.Product.Area.Name : null,
                ZoneName = r.Product.Zone != null ? r.Product.Zone.Name : null,
                Purpose = r.Product.Purpose,
                // Spell the category out: concatenating the enum gives its number in SQL ("1 Flat").
                PropertyTypeName = r.Product.PropertyType == null ? null
                    : (r.Product.PropertyType.PropertyCategory == ProBix.Entity.Product.PropertyCategory.Residential ? "Residential "
                        : r.Product.PropertyType.PropertyCategory == ProBix.Entity.Product.PropertyCategory.Commercial ? "Commercial " : "") + r.Product.PropertyType.Name,
                Size = r.Product.Size,
                SizeUnit = r.Product.MeasurementUnit != null ? r.Product.MeasurementUnit.ShortName : null,
                Priority = r.Priority,
                ShootType = r.ShootType,
                Kind = r.Kind,
                Status = r.Status,
                PreferredDate = r.PreferredDate,
                ScheduledDate = r.ScheduledDate,
                ShootDoneAt = r.ShootDoneAt,
                ReshootCount = r.ReshootCount,
                StatusChangedAt = r.StatusChangedAt,
                CreatedAt = r.CreatedAt,
                RequestedBy = r.Requester == null ? null : new UserRefDto { Id = r.Requester.Id, Name = r.Requester.Name, EmployeeId = r.Requester.EmployeeId, ImgUrl = r.Requester.ImgUrl },
                Assignee = r.Assignee == null ? null : new UserRefDto { Id = r.Assignee.Id, Name = r.Assignee.Name, EmployeeId = r.Assignee.EmployeeId, ImgUrl = r.Assignee.ImgUrl },
                IsOverdue = (r.Status == MediaRequestStatus.Scheduled && r.ScheduledDate < now)
                            || r.EditTasks!.Any(t => t.Status == MediaEditTaskStatus.Scheduled && t.EstCompleteAt < now),
            });
        }

        private async Task AttachTasksAsync(List<MediaRequestListDto> rows)
        {
            if (rows.Count == 0) return;
            var ids = rows.Select(r => r.Id).ToList();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var tasks = await _db.MediaEditTasks.AsNoTracking()
                .Where(t => ids.Contains(t.RequestId))
                .OrderBy(t => t.Kind)
                .Select(t => new MediaEditTaskDto
                {
                    Id = t.Id,
                    RequestId = t.RequestId,
                    Kind = t.Kind,
                    Assignee = t.Assignee == null ? null : new UserRefDto { Id = t.Assignee.Id, Name = t.Assignee.Name, EmployeeId = t.Assignee.EmployeeId, ImgUrl = t.Assignee.ImgUrl },
                    EstStartAt = t.EstStartAt,
                    EstCompleteAt = t.EstCompleteAt,
                    CompletedAt = t.CompletedAt,
                    OutputLink = t.OutputLink,
                    Status = t.Status,
                    Remarks = t.Remarks,
                    IsOverdue = t.Status == MediaEditTaskStatus.Scheduled && t.EstCompleteAt < now,
                })
                .ToListAsync();

            var byRequest = tasks.ToLookup(t => t.RequestId);
            foreach (var row in rows) row.EditTasks = byRequest[row.Id].ToList();
        }

        private static List<MediaRequestStatus> ParseStatuses(string? csv) =>
            string.IsNullOrWhiteSpace(csv)
                ? new()
                : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Select(s => int.TryParse(s, out var v) ? (MediaRequestStatus?)v : null)
                     .Where(s => s.HasValue && Enum.IsDefined(s.Value))
                     .Select(s => s!.Value)
                     .ToList();
    }
}
