using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Notification;
using ProBix.Entity.Submission;
using ProBix.Model.Submission;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Media;
using ProBix.Service.Submission;
using System.Security.Claims;
using System.Text.Json;

namespace ProBix.Controllers.Submission
{
    /// Staff-side inbox for submissions coming from the public website. Everything here is authenticated and gated by
    /// the same content-key permissions as the rest of the CRM (server-side, not just hidden menus):
    ///   property_submissions            Read = view · Write = edit / notes / status · Delete = reject
    ///   property_submission_assign      Write = assign
    ///   property_submission_convert     Write = open the prefilled DC form / convert
    [Route("api/property-submissions")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class PropertySubmissionController : ControllerBase
    {
        private const string Key = "property_submissions";
        private const string AssignKey = "property_submission_assign";
        private const string ConvertKey = "property_submission_convert";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly ISubmissionService _service;
        private readonly ISubmissionImageStorage _storage;
        private readonly INotificationService _notifications;
        private readonly IMediaActorResolver _actors;

        public PropertySubmissionController(AppDbContext db, IMenuPermissionChecker permissions, ISubmissionService service, ISubmissionImageStorage storage, INotificationService notifications, IMediaActorResolver actors)
        {
            _db = db; _permissions = permissions; _service = service; _storage = storage; _notifications = notifications; _actors = actors;
        }

        private int? UserId => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
        private IActionResult Forbidden(string what) => StatusCode(403, new { success = false, message = $"You don't have permission to {what}." });
        private Task<bool> Can(string key, EPermissionType t) => _permissions.HasAsync(User, key, t);
        private const string FollowUpKey = SubmissionKeys.FollowUp;

        private async Task<bool> CanViewAsync() =>
            await Can(Key, EPermissionType.Read) || await Can(FollowUpKey, EPermissionType.Read) || await Can(SubmissionKeys.OnboardingTasks, EPermissionType.Read);

        private async Task<bool> CanWorkAsync() => await Can(Key, EPermissionType.Write) || await Can(FollowUpKey, EPermissionType.Write);

        /// The inbox team and "see all" holders reach every submission; everybody else only the ones given to them
        /// (as the call-center person or as the product person it was sent to).
        private async Task<bool> OwnsAsync(PropertySubmission s) =>
            s.AssignedTo == UserId || s.OnboardingAssigneeId == UserId
            || await Can(Key, EPermissionType.Read) || await Can(SubmissionKeys.ViewAll, EPermissionType.Write);

        private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private IQueryable<PropertySubmission> Base() => _db.PropertySubmissions
            .Include(s => s.PropertyType).Include(s => s.City).Include(s => s.Area).Include(s => s.MeasurementUnit).Include(s => s.AssignedUser).Include(s => s.OnboardingAssignee).Include(s => s.AdCampaign);

        private object Shape(PropertySubmission s, int imageCount, string? duplicateOfCode = null) => new
        {
            id = s.Id,
            code = s.Code,
            source = s.Source.ToString(),
            ad_campaign_id = s.AdCampaignId,
            ad_campaign = s.AdCampaign?.Name,
            status = s.Status.ToString(),
            level = s.Level.ToString(),
            completion_score = s.CompletionScore,
            name = s.Name,
            phone = s.Phone,
            whatsapp = s.Whatsapp,
            email = s.Email,
            preferred_contact = s.PreferredContact,
            purpose = s.Purpose?.ToString(),
            property_type_id = s.PropertyTypeId,
            property_type = s.PropertyType?.Name,
            city_id = s.CityId,
            city = s.City?.Name,
            area_id = s.AreaId,
            area = s.Area?.Name,
            location_text = s.LocationText,
            address = s.Address,
            latitude = s.Latitude,
            longitude = s.Longitude,
            size = s.Size,
            measurement_unit_id = s.MeasurementUnitId,
            size_unit = s.MeasurementUnit?.ShortName ?? s.MeasurementUnit?.Name,
            price = s.Price,
            price_negotiable = s.PriceNegotiable,
            bedrooms = s.Bedrooms,
            bathrooms = s.Bathrooms,
            balconies = s.Balconies,
            floor = s.Floor,
            facing = s.Facing,
            condition = s.Condition?.ToString(),
            ownership_type = s.OwnershipType?.ToString(),
            description = s.Description,
            amenities = SubmissionService.ParseAmenities(s.Amenities),
            ai_assisted = s.AiAssisted,
            assigned_to = s.AssignedTo,
            assigned_name = s.AssignedUser?.Name,
            first_contact_at = s.FirstContactAt,
            last_contact_at = s.LastContactAt,
            contact_count = s.ContactCount,
            is_overdue = s.NextActionAt != null && s.NextActionAt < NowMs() && s.Status is ESubmissionStatus.New or ESubmissionStatus.Contacted or ESubmissionStatus.InformationCollection,
            onboarding_assignee_id = s.OnboardingAssigneeId,
            onboarding_assignee_name = s.OnboardingAssignee?.Name,
            onboarding_assigned_at = s.OnboardingAssignedAt,
            onboarding_note = s.OnboardingNote,
            priority = s.Priority,
            next_action_at = s.NextActionAt,
            is_possible_duplicate = s.IsPossibleDuplicate,
            duplicate_reason = s.DuplicateReason,
            duplicate_of_id = s.DuplicateOfId,
            duplicate_of_code = duplicateOfCode,
            converted_product_id = s.ConvertedProductId,
            rejected_reason = s.RejectedReason,
            image_count = imageCount,
            created_at = s.CreatedAt,
            updated_at = s.UpdatedAt
        };

        /// GET api/property-submissions?search=&status=&level=&assigned_to=&unassigned=true&duplicates=true&from=&to=&sort=&dir=&page=&page_size=
        [HttpGet]
        public async Task<IActionResult> List(
            [FromQuery] string? search, [FromQuery] ESubmissionStatus? status, [FromQuery] ESubmissionLevel? level,
            [FromQuery(Name = "assigned_to")] int? assignedTo, [FromQuery] bool? unassigned, [FromQuery] bool? duplicates, [FromQuery] ESubmissionSource? source,
            [FromQuery] long? from, [FromQuery] long? to,
            [FromQuery] string? sort, [FromQuery] string? dir, [FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 20)
        {
            if (!await Can(Key, EPermissionType.Read)) return Forbidden("view public submissions");
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);

            var q = Base().AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var t = search.Trim();
                var phoneKey = PhoneNumberHelper.ToContainsKey(t); // phone in any format: "01675827778" finds "+880 1675-827778"
                q = q.Where(s => s.Code.Contains(t) || s.Name.Contains(t) || s.Phone.Contains(t) || (phoneKey != null && s.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey))
                    || (s.LocationText != null && s.LocationText.Contains(t)) || (s.Area != null && s.Area.Name.Contains(t)));
            }
            if (status != null) q = q.Where(s => s.Status == status);
            if (level != null) q = q.Where(s => s.Level == level);
            if (assignedTo != null) q = q.Where(s => s.AssignedTo == assignedTo);
            if (unassigned == true) q = q.Where(s => s.AssignedTo == null);
            if (duplicates == true) q = q.Where(s => s.IsPossibleDuplicate);
            if (source != null) q = q.Where(s => s.Source == source);
            if (from != null) q = q.Where(s => s.CreatedAt >= from);
            if (to != null) q = q.Where(s => s.CreatedAt <= to);

            var desc = !string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);
            q = (sort?.ToLowerInvariant()) switch
            {
                "score" => desc ? q.OrderByDescending(s => s.CompletionScore) : q.OrderBy(s => s.CompletionScore),
                "name" => desc ? q.OrderByDescending(s => s.Name) : q.OrderBy(s => s.Name),
                "next_action" => desc ? q.OrderByDescending(s => s.NextActionAt) : q.OrderBy(s => s.NextActionAt == null).ThenBy(s => s.NextActionAt),
                _ => desc ? q.OrderByDescending(s => s.CreatedAt) : q.OrderBy(s => s.CreatedAt)
            };

