using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Notification;
using ProBix.Entity.Media;
using ProBix.Entity.Product;
using ProBix.Service.Media.Meta;
using ProBix.Service.Media;
using ProBix.Entity.Submission;
using ProBix.Model.Submission;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ProBix.Service.Submission
{
    public record SubmissionResult(bool Success, string? Code, string? Message);

    public interface ISubmissionService
    {
        Task<SubmissionResult> CreateAsync(PublicSubmissionRequest req, IReadOnlyList<(byte[] Bytes, string Name)> images, string? clientIp);
        void AddHistory(PropertySubmission s, ESubmissionHistoryType type, string? note = null, ESubmissionStatus? from = null, ESubmissionStatus? to = null, long? nextActionAt = null, int? relatedUserId = null);
        Task RecalculateAsync(PropertySubmission s);
        object Prefill(PropertySubmission s);
        /// null = OK to convert, otherwise a friendly reason it can't be.
        Task<string?> CheckConvertibleAsync(int submissionId);
        /// Marks the submission Converted, links it to the new property, records history and copies the owner's photos next to the property's media.
        Task LinkToProductAsync(int submissionId, int productId);
        /// A Meta lead of an "Owners" campaign becomes a submission for the call center. Null = already stored.
        Task<PropertySubmission?> CreateFromMetaAsync(ProBix.Service.Media.Meta.MetaLead lead, ProBix.Entity.Media.AdCampaign campaign, CancellationToken ct = default);
    }

    public class SubmissionService : ISubmissionService
    {
        private static readonly string[] Facings = { "North", "South", "East", "West", "North-East", "North-West", "South-East", "South-West" };
        private static readonly string[] Contacts = { "call", "whatsapp", "email" };

        private readonly AppDbContext _db;
        private readonly ISubmissionImageStorage _storage;
        private readonly IConfiguration _config;
        private readonly ILogger<SubmissionService> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly IMediaActorResolver _actors;
        private readonly INotificationService _notifications;

        public SubmissionService(AppDbContext db, ISubmissionImageStorage storage, IConfiguration config, ILogger<SubmissionService> logger, IWebHostEnvironment env, IMediaActorResolver actors, INotificationService notifications)
        {
            _env = env;
            _actors = actors;
            _notifications = notifications;
            _db = db;
            _storage = storage;
            _config = config;
            _logger = logger;
        }

        /// Short, easy to say over the phone: PS-1005, PS-1006, ... Built from the highest id so far (ids are never reused), so it is
        /// unique; the caller retries with a higher attempt if two submissions arrive at the very same moment.
        /// The code is only ever shown to the owner and staff, never used to look a submission up publicly, so it need not be random.
        private async Task<string> NextCodeAsync(int attempt)
        {
            var max = await _db.PropertySubmissions.MaxAsync(x => (int?)x.Id) ?? 0;
            return "PS-" + (1000 + max + 1 + attempt);
        }

        private string? HashClient(string? ip)
        {
            if (string.IsNullOrEmpty(ip)) return null;
            var salt = _config["Submissions:HashSalt"] ?? "probix-submissions";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ip))).ToLowerInvariant();
        }

        public void AddHistory(PropertySubmission s, ESubmissionHistoryType type, string? note = null, ESubmissionStatus? from = null, ESubmissionStatus? to = null, long? nextActionAt = null, int? relatedUserId = null)
        {
            s.History ??= new List<PropertySubmissionHistory>();
            s.History.Add(new PropertySubmissionHistory
            {
                Type = type,
                FromStatus = from,
                ToStatus = to,
                Note = SubmissionText.Clean(note, 2000, multiline: true),
                NextActionAt = nextActionAt,
                RelatedUserId = relatedUserId
            });
        }

        /// Backend is the single source of truth for completeness.
        public async Task RecalculateAsync(PropertySubmission s)
        {
            var images = s.Images?.Count ?? await _db.PropertySubmissionImages.CountAsync(i => i.SubmissionId == s.Id);
            var (score, level) = SubmissionClassifier.Classify(s, images);
            s.CompletionScore = score;
            s.Level = level;
        }

        public async Task<SubmissionResult> CreateAsync(PublicSubmissionRequest req, IReadOnlyList<(byte[] Bytes, string Name)> images, string? clientIp)
        {
            var name = SubmissionText.Clean(req.Name, 255);
            if (name == null || name.Length < 2) return new(false, null, "Please enter your name.");

            var phone = SubmissionText.NormalizeBdPhone(req.Phone);
            if (phone == null) return new(false, null, "Please enter a valid Bangladeshi mobile number, for example 01712345678.");

            string? whatsapp = null;
            if (!string.IsNullOrWhiteSpace(req.Whatsapp))
            {
                whatsapp = SubmissionText.NormalizeBdPhone(req.Whatsapp);
                if (whatsapp == null) return new(false, null, "The WhatsApp number doesn't look right. You can leave it empty.");
            }

            string? email = null;
            if (!string.IsNullOrWhiteSpace(req.Email))
            {
                email = SubmissionText.NormalizeEmail(req.Email);
                if (email == null) return new(false, null, "The email address doesn't look right. You can leave it empty.");
            }

            var error = await ValidateNumbersAndRefsAsync(req);
            if (error != null) return new(false, null, error);

            if (images.Count > SubmissionImageStorage.MaxFiles) return new(false, null, $"You can attach up to {SubmissionImageStorage.MaxFiles} photos.");

            var s = new PropertySubmission
            {
                Source = ESubmissionSource.Website,
                Status = ESubmissionStatus.New,
                Name = name,
                Phone = phone,
                PhoneKey = PhoneNumberHelper.ToBangladeshiMsisdn(phone),
                Whatsapp = whatsapp,
                Email = email,
                PreferredContact = Contacts.Contains(req.PreferredContact?.Trim().ToLowerInvariant()) ? req.PreferredContact!.Trim().ToLowerInvariant() : null,
                Purpose = req.Purpose != null && Enum.IsDefined(req.Purpose.Value) ? req.Purpose : null,
                PropertyTypeId = req.PropertyTypeId,
                CityId = req.CityId,
                AreaId = req.AreaId,
                LocationText = SubmissionText.Clean(req.LocationText, 500),
                Address = SubmissionText.Clean(req.Address, 500),
                Latitude = req.Latitude,
                Longitude = req.Longitude,
                Size = req.Size is > 0 ? req.Size : null,
                MeasurementUnitId = req.MeasurementUnitId,
                Price = req.Price is > 0 ? req.Price : null,
                PriceNegotiable = req.PriceNegotiable,
                Bedrooms = req.Bedrooms,
                Bathrooms = req.Bathrooms,
                Balconies = req.Balconies,
                Floor = SubmissionText.Clean(req.Floor, 50),
                Facing = Facings.FirstOrDefault(f => string.Equals(f, req.Facing?.Trim(), StringComparison.OrdinalIgnoreCase)),
                Condition = req.Condition != null && Enum.IsDefined(req.Condition.Value) ? req.Condition : null,
                OwnershipType = req.OwnershipType != null && Enum.IsDefined(req.OwnershipType.Value) ? req.OwnershipType : null,
                Description = SubmissionText.Clean(req.Description, 4000, multiline: true),
                AiAssisted = req.AiAssisted,
                ClientHash = HashClient(clientIp),
                Images = new List<PropertySubmissionImage>(),
                History = new List<PropertySubmissionHistory>()
            };
            var amenities = AmenityCatalog.Sanitize(req.Amenities);
            s.Amenities = amenities.Count > 0 ? JsonSerializer.Serialize(amenities) : null;

            // Photos: validate everything first, only then write to disk.
            var stored = new List<StoredSubmissionImage>();
            var sort = 0;
            foreach (var (bytes, fileName) in images)
            {
                var (img, err) = await _storage.SaveAsync(bytes, fileName);
                if (img == null)
                {
                    foreach (var done in stored) _storage.Delete(done.FileName);
                    return new(false, null, err);
                }
                stored.Add(img);
                s.Images.Add(new PropertySubmissionImage { FileName = img.FileName, OriginalName = img.OriginalName, ContentType = img.ContentType, SizeBytes = img.SizeBytes, Sort = sort++ });
            }

            await AutoAssignAsync(s);
            await FlagDuplicatesAsync(s);
            await RecalculateAsync(s);
            AddHistory(s, ESubmissionHistoryType.Created, $"Submitted from the website ({s.Level}, {s.CompletionScore}% complete).", to: ESubmissionStatus.New);
            if (s.IsPossibleDuplicate) AddHistory(s, ESubmissionHistoryType.DuplicateFlagged, s.DuplicateReason);

            // The unique code is random so it can't be enumerated; retry on the (very unlikely) collision.
            for (var attempt = 0; attempt < 5; attempt++)
            {
                s.Code = await NextCodeAsync(attempt);
                try
                {
                    _db.PropertySubmissions.Add(s);
                    await _db.SaveChangesAsync();
                    await NotifyAssigneeAsync(s);
                    return new(true, s.Code, "Thank you! Our property consultant will contact you soon.");
                }
                catch (DbUpdateException ex) when (attempt < 4 && ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_property_submissions_code" })
                {
                    _db.Entry(s).State = EntityState.Detached;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Saving a public property submission failed");
                    foreach (var done in stored) _storage.Delete(done.FileName);
                    return new(false, null, "Something went wrong. Please try again.");
                }
            }
            foreach (var done in stored) _storage.Delete(done.FileName);
            return new(false, null, "Something went wrong. Please try again.");
        }

        /// A Meta lead-ad form of a campaign whose goal is "Owners": same record as the website seller form, so it goes through
        /// the Owner Follow-up panel and Send to onboarding. Purpose / type / area come from the campaign setting; every
        /// other form answer is kept in the description for the call center. Null = this Meta lead was already stored.
        public async Task<PropertySubmission?> CreateFromMetaAsync(MetaLead lead, AdCampaign campaign, CancellationToken ct = default)
        {
            var leadgenId = lead.Id.Length > 50 ? lead.Id[..50] : lead.Id;
            if (await _db.PropertySubmissions.AnyAsync(x => x.MetaLeadgenId == leadgenId, ct)) return null;

            string? Answer(params string[] keys) => keys.Select(k => lead.Fields.TryGetValue(k, out var v) ? v : null).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

            // Some forms ask for a WhatsApp number instead of a phone number (any field whose name says "whatsapp").
            var waKey = lead.Fields.Keys.FirstOrDefault(k => k.Contains("whatsapp", StringComparison.OrdinalIgnoreCase) || k.Contains("whats_app", StringComparison.OrdinalIgnoreCase));
            var whatsapp = waKey == null ? null : SubmissionText.NormalizeBdPhone(lead.Fields[waKey]);
            var rawPhone = Answer("phone_number", "phone");
            var phone = SubmissionText.NormalizeBdPhone(rawPhone);
            // No phone on the form: the WhatsApp number is the contact number, and the owner is tagged "prefers WhatsApp".
            var viaWhatsApp = phone == null && whatsapp != null;
            if (viaWhatsApp) { phone = whatsapp; rawPhone = lead.Fields[waKey!]; }
            var name = SubmissionText.Clean(Answer("full_name", "name") ?? string.Join(' ', new[] { Answer("first_name"), Answer("last_name") }.Where(x => !string.IsNullOrWhiteSpace(x))), 255)
                ?? phone ?? "Unknown";

            var handled = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "full_name", "name", "first_name", "last_name", "phone_number", "phone", "email" };
            if (waKey != null) handled.Add(waKey);
            var extra = lead.Fields.Where(f => !handled.Contains(f.Key) && !string.IsNullOrWhiteSpace(f.Value))
                .Select(f => $"{f.Key.Replace('_', ' ')}: {f.Value}");
            var description = SubmissionText.Clean(string.Join("\n", extra), 4000, multiline: true);

            int? cityId = null;
            if (campaign.QueryAreaId != null)
                cityId = await _db.Areas.AsNoTracking().Where(a => a.Id == campaign.QueryAreaId).Select(a => (int?)a.CityId).FirstOrDefaultAsync(ct);

            var s = new PropertySubmission
            {
                Source = ESubmissionSource.MetaAd,
                Status = ESubmissionStatus.New,
                AdCampaignId = campaign.Id,
                MetaLeadgenId = leadgenId,
                Name = name,
                // Phone is required for follow-up; a lead without a valid one is still kept (never lose an ad lead), with whatever was typed.
                Phone = phone ?? SubmissionText.Clean(rawPhone, 20) ?? "-",
                PhoneKey = phone == null ? null : PhoneNumberHelper.ToBangladeshiMsisdn(phone),
                Email = SubmissionText.NormalizeEmail(Answer("email")),
                Whatsapp = whatsapp,
                PreferredContact = viaWhatsApp ? "whatsapp" : null,
                Purpose = campaign.QueryPurpose,
                PropertyTypeId = campaign.QueryPropertyTypeId,
                AreaId = campaign.QueryAreaId,
                CityId = cityId,
                Description = description,
                Images = new List<PropertySubmissionImage>(),
                History = new List<PropertySubmissionHistory>()
            };

            await AutoAssignAsync(s, campaign.QueryAssigneeIds.Count > 0 ? campaign.QueryAssigneeIds : null);
            await FlagDuplicatesAsync(s);
            await RecalculateAsync(s);
            AddHistory(s, ESubmissionHistoryType.Created, $"From the Facebook ad “{campaign.Name}” ({s.Level}, {s.CompletionScore}% complete)." + (phone == null ? " The phone number looks invalid: check the form answer." : ""), to: ESubmissionStatus.New);
            if (s.IsPossibleDuplicate) AddHistory(s, ESubmissionHistoryType.DuplicateFlagged, s.DuplicateReason);

            for (var attempt = 0; attempt < 5; attempt++)
            {
                s.Code = await NextCodeAsync(attempt);
                try
                {
                    _db.PropertySubmissions.Add(s);
                    await _db.SaveChangesAsync(ct);
                    await NotifyAssigneeAsync(s);
                    return s;
                }
                catch (DbUpdateException ex) when (attempt < 4 && ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_property_submissions_code" })
                {
                    _db.Entry(s).State = EntityState.Detached;
                }
            }
            throw new InvalidOperationException("Could not generate a unique submission code.");
        }

        /// A new website submission goes to the call-center person with the fewest open ones, with the office-time limit as the first
        /// call deadline. Nobody holding the receive key = it stays unassigned in the inbox (never guessed).
        private async Task AutoAssignAsync(PropertySubmission s, IReadOnlyCollection<int>? preferred = null)
        {
            try
            {
                var pool = await _actors.GetHoldersAsync(SubmissionKeys.Receive);
                if (pool.Count == 0) return;
                // A campaign can name its own call-center people; only those who really are in the pool count, else everyone in it.
                if (preferred != null && pool.Where(preferred.Contains).ToList() is { Count: > 0 } chosen) pool = chosen;
                var open = new[] { ESubmissionStatus.New, ESubmissionStatus.Contacted, ESubmissionStatus.InformationCollection };
                var load = await _db.PropertySubmissions.AsNoTracking()
                    .Where(x => x.AssignedTo != null && pool.Contains(x.AssignedTo.Value) && open.Contains(x.Status))
                    .GroupBy(x => x.AssignedTo!.Value).Select(g => new { Id = g.Key, N = g.Count() }).ToListAsync();
                var who = pool.OrderBy(p => load.FirstOrDefault(l => l.Id == p)?.N ?? 0).ThenBy(p => p).First();
                var schedule = await OfficeSchedule.LoadAsync(_db);
                s.AssignedTo = who;
                s.NextActionAt = new DateTimeOffset(schedule.AddOfficeMinutes(DateTime.Now, Math.Round(schedule.QueryFollowUpHours * 60))).ToUnixTimeMilliseconds();
                AddHistory(s, ESubmissionHistoryType.Assigned, "Assigned automatically to the call center", relatedUserId: who);
            }
            catch (Exception ex)
            {
                // Never lose the visitor's submission because assignment failed: it just stays unassigned.
                _logger.LogError(ex, "Auto-assigning a public submission failed");
                s.AssignedTo = null;
                s.NextActionAt = null;
            }
        }

        private async Task NotifyAssigneeAsync(PropertySubmission s)
        {
            try
            {
                if (s.AssignedTo == null) return;
                await _notifications.NotifyUserAsync(s.AssignedTo.Value, ENotificationType.PropertySubmissionAssigned, "New property owner submission",
                    $"{s.Name} ({s.Phone}) wants to list a property. Call within the follow-up limit.",
                    link: $"/product/submission-follow-up?open={s.Id}", relatedId: s.Id);
            }
            catch (Exception ex) { _logger.LogError(ex, "Notifying about public submission {Code} failed", s.Code); }
        }

        /// Range checks + "does this id really exist" checks. Friendly messages: the website shows them as-is.
        private async Task<string?> ValidateNumbersAndRefsAsync(PublicSubmissionRequest r)
        {
            if (r.Size is < 0 or > 100_000_000) return "The property size doesn't look right.";
            if (r.Price is < 0 or > 1_000_000_000_000m) return "The price doesn't look right.";
            if (r.Bedrooms is < 0 or > 30 || r.Bathrooms is < 0 or > 30 || r.Balconies is < 0 or > 30) return "The number of rooms doesn't look right.";
            if (r.Latitude is < -90 or > 90 || r.Longitude is < -180 or > 180) return "The map location doesn't look right.";

            if (r.PropertyTypeId != null && !await _db.Set<PropertyType>().AnyAsync(p => p.Id == r.PropertyTypeId)) return "Please choose a valid property type.";
            if (r.CityId != null && !await _db.Set<ProBix.Entity.Master.City>().AnyAsync(c => c.Id == r.CityId)) return "Please choose a valid city.";
            if (r.AreaId != null && !await _db.Set<ProBix.Entity.Master.Area>().AnyAsync(a => a.Id == r.AreaId && (r.CityId == null || a.CityId == r.CityId))) return "Please choose a valid area.";
            if (r.MeasurementUnitId != null && !await _db.Set<ProBix.Entity.Master.MeasurementUnit>().AnyAsync(m => m.Id == r.MeasurementUnitId)) return "Please choose a valid size unit.";
            if (r.Size != null && r.MeasurementUnitId == null) return "Please choose the unit for the property size.";
            return null;
        }

        /// Flags, never rejects: a seller may legitimately resubmit or list two flats.
        private async Task FlagDuplicatesAsync(PropertySubmission s)
        {
            var reasons = new List<string>();
            var since = DateTimeOffset.UtcNow.AddDays(-30).ToUnixTimeMilliseconds();

            if (s.PhoneKey != null)
            {
                var same = await _db.PropertySubmissions.AsNoTracking()
                    .Where(x => x.PhoneKey == s.PhoneKey && x.Status != ESubmissionStatus.Rejected && x.CreatedAt >= since)
                    .OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Code }).FirstOrDefaultAsync();
                if (same != null)
                {
                    s.DuplicateOfId = same.Id;
                    reasons.Add($"Same phone as {same.Code} (last 30 days).");
                }

                var onListing = await _db.ProductBasicInfo.AsNoTracking()
                    .Where(p => p.SellerPhone == s.Phone || p.ReferrerPhone == s.Phone)
                    .Select(p => new { p.Id, p.PropertyId }).FirstOrDefaultAsync();
                if (onListing != null) reasons.Add($"Phone already on listing #{onListing.Id}{(string.IsNullOrEmpty(onListing.PropertyId) ? "" : " (" + onListing.PropertyId + ")")}.");
            }

            if (s.AreaId != null && s.Size != null && s.PropertyTypeId != null)
            {
                var lo = s.Size.Value * 0.95m;
                var hi = s.Size.Value * 1.05m;
                var similar = await _db.PropertySubmissions.AsNoTracking()
                    .Where(x => x.AreaId == s.AreaId && x.PropertyTypeId == s.PropertyTypeId && x.PhoneKey != s.PhoneKey && x.Size >= lo && x.Size <= hi && x.CreatedAt >= since && x.Status != ESubmissionStatus.Rejected)
                    .Select(x => x.Code).FirstOrDefaultAsync();
                if (similar != null) reasons.Add($"Similar property (same area, type and size) as {similar}.");
            }

            if (reasons.Count > 0)
            {
                s.IsPossibleDuplicate = true;
                s.DuplicateReason = string.Join(" ", reasons);
            }
        }

        /// Maps a submission onto the field names of ProductBasicInfoRequest (the DC form), so staff open the form already
        /// filled in. Fields the public can't know (zone, road, house no., product person) are left for staff.
        public object Prefill(PropertySubmission s)
        {
            var amenityKeys = ParseAmenities(s.Amenities);
            var f = new ProductFeature();
            var (gas, backup, parking) = AmenityCatalog.Apply(f, amenityKeys);
            var isLand = s.Purpose == PurposeType.Land;

            var remarks = new List<string> { $"Public website submission {s.Code}." };
            if (!string.IsNullOrWhiteSpace(s.LocationText)) remarks.Add($"Location given: {s.LocationText}");
            if (!string.IsNullOrWhiteSpace(s.Address)) remarks.Add($"Address given: {s.Address}");
            if (s.PriceNegotiable == true) remarks.Add("Price is negotiable.");
            if (!string.IsNullOrWhiteSpace(s.Description)) remarks.Add($"Seller description: {s.Description}");
            if (!string.IsNullOrWhiteSpace(s.OnboardingNote)) remarks.Add($"Call-center note: {s.OnboardingNote}");
            var unmapped = amenityKeys.Where(k => k is "wheelchair_ramp" or "step_free_entry").ToList();
            if (unmapped.Count > 0) remarks.Add("Also mentioned: " + string.Join(", ", unmapped));

            return new Dictionary<string, object?>
            {
                ["submission_id"] = s.Id,
                ["seller_name"] = s.Name,
                ["seller_phone"] = s.Phone,
                ["purpose"] = s.Purpose,
                ["property_type_id"] = s.PropertyTypeId,
                ["city_id"] = s.CityId,
                ["area_id"] = s.AreaId,
                ["asking_price"] = s.Price?.ToString("0.##"),
                ["size"] = isLand ? null : s.Size?.ToString("0.##"),
                ["measurement_unit_id"] = isLand ? null : s.MeasurementUnitId,
                ["land_size"] = isLand ? s.Size?.ToString("0.##") : null,
                ["land_mou_unit_id"] = isLand ? s.MeasurementUnitId : null,
                ["facing"] = s.Facing,
                ["bed_room"] = s.Bedrooms?.ToString(),
                ["bath_room"] = s.Bathrooms?.ToString(),
                ["balcony"] = s.Balconies?.ToString(),
                ["available_floor"] = s.Floor,
                ["ownership_type"] = s.OwnershipType,
                ["construction_status"] = s.Condition,
                ["titas_gas"] = gas,
                ["electricity_backup"] = backup,
                ["parking"] = parking ? "1" : null,
                ["remarks"] = string.Join("\n", remarks),
                ["public_description"] = s.Description,
                ["product_person_id"] = s.OnboardingAssigneeId,
                ["amenity_keys"] = amenityKeys
            };
        }

        public async Task<string?> CheckConvertibleAsync(int submissionId)
        {
            var st = await _db.PropertySubmissions.AsNoTracking().Where(x => x.Id == submissionId).Select(x => (ESubmissionStatus?)x.Status).FirstOrDefaultAsync();
            if (st == null) return "The public submission was not found.";
            if (st == ESubmissionStatus.Converted) return "This public submission has already been converted to a property.";
            if (st == ESubmissionStatus.Rejected) return "This public submission was rejected. Re-open it before converting.";
            return null;
        }

        public async Task LinkToProductAsync(int submissionId, int productId)
        {
            var s = await _db.PropertySubmissions.Include(x => x.History).Include(x => x.Images).FirstAsync(x => x.Id == submissionId);
            var from = s.Status;
            s.Status = ESubmissionStatus.Converted;
            s.ConvertedProductId = productId;
            AddHistory(s, ESubmissionHistoryType.Converted, $"Converted to property #{productId} through the DC form.", from, ESubmissionStatus.Converted);
            await _db.SaveChangesAsync();

            // Best effort, after the link is saved: a missing photo must never undo the conversion.
            try
            {
                var uploads = Path.Combine(_env.ContentRootPath, "uploads");
                Directory.CreateDirectory(uploads);
                var sort = 0;
                foreach (var img in s.Images!.OrderBy(i => i.Sort))
                {
                    var (bytes, type) = await _storage.ReadAsync(img.FileName);
                    if (bytes == null) continue;
                    var ext = type switch { "image/png" => ".png", "image/webp" => ".webp", _ => ".jpg" };
                    var name = $"{Guid.NewGuid():N}{ext}";
                    await File.WriteAllBytesAsync(Path.Combine(uploads, name), bytes);
                    _db.ProductImageVideo.Add(new ProductImageVideo { PropertyId = productId, MediaType = FileType.Image, Url = name, Sort = sort++ });
                }
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Copying submission photos to property {ProductId} failed", productId);
            }
        }

        public static List<string> ParseAmenities(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new();
            try { return AmenityCatalog.Sanitize(JsonSerializer.Deserialize<List<string>>(json)); }
            catch (JsonException) { return new(); }
        }
    }
}
