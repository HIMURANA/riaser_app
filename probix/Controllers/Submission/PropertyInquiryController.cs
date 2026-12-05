using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Submission;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Submission;
using System.Security.Cryptography;

namespace ProBix.Controllers.Submission
{
    public class PublicInquiryRequest
    {
        [System.Text.Json.Serialization.JsonPropertyName("property_id")] public string? PropertyId { get; set; }
        public string? Kind { get; set; }
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Message { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("preferred_time")] public string? PreferredTime { get; set; }
        /// Honeypot: real visitors never fill this (hidden field).
        public string? Website { get; set; }
    }

    public class InquiryUpdateRequest
    {
        public EInquiryStatus? Status { get; set; }
        public string? Note { get; set; }
    }

    /// Public: a visitor asks about one property. Private: staff inbox (content key `property_inquiries`).
    [ApiController]
    public class PropertyInquiryController : ControllerBase
    {
        private const string Key = "property_inquiries";
        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IAdQueryService _queries;
        private readonly ILogger<PropertyInquiryController> _logger;

        public PropertyInquiryController(AppDbContext db, IMenuPermissionChecker permissions, IAdQueryService queries, ILogger<PropertyInquiryController> logger)
        {
            _db = db; _permissions = permissions; _queries = queries; _logger = logger;
        }

        private static string NewCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var chars = Enumerable.Range(0, 6).Select(_ => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)]);
            return "INQ-" + new string(chars.ToArray());
        }

        // ------------------------------------------------------------------ public
        [HttpPost("api/public/property-inquiries")]
        [AllowAnonymous]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> Create([FromBody] PublicInquiryRequest r)
        {
            // bots fill the hidden field: pretend it worked, store nothing
            if (!string.IsNullOrWhiteSpace(r.Website)) return Ok(new { success = true });

            var name = (r.Name ?? "").Trim();
            var phone = SubmissionText.NormalizeBdPhone(r.Phone);
            var propertyId = (r.PropertyId ?? "").Trim();
            if (name.Length < 2 || name.Length > 120) return BadRequest(new { success = false, field = "name", message = "Please enter your name." });
            if (phone == null) return BadRequest(new { success = false, field = "phone", message = "Please enter a valid Bangladeshi mobile number." });
            if (propertyId.Length is 0 or > 50) return BadRequest(new { success = false, message = "Missing property." });

            var found = await _db.ProductBasicInfo.AsNoTracking().Where(p => p.PropertyId == propertyId).Select(p => new { p.Id, p.Title }).FirstOrDefaultAsync();
            var title = found?.Title;
            var exists = found != null;
            if (!exists) return NotFound(new { success = false, message = "We couldn't find that property." });

            // double-click / resend: one open enquiry per phone + property within 10 minutes
            var since = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var duplicate = await _db.PropertyInquiries.AsNoTracking().AnyAsync(i => i.PropertyId == propertyId && i.Phone == phone && i.CreatedAt >= since);
            if (duplicate) return Ok(new { success = true });

            var kind = Enum.TryParse<EInquiryKind>(r.Kind, true, out var k) && Enum.IsDefined(k) ? k : EInquiryKind.Callback;
            var message = r.Message?.Trim();
            var time = r.PreferredTime?.Trim();
            var inquiry = new PropertyInquiry
            {
                Code = NewCode(),
                PropertyId = propertyId,
                PropertyTitle = title is { Length: > 300 } ? title[..300] : title,
                Kind = kind,
                Name = name,
                Phone = phone,
                Message = string.IsNullOrEmpty(message) ? null : (message.Length > 1000 ? message[..1000] : message),
                PreferredTime = string.IsNullOrEmpty(time) ? null : (time.Length > 100 ? time[..100] : time),
            };
            _db.PropertyInquiries.Add(inquiry);
            await _db.SaveChangesAsync();

            // Hand it to the call center (Form Queries). The inquiry is already saved, so a failure here must not fail the visitor.
            try { await _queries.CreateFromInquiryAsync(inquiry, found!.Id); }
            catch (Exception ex) { _logger.LogError(ex, "Creating a call-center query for inquiry {Code} failed.", inquiry.Code); }
            return Ok(new { success = true });
        }

        // ------------------------------------------------------------------ staff
        [HttpGet("api/property-inquiries")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] EInquiryStatus? status, [FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 20)
        {
            if (!await _permissions.HasAsync(User, Key, EPermissionType.Read)) return StatusCode(403, new { success = false, message = "You don't have permission to view property inquiries." });
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 5, 100);

            var q = _db.PropertyInquiries.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var t = search.Trim();
                var phoneKey = PhoneNumberHelper.ToContainsKey(t); // phone in any format: "01675827778" finds "+880 1675-827778"
                q = q.Where(i => i.Name.Contains(t) || i.Phone.Contains(t) || (phoneKey != null && i.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey)) || i.PropertyId.Contains(t) || i.Code.Contains(t));
            }
            if (status != null) q = q.Where(i => i.Status == status);

            var total = await q.CountAsync();
            var counts = await _db.PropertyInquiries.AsNoTracking().GroupBy(i => i.Status).Select(g => new { s = g.Key, n = g.Count() }).ToListAsync();
            var rows = await q.OrderByDescending(i => i.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    items = rows.Select(i => new
                    {
                        id = i.Id, code = i.Code, property_id = i.PropertyId, property_title = i.PropertyTitle, kind = i.Kind.ToString(), name = i.Name, phone = i.Phone,
                        message = i.Message, preferred_time = i.PreferredTime, status = i.Status.ToString(), note = i.Note, contacted_at = i.ContactedAt, created_at = i.CreatedAt
                    }),
                    total, page, page_size = pageSize,
                    status_counts = counts.ToDictionary(c => c.s.ToString(), c => c.n)
                }
            });
        }

        [HttpPatch("api/property-inquiries/{id:int}")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update(int id, [FromBody] InquiryUpdateRequest r)
        {
            if (!await _permissions.HasAsync(User, Key, EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission to edit property inquiries." });
            var i = await _db.PropertyInquiries.FirstOrDefaultAsync(x => x.Id == id);
            if (i == null) return NotFound(new { success = false, message = "Inquiry not found." });
            if (r.Status != null)
            {
                i.Status = r.Status.Value;
                if (r.Status == EInquiryStatus.Contacted && i.ContactedAt == null) i.ContactedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
            if (r.Note != null) i.Note = r.Note.Length > 1000 ? r.Note[..1000] : r.Note;
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }
}