            var total = await q.CountAsync();
            var rows = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            var ids = rows.Select(r => r.Id).ToList();
            var counts = await _db.PropertySubmissionImages.AsNoTracking().Where(i => ids.Contains(i.SubmissionId))
                .GroupBy(i => i.SubmissionId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            var statusCounts = await _db.PropertySubmissions.AsNoTracking().GroupBy(s => s.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    items = rows.Select(r => Shape(r, counts.GetValueOrDefault(r.Id))),
                    total, page, page_size = pageSize,
                    status_counts = statusCounts.ToDictionary(x => x.Key.ToString(), x => x.N)
                }
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            if (!await CanViewAsync()) return Forbidden("view public submissions");
            var s = await Base().Include(x => x.Images).Include(x => x.History).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s)) return Forbidden("view this submission");

            var userIds = s.History!.SelectMany(h => new[] { (int?)h.CreatedBy, h.RelatedUserId }).Where(x => x != null).Select(x => x!.Value).Distinct().ToList();
            var names = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
            var dupCode = s.DuplicateOfId == null ? null : await _db.PropertySubmissions.AsNoTracking().Where(x => x.Id == s.DuplicateOfId).Select(x => x.Code).FirstOrDefaultAsync();
            string? ConvertedPropertyId = s.ConvertedProductId == null ? null : await _db.ProductBasicInfo.AsNoTracking().Where(p => p.Id == s.ConvertedProductId).Select(p => p.PropertyId).FirstOrDefaultAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    submission = Shape(s, s.Images!.Count, dupCode),
                    converted_property_id = ConvertedPropertyId,
                    images = s.Images.OrderBy(i => i.Sort).Select(i => new { id = i.Id, name = i.OriginalName, size = i.SizeBytes }),
                    history = s.History.OrderByDescending(h => h.CreatedAt).ThenByDescending(h => h.Id).Select(h => new
                    {
                        id = h.Id,
                        type = h.Type.ToString(),
                        from_status = h.FromStatus?.ToString(),
                        to_status = h.ToStatus?.ToString(),
                        note = h.Note,
                        next_action_at = h.NextActionAt,
                        by = h.CreatedBy,
                        by_name = names.GetValueOrDefault(h.CreatedBy),
                        related_user = h.RelatedUserId,
                        related_user_name = h.RelatedUserId == null ? null : names.GetValueOrDefault(h.RelatedUserId.Value),
                        at = h.CreatedAt
                    })
                }
            });
        }

        /// Photos are private: only returned through this permission-checked endpoint.
        [HttpGet("{id:int}/images/{imageId:int}")]
        public async Task<IActionResult> Image(int id, int imageId)
        {
            if (!await CanViewAsync()) return Forbidden("view public submissions");
            var img = await _db.PropertySubmissionImages.AsNoTracking().FirstOrDefaultAsync(i => i.Id == imageId && i.SubmissionId == id);
            if (img == null) return NotFound();
            if (!await OwnsAsync(await _db.PropertySubmissions.AsNoTracking().FirstAsync(x => x.Id == id))) return Forbidden("view this submission");
            var (bytes, type) = await _storage.ReadAsync(img.FileName);
            return bytes == null ? NotFound() : File(bytes, type ?? "application/octet-stream");
        }

        /// Staff fill in missing information while talking to the owner. Only provided fields change.
        [HttpPatch("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] SubmissionUpdateRequest r)
        {
            if (!await CanWorkAsync()) return Forbidden("edit public submissions");
            var s = await _db.PropertySubmissions.Include(x => x.Images).Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s)) return Forbidden("work on this submission");
            if (s.Status == ESubmissionStatus.Converted) return Ok(new { success = false, message = "This submission has already been converted to a property. Edit the property instead." });

            var changed = new List<string>();
            void Set<T>(string label, T? value, Action<T> apply) where T : struct { if (value != null) { apply(value.Value); changed.Add(label); } }
            void SetS(string label, string? value, int max, Action<string?> apply, bool multiline = false) { if (value != null) { apply(SubmissionText.Clean(value, max, multiline)); changed.Add(label); } }

            if (r.Name != null) { var n = SubmissionText.Clean(r.Name, 255); if (n == null || n.Length < 2) return Ok(new { success = false, message = "Please enter a name." }); s.Name = n; changed.Add("name"); }
            if (r.Phone != null) { var p = SubmissionText.NormalizeBdPhone(r.Phone); if (p == null) return Ok(new { success = false, message = "That is not a valid Bangladeshi mobile number." }); s.Phone = p; s.PhoneKey = PhoneNumberHelper.ToBangladeshiMsisdn(p); changed.Add("phone"); }
            if (r.Whatsapp != null) { s.Whatsapp = r.Whatsapp == "" ? null : SubmissionText.NormalizeBdPhone(r.Whatsapp); changed.Add("whatsapp"); }
            if (r.Email != null) { s.Email = r.Email == "" ? null : SubmissionText.NormalizeEmail(r.Email); changed.Add("email"); }
            Set("purpose", r.Purpose, v => s.Purpose = v);
            Set("property type", r.PropertyTypeId, v => s.PropertyTypeId = v);
            Set("city", r.CityId, v => s.CityId = v);
            Set("area", r.AreaId, v => s.AreaId = v);
            SetS("location", r.LocationText, 500, v => s.LocationText = v);
            SetS("address", r.Address, 500, v => s.Address = v);
            Set("size", r.Size, v => s.Size = v > 0 ? v : null);
            Set("unit", r.MeasurementUnitId, v => s.MeasurementUnitId = v);
            Set("price", r.Price, v => s.Price = v > 0 ? v : null);
            Set("negotiable", r.PriceNegotiable, v => s.PriceNegotiable = v);
            Set("bedrooms", r.Bedrooms, v => s.Bedrooms = v);
            Set("bathrooms", r.Bathrooms, v => s.Bathrooms = v);
            Set("balconies", r.Balconies, v => s.Balconies = v);
            SetS("floor", r.Floor, 50, v => s.Floor = v);
            SetS("facing", r.Facing, 50, v => s.Facing = v);
            Set("condition", r.Condition, v => s.Condition = v);
            Set("ownership", r.OwnershipType, v => s.OwnershipType = v);
            SetS("description", r.Description, 4000, v => s.Description = v, multiline: true);
            if (r.Amenities != null) { var a = AmenityCatalog.Sanitize(r.Amenities); s.Amenities = a.Count > 0 ? JsonSerializer.Serialize(a) : null; changed.Add("amenities"); }
            Set("priority", r.Priority, v => s.Priority = Math.Clamp(v, 0, 1));
            if (changed.Count == 0) return Ok(new { success = true, message = "Nothing to update." });

            await _service.RecalculateAsync(s);
            _service.AddHistory(s, ESubmissionHistoryType.Updated, "Updated: " + string.Join(", ", changed));
            await _db.SaveChangesAsync();
            return Ok(new { success = true, data = new { completion_score = s.CompletionScore, level = s.Level.ToString() } });
        }

        [HttpPost("{id:int}/assign")]
        public async Task<IActionResult> Assign(int id, [FromBody] SubmissionAssignRequest r)
        {
            if (!await Can(AssignKey, EPermissionType.Write)) return Forbidden("assign public submissions");
            var s = await _db.PropertySubmissions.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (s.Status is ESubmissionStatus.Converted) return Ok(new { success = false, message = "This submission has already been converted." });

            string? assigneeName = null;
            if (r.UserId != null)
            {
                var u = await _db.Users.AsNoTracking().Where(x => x.Id == r.UserId).Select(x => new { x.Id, x.Name, x.IsActive }).FirstOrDefaultAsync();
                if (u == null || u.IsActive == false) return Ok(new { success = false, message = "That employee can't be assigned." });
                assigneeName = u.Name;
            }

            s.AssignedTo = r.UserId;
            _service.AddHistory(s, ESubmissionHistoryType.Assigned, r.UserId == null ? "Unassigned" : $"Assigned to {assigneeName}" + (string.IsNullOrWhiteSpace(r.Note) ? "" : $" — {r.Note}"), relatedUserId: r.UserId);
            await _db.SaveChangesAsync();

            if (r.UserId != null && r.UserId != UserId)
                await _notifications.NotifyUserAsync(r.UserId.Value, ENotificationType.PropertySubmissionAssigned, "New property submission assigned",
                    $"{s.Name} ({s.Code}) — please contact the owner.", link: $"/product/submissions?open={s.Id}", relatedId: s.Id);
            return Ok(new { success = true });
        }

        [HttpPost("{id:int}/status")]
        public async Task<IActionResult> SetStatus(int id, [FromBody] SubmissionStatusRequest r)
        {
            if (!await CanWorkAsync()) return Forbidden("change public submissions");
            if (r.Status is ESubmissionStatus.Converted) return Ok(new { success = false, message = "A submission is converted by creating the property from it." });
            if (r.Status is ESubmissionStatus.Rejected) return Ok(new { success = false, message = "Use Reject so a reason is recorded." });

            var s = await _db.PropertySubmissions.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s)) return Forbidden("work on this submission");
            if (s.Status == ESubmissionStatus.Converted) return Ok(new { success = false, message = "This submission has already been converted." });

            var from = s.Status;
            s.Status = r.Status;
            if (r.NextActionAt != null) { s.NextActionAt = r.NextActionAt; s.OverdueNotified = false; }
            if (r.Status != ESubmissionStatus.Rejected) s.RejectedReason = null;
            _service.AddHistory(s, r.Status == ESubmissionStatus.Contacted ? ESubmissionHistoryType.Contacted : ESubmissionHistoryType.StatusChanged, r.Note, from, r.Status, r.NextActionAt);
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        /// A note or contact attempt, optionally scheduling the next call (pre-conversion follow-up lives here;
        /// after conversion the property's normal ProductFollowUp takes over).
        [HttpPost("{id:int}/note")]
        public async Task<IActionResult> Note(int id, [FromBody] SubmissionNoteRequest r)
        {
            if (!await CanWorkAsync()) return Forbidden("add notes");
            if (string.IsNullOrWhiteSpace(r.Note) && !r.Contacted) return Ok(new { success = false, message = "Please write a note." });
            var s = await _db.PropertySubmissions.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s)) return Forbidden("work on this submission");

            var from = s.Status;
            if (r.Contacted && s.Status == ESubmissionStatus.New) s.Status = ESubmissionStatus.Contacted;
            if (r.Contacted)
            {
                s.ContactCount++;
                s.FirstContactAt ??= NowMs();
                s.LastContactAt = NowMs();
                // A call is the follow-up: without a promised next call nothing is pending, so it cannot turn overdue.
                if (r.NextActionAt == null) { s.NextActionAt = null; s.OverdueNotified = false; }
            }
            if (r.NextActionAt != null) { s.NextActionAt = r.NextActionAt; s.OverdueNotified = false; }
            _service.AddHistory(s, r.Contacted ? ESubmissionHistoryType.Contacted : ESubmissionHistoryType.Note, r.Note,
                from == s.Status ? null : from, from == s.Status ? null : s.Status, r.NextActionAt);
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [HttpPost("{id:int}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] SubmissionRejectRequest r)
        {
            if (!await Can(Key, EPermissionType.Delete) && !await Can(FollowUpKey, EPermissionType.Write)) return Forbidden("reject public submissions");
            var reason = SubmissionText.Clean(r.Reason, 500);
            if (reason == null) return Ok(new { success = false, message = "Please give a short reason." });
            var s = await _db.PropertySubmissions.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s)) return Forbidden("work on this submission");
            if (s.Status == ESubmissionStatus.Converted) return Ok(new { success = false, message = "This submission has already been converted." });

            var from = s.Status;
            s.Status = ESubmissionStatus.Rejected;
            s.RejectedReason = reason;
            _service.AddHistory(s, ESubmissionHistoryType.Rejected, reason, from, ESubmissionStatus.Rejected);
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        // ── Call-center follow-up panel ─────────────────────────────────────────────

        private static readonly ESubmissionStatus[] OpenStatuses = { ESubmissionStatus.New, ESubmissionStatus.Contacted, ESubmissionStatus.InformationCollection };

        /// GET api/property-submissions/follow-ups?view=new|today|overdue|scheduled|qualified|all&mine=&search=&page=&page_size=
        /// The call center queue. Without the "see all" key a user only gets what is assigned to them.
        [HttpGet("follow-ups")]
        public async Task<IActionResult> FollowUps([FromQuery] string? view, [FromQuery] bool mine, [FromQuery] string? search,
            [FromQuery(Name = "assigned_to")] int? assignedTo, [FromQuery] ESubmissionSource? source, [FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 20)
        {
            if (!await Can(FollowUpKey, EPermissionType.Read)) return Forbidden("view the submission follow-ups");
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var me = UserId;
            var all = await Can(SubmissionKeys.ViewAll, EPermissionType.Write);
            var now = NowMs();
            // Bangladesh day boundary (UTC+6), the same clock the office schedule uses.
            var bdNow = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(6));
            var endOfToday = new DateTimeOffset(bdNow.Date.AddDays(1), TimeSpan.FromHours(6)).ToUnixTimeMilliseconds();

            var scope = Base().AsNoTracking().Where(s => s.Status != ESubmissionStatus.Rejected && s.Status != ESubmissionStatus.Duplicate);
            if (!all || mine) scope = scope.Where(s => s.AssignedTo == me);
            if (source != null) scope = scope.Where(s => s.Source == source);
            if (all && assignedTo != null) scope = scope.Where(s => assignedTo == -1 ? s.AssignedTo == null : s.AssignedTo == assignedTo);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var t = search.Trim();
                var phoneKey = PhoneNumberHelper.ToContainsKey(t); // phone in any format: "01675827778" finds "+880 1675-827778"
                scope = scope.Where(s => s.Code.Contains(t) || s.Name.Contains(t) || s.Phone.Contains(t) || (phoneKey != null && s.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey)));
            }

            var open = scope.Where(s => OpenStatuses.Contains(s.Status));
            var counts = new
            {
                @new = await open.CountAsync(s => s.Status == ESubmissionStatus.New),
                today = await open.CountAsync(s => s.NextActionAt != null && s.NextActionAt >= now && s.NextActionAt < endOfToday),
                overdue = await open.CountAsync(s => s.NextActionAt != null && s.NextActionAt < now),
                scheduled = await open.CountAsync(s => s.NextActionAt != null && s.NextActionAt >= now),
                qualified = await scope.CountAsync(s => s.Status == ESubmissionStatus.Qualified && s.ConvertedProductId == null),
                open = await open.CountAsync(),
            };

            var q = (view?.ToLowerInvariant()) switch
            {
                "new" => open.Where(s => s.Status == ESubmissionStatus.New).OrderBy(s => s.CreatedAt),
                "today" => open.Where(s => s.NextActionAt != null && s.NextActionAt >= now && s.NextActionAt < endOfToday).OrderBy(s => s.NextActionAt),
                "overdue" => open.Where(s => s.NextActionAt != null && s.NextActionAt < now).OrderBy(s => s.NextActionAt),
                "scheduled" => open.Where(s => s.NextActionAt != null && s.NextActionAt >= now).OrderBy(s => s.NextActionAt),
                "qualified" => scope.Where(s => s.Status == ESubmissionStatus.Qualified && s.ConvertedProductId == null).OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt),
                "all" => scope.OrderByDescending(s => s.CreatedAt),
                _ => open.OrderBy(s => s.NextActionAt == null).ThenBy(s => s.NextActionAt).ThenBy(s => s.CreatedAt),
            };
            var total = await q.CountAsync();
            var rows = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            var ids = rows.Select(r => r.Id).ToList();
            var imgs = await _db.PropertySubmissionImages.AsNoTracking().Where(i => ids.Contains(i.SubmissionId))
                .GroupBy(i => i.SubmissionId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            return Ok(new { success = true, data = new { items = rows.Select(r => Shape(r, imgs.GetValueOrDefault(r.Id))), total, page, page_size = pageSize, counts } });
        }

        /// Everybody who can be the call-center person (hold the receive key): the filter of people who see all.
        [HttpGet("call-center-people")]
        public async Task<IActionResult> CallCenterPeople()
        {
            if (!await Can(FollowUpKey, EPermissionType.Read)) return Forbidden("view this");
            var ids = await _actors.GetHoldersAsync(SubmissionKeys.Receive);
            var users = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).OrderBy(u => u.Name).Select(u => new { id = u.Id, name = u.Name }).ToListAsync();
            return Ok(new { success = true, data = users });
        }

        // ── Hand-off to onboarding ──────────────────────────────────────────────────

        /// People who can be chosen as the product person (hold Write on the onboarding-tasks key).
        [HttpGet("product-persons")]
        public async Task<IActionResult> ProductPersons()
        {
            if (!await Can(SubmissionKeys.SendToOnboarding, EPermissionType.Write)) return Forbidden("send submissions to onboarding");
            var ids = await _actors.GetHoldersAsync(SubmissionKeys.OnboardingTasks);
            var users = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id) && u.IsActive != false).OrderBy(u => u.Name).Select(u => new { id = u.Id, name = u.Name }).ToListAsync();
            return Ok(new { success = true, data = users });
        }

        /// The call center says the owner is genuine: pick a product person, who is told and creates the property from the prefilled DC form.
        [HttpPost("{id:int}/send-to-onboarding")]
        public async Task<IActionResult> SendToOnboarding(int id, [FromBody] SubmissionOnboardingRequest r)
        {
            if (!await Can(SubmissionKeys.SendToOnboarding, EPermissionType.Write)) return Forbidden("send submissions to onboarding");
            var s = await _db.PropertySubmissions.Include(x => x.History).Include(x => x.Area).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s)) return Forbidden("work on this submission");
            if (s.Status == ESubmissionStatus.Converted) return Ok(new { success = false, message = "This submission has already been converted to a property." });
            if (s.Status is ESubmissionStatus.Rejected or ESubmissionStatus.Duplicate) return Ok(new { success = false, message = "Re-open this submission before sending it to onboarding." });

            var person = await _db.Users.AsNoTracking().Where(u => u.Id == r.UserId && u.IsActive != false).Select(u => new { u.Id, u.Name }).FirstOrDefaultAsync();
            if (person == null || !await _actors.IsWriterAsync(person.Id, SubmissionKeys.OnboardingTasks))
                return Ok(new { success = false, message = "Pick a product person from the list." });

            var note = SubmissionText.Clean(r.Note, 1000, multiline: true);
            var from = s.Status;
            var resend = s.OnboardingAssigneeId != null;
            s.Status = ESubmissionStatus.Qualified;
            s.OnboardingAssigneeId = person.Id;
            s.OnboardingAssignedAt = NowMs();
            s.OnboardingAssignedBy = UserId;
            s.OnboardingNote = note;
            // Waiting for onboarding is no longer a call-center deadline.
            s.NextActionAt = null;
            s.OverdueNotified = false;
            _service.AddHistory(s, ESubmissionHistoryType.SentToOnboarding, (resend ? "Re-assigned to " : "Sent to onboarding: ") + person.Name + (note == null ? "" : " — " + note),
                from == s.Status ? null : from, s.Status, relatedUserId: person.Id);
            await _db.SaveChangesAsync();

            if (person.Id != UserId)
                await _notifications.NotifyUserAsync(person.Id, ENotificationType.PropertySubmissionOnboarding, "Property ready to onboard",
                    $"{s.Name} ({s.Phone}) confirmed they want to list a property{(s.Area != null ? " in " + s.Area.Name : "")}. Create it from the prefilled DC form.",
                    link: $"/product/onboarding-tasks?open={s.Id}", relatedId: s.Id);
            return Ok(new { success = true });
        }

        /// GET api/property-submissions/onboarding-tasks?view=waiting|done|rejected&search=&page=
        /// What was sent to a product person. Own tasks only, unless the caller holds the inbox read permission.
        [HttpGet("onboarding-tasks")]
        public async Task<IActionResult> OnboardingTasks([FromQuery] string? view, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 20)
        {
            if (!await Can(SubmissionKeys.OnboardingTasks, EPermissionType.Read)) return Forbidden("view onboarding tasks");
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);
            var me = UserId;
            var all = await Can(Key, EPermissionType.Read);

            var scope = Base().AsNoTracking().Where(s => s.OnboardingAssigneeId != null);
            if (!all) scope = scope.Where(s => s.OnboardingAssigneeId == me);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var t = search.Trim();
                var phoneKey = PhoneNumberHelper.ToContainsKey(t); // phone in any format: "01675827778" finds "+880 1675-827778"
                scope = scope.Where(s => s.Code.Contains(t) || s.Name.Contains(t) || s.Phone.Contains(t) || (phoneKey != null && s.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey)));
            }
            var counts = new
            {
                waiting = await scope.CountAsync(s => s.ConvertedProductId == null && s.Status != ESubmissionStatus.Rejected),
                done = await scope.CountAsync(s => s.ConvertedProductId != null),
                rejected = await scope.CountAsync(s => s.Status == ESubmissionStatus.Rejected),
            };
            var q = (view?.ToLowerInvariant()) switch
            {
                "done" => scope.Where(s => s.ConvertedProductId != null).OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt),
                "rejected" => scope.Where(s => s.Status == ESubmissionStatus.Rejected).OrderByDescending(s => s.UpdatedAt ?? s.CreatedAt),
                _ => scope.Where(s => s.ConvertedProductId == null && s.Status != ESubmissionStatus.Rejected).OrderBy(s => s.OnboardingAssignedAt),
            };
            var total = await q.CountAsync();
            var rows = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            var ids = rows.Select(r => r.Id).ToList();
            var imgs = await _db.PropertySubmissionImages.AsNoTracking().Where(i => ids.Contains(i.SubmissionId))
                .GroupBy(i => i.SubmissionId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            var by = rows.Where(r => r.OnboardingAssignedBy != null).Select(r => r.OnboardingAssignedBy!.Value).Distinct().ToList();
            var names = await _db.Users.AsNoTracking().Where(u => by.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
            return Ok(new
            {
                success = true,
                data = new
                {
                    items = rows.Select(r => new { submission = Shape(r, imgs.GetValueOrDefault(r.Id)), sent_by = r.OnboardingAssignedBy == null ? null : names.GetValueOrDefault(r.OnboardingAssignedBy.Value) }),
                    total, page, page_size = pageSize, counts
                }
            });
        }

        /// Field values for the DC form, so staff never retype what the owner already told us.
        /// The conversion itself happens when the form is saved (ProductController.AddProductBasicInfo with submission_id).
        [HttpGet("{id:int}/prefill")]
        public async Task<IActionResult> Prefill(int id)
        {
            if (!await Can(ConvertKey, EPermissionType.Write) && !await Can(SubmissionKeys.OnboardingTasks, EPermissionType.Write)) return Forbidden("convert public submissions");
            var s = await _db.PropertySubmissions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound(new { success = false, message = "Submission not found." });
            if (!await OwnsAsync(s) && s.OnboardingAssigneeId != UserId) return Forbidden("open this submission");
            if (s.Status == ESubmissionStatus.Converted) return Ok(new { success = false, message = "This submission has already been converted.", converted_product_id = s.ConvertedProductId });
            if (s.Status == ESubmissionStatus.Rejected) return Ok(new { success = false, message = "This submission was rejected. Re-open it first." });
            return Ok(new { success = true, data = _service.Prefill(s) });
        }

        /// For the amenities step of an already-converted property: what the owner originally ticked.
        [HttpGet("by-product/{productId:int}")]
        public async Task<IActionResult> ByProduct(int productId)
        {
            if (!await Can("dc_form", EPermissionType.Read) && !await Can(Key, EPermissionType.Read)) return Forbidden("view this");
            var s = await _db.PropertySubmissions.AsNoTracking().FirstOrDefaultAsync(x => x.ConvertedProductId == productId);
            if (s == null) return Ok(new { success = true, data = (object?)null });
            return Ok(new { success = true, data = new { id = s.Id, code = s.Code, amenities = SubmissionService.ParseAmenities(s.Amenities) } });
        }
    }
}
