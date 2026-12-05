using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Model.Product;

namespace ProBix.Service
{
    /// <summary>One existing listing that uses the phone number being typed in the data collector form.</summary>
    public sealed class PhoneMatchDto
    {
        public int Id { get; set; }
        public string? PropertyCode { get; set; }
        public string? Title { get; set; }
        public PurposeType Purpose { get; set; }
        public int PropertyTypeId { get; set; }
        public string? PropertyType { get; set; }
        public int AreaId { get; set; }
        public string? Area { get; set; }
        public string? Road { get; set; }
        public string? HouseNo { get; set; }
        public string? AskingPrice { get; set; }
        public string? AvailableFloor { get; set; }
        public string? AvailableUnit { get; set; }
        public string? SellerName { get; set; }
        public string? SellerPhone { get; set; }
        public string? ReferrerName { get; set; }
        public string? ReferrerPhone { get; set; }
        /// <summary>Which phone field(s) of that listing matched: "seller", "referrer".</summary>
        public List<string> MatchedOn { get; set; } = new();
        public int DcId { get; set; }
        public string? DcName { get; set; }
        public int? ProductPersonId { get; set; }
        public string? ProductPersonName { get; set; }
        public string? Branch { get; set; }
        /// <summary>Latest onboarding stage, e.g. "ApproveForListing". "DataCollect" when no activity exists yet.</summary>
        public string Status { get; set; } = nameof(ProductOnboardStatus.DataCollect);
        public long CreatedAt { get; set; }
        /// <summary>True when purpose, property type, area, road and house no. all equal the product being entered.</summary>
        public bool SameProduct { get; set; }
    }

    public interface IProductPhoneCheckService
    {
        /// <summary>Digits only, compared on the last 10 digits, so +8801711..., 01711... and 880 1711... are the same number. Null when too short.</summary>
        string? Normalize(string? phone);

        /// <param name="phones">Raw phone numbers typed in the form (referrer and/or seller).</param>
        /// <param name="excludeProductId">The listing being edited, which must not match itself.</param>
        /// <param name="candidate">The product being entered; when given, each match gets <see cref="PhoneMatchDto.SameProduct"/>.</param>
        Task<List<PhoneMatchDto>> FindAsync(IEnumerable<string?> phones, int? excludeProductId, ProductBasicInfoRequest? candidate, CancellationToken ct = default);
    }

    public class ProductPhoneCheckService : IProductPhoneCheckService
    {
        private readonly AppDbContext _db;

        public ProductPhoneCheckService(AppDbContext db) => _db = db;

        public string? Normalize(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return null;
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length < 10) return null;
            return digits[^10..];
        }

        private static string Key(string? s) => (s ?? "").Trim().ToLowerInvariant();

        public async Task<List<PhoneMatchDto>> FindAsync(IEnumerable<string?> phones, int? excludeProductId, ProductBasicInfoRequest? candidate, CancellationToken ct = default)
        {
            var wanted = phones.Select(Normalize).Where(n => n != null).Select(n => n!).Distinct().ToHashSet();
            if (wanted.Count == 0) return new();

            // Stored numbers carry formatting, so match on normalized digits in memory over just the phone columns.
            var slim = await _db.ProductBasicInfo.AsNoTracking()
                .Where(p => (p.SellerPhone != null && p.SellerPhone != "") || (p.ReferrerPhone != null && p.ReferrerPhone != ""))
                .Select(p => new { p.Id, p.SellerPhone, p.ReferrerPhone }).ToListAsync(ct);
            var hits = slim
                .Where(p => p.Id != excludeProductId)
                .Select(p => new
                {
                    p.Id,
                    Seller = Normalize(p.SellerPhone) is { } s && wanted.Contains(s),
                    Referrer = Normalize(p.ReferrerPhone) is { } r && wanted.Contains(r)
                })
                .Where(p => p.Seller || p.Referrer)
                .ToDictionary(p => p.Id);
            if (hits.Count == 0) return new();

            var ids = hits.Keys.ToList();
            var rows = await _db.ProductBasicInfo.AsNoTracking().Where(p => ids.Contains(p.Id))
                .Select(p => new PhoneMatchDto
                {
                    Id = p.Id, PropertyCode = p.PropertyId, Title = p.Title, Purpose = p.Purpose, PropertyTypeId = p.PropertyTypeId,
                    PropertyType = p.PropertyType != null ? p.PropertyType.Name : null, AreaId = p.AreaId, Area = p.Area != null ? p.Area.Name : null,
                    Road = p.Road, HouseNo = p.HouseNo, AskingPrice = p.AskingPrice, AvailableFloor = p.AvailableFloor, AvailableUnit = p.AvailableUnit,
                    SellerName = p.SellerName, SellerPhone = p.SellerPhone, ReferrerName = p.ReferrerName, ReferrerPhone = p.ReferrerPhone,
                    DcId = p.DcId, DcName = p.Dc != null ? p.Dc.Name : null,
                    ProductPersonId = p.ProductPersonId, ProductPersonName = p.ProductPerson != null ? p.ProductPerson.Name : null,
                    Branch = p.Branch != null ? p.Branch.Name : null, CreatedAt = p.CreatedAt
                }).ToListAsync(ct);

            var latest = (await _db.Set<ProductOnboardActivity>().AsNoTracking().Where(a => ids.Contains(a.ProductId))
                    .Select(a => new { a.ProductId, a.Status, a.CreatedAt, a.Id }).ToListAsync(ct))
                .GroupBy(a => a.ProductId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id).First().Status);

            foreach (var r in rows)
            {
                var h = hits[r.Id];
                if (h.Seller) r.MatchedOn.Add("seller");
                if (h.Referrer) r.MatchedOn.Add("referrer");
                r.Status = (latest.TryGetValue(r.Id, out var st) ? st : ProductOnboardStatus.DataCollect).ToString();
                if (candidate != null)
                    r.SameProduct = r.Purpose == candidate.Purpose && r.PropertyTypeId == candidate.PropertyTypeId && r.AreaId == candidate.AreaId
                                    && Key(r.Road) == Key(candidate.Road) && Key(r.HouseNo) == Key(candidate.HouseNo);
            }
            return rows.OrderByDescending(r => r.CreatedAt).ToList();
        }
    }
}
