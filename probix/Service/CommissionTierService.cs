using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Commission;
using ProBix.Entity.Product;
using ProBix.Entity.Sale;

namespace ProBix.Service
{
    /// Resolves the monthly sale-count tiering, the branch monthly-target gate, and the land
    /// profit-bracket bonus — the pieces of the commission engine that aren't a simple
    /// participant-scope rate lookup (that's CommissionRuleResolver's job).
    public class CommissionTierService
    {
        private readonly AppDbContext _db;

        public CommissionTierService(AppDbContext db)
        {
            _db = db;
        }

        /// Count of this sales person's other Confirmed, Sell-purpose sales in the same month/year, +1.
        /// Reflects confirmation order (existing SaleCommissionEntry rows are immutable snapshots, so a
        /// backdated sale confirmed later never retroactively renumbers already-issued entries).
        public async Task<int> GetSalePersonMonthlyOrdinalAsync(int salePersonId, int month, int year)
        {
            var count = await _db.Sales
                .Where(s => s.SalePersonId == salePersonId && s.Month == month && s.Year == year &&
                            s.Status == ESaleStatus.Confirmed && s.Product!.Purpose == PurposeType.Sell)
                .CountAsync();

            return count + 1;
        }

        /// Whether the branch has reached 50% of its Apartment (Sell) monthly target for this month, based
        /// on previously-Confirmed sales only. No monthly_target configured => treated as not met (the
        /// caller falls back to the flat regular rate). The sale currently being confirmed is naturally
        /// excluded because this is queried before its Status flips to Confirmed and is saved — excludeSaleId
        /// is kept as a defensive belt-and-braces filter, not because it's load-bearing today.
        public async Task<bool> IsBranchApartmentTargetMetAsync(int branchId, int month, int year, int? excludeSaleId = null)
        {
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var target = await _db.MonthlyTargets
                .Where(t => t.IsActive && t.Purpose == PurposeType.Sell && t.EffectiveFrom <= nowMs &&
                            (t.BranchId == branchId || t.BranchId == null))
                .OrderByDescending(t => t.BranchId == null ? 0 : 1)
                .ThenByDescending(t => t.EffectiveFrom)
                .FirstOrDefaultAsync();

            if (target == null) return false;

            var confirmedTotal = await _db.Sales
                .Where(s => s.BranchId == branchId && s.Month == month && s.Year == year &&
                            s.Status == ESaleStatus.Confirmed && s.Product!.Purpose == PurposeType.Sell &&
                            (!excludeSaleId.HasValue || s.Id != excludeSaleId.Value))
                .SumAsync(s => (decimal?)s.TotalCommission) ?? 0m;

            return confirmedTotal >= target.TargetAmount * 0.5m;
        }

        /// Bracket lookup by monthly sale-count ordinal. Prefers a purpose-specific tier row over a
        /// purpose-wildcard (Purpose == null) row when both cover the same ordinal.
        public async Task<SalesCountTier?> ResolveSalesCountTierAsync(int ordinal, ECommissionParticipantType participantType, PurposeType purpose)
        {
            var candidates = await _db.SalesCountTiers
                .Where(t => t.IsActive && t.ParticipantType == participantType &&
                            t.MinOrdinal <= ordinal && (t.MaxOrdinal == null || t.MaxOrdinal >= ordinal) &&
                            (t.Purpose == purpose || t.Purpose == null))
                .ToListAsync();

            return candidates.OrderBy(t => t.Purpose == null ? 1 : 0).FirstOrDefault();
        }

        /// Flat bonus bracket lookup by land deal profit (Sale.TotalCommission).
        public async Task<LandProfitBonusTier?> ResolveLandProfitBonusAsync(decimal profit)
        {
            var candidates = await _db.LandProfitBonusTiers
                .Where(t => t.IsActive && t.MinProfit <= profit)
                .ToListAsync();

            return candidates
                .Where(t => t.MaxProfit == null || profit < t.MaxProfit.Value)
                .OrderByDescending(t => t.MinProfit)
                .FirstOrDefault();
        }
    }
}
