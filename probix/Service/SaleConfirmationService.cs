using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Commission;
using ProBix.Entity.Payroll;
using ProBix.Entity.Product;
using ProBix.Entity.Sale;
using ProBix.Repository;

namespace ProBix.Service
{
    public class SaleConfirmationService
    {
        private readonly AppDbContext _db;
        private readonly CommissionRuleResolver _resolver;
        private readonly CommissionTierService _tierService;
        private readonly IRepository<ProBix.Entity.Sale.Sale> _saleRepository;

        public SaleConfirmationService(
            AppDbContext db,
            CommissionRuleResolver resolver,
            CommissionTierService tierService,
            IRepository<ProBix.Entity.Sale.Sale> saleRepository)
        {
            _db = db;
            _resolver = resolver;
            _tierService = tierService;
            _saleRepository = saleRepository;
        }

        public async Task<ProBix.Entity.Sale.Sale> ConfirmAsync(int saleId, int callerId)
        {
            return await _saleRepository.ExecuteInTransactionAsync(async () =>
            {
                var sale = await _db.Sales
                    .Include(s => s.Product)
                    .Include(s => s.Expenses)
                    .Include(s => s.IndividualCommissions)
                    .Include(s => s.MarketingPersons)
                    .Include(s => s.SupportStaffPersons)
                    .FirstOrDefaultAsync(s => s.Id == saleId);

                if (sale == null) throw new InvalidOperationException("Sale not found.");
                if (sale.Status == ESaleStatus.Confirmed) throw new InvalidOperationException("This sale is already confirmed.");
                if (sale.Product == null) throw new InvalidOperationException("This sale's product could not be found.");

                var totalExpenses = sale.Expenses?.Sum(e => e.Amount) ?? 0m;
                sale.NetCommission = sale.TotalCommission - totalExpenses;

                var purpose = sale.Product.Purpose;
                var entries = new List<SaleCommissionEntry>();

                await AddSalePersonEntriesAsync(sale, purpose, entries);
                await AddSimpleParticipantEntriesAsync(sale, purpose, entries);
                await AddManagerEntryAsync(sale, purpose, entries);
                await AddStipendEntriesAsync(sale, purpose, entries);

                foreach (var bonus in sale.IndividualCommissions ?? Enumerable.Empty<SaleIndividualCommission>())
                {
                    entries.Add(new SaleCommissionEntry
                    {
                        SaleId = sale.Id,
                        UserId = bonus.UserId,
                        ParticipantType = ECommissionParticipantType.Individual,
                        CommissionRuleId = null,
                        Percentage = null,
                        NetCommissionBase = null,
                        Amount = bonus.Amount,
                        Month = sale.Month,
                        Year = sale.Year,
                        Status = EAdjustmentStatus.Pending
                    });
                }

                sale.Status = ESaleStatus.Confirmed;
                sale.ConfirmedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                sale.ConfirmedBy = callerId;

                _db.SaleCommissionEntries.AddRange(entries);

                _db.ProductOnboardActivities.Add(new ProductOnboardActivity
                {
                    ProductId = sale.ProductId,
                    Status = ProductOnboardStatus.SoldOut
                });

                await _db.SaveChangesAsync();

                return sale;
            });
        }

        /// Builds the SalePerson entry/entries for the deal, branching per Purpose: Rent (flat rate, no
        /// tiering/self-lead bonus), Land (rate + self-lead bonus + profit-tier flat bonus), Sell (monthly
        /// sale-count tiering gated on the branch hitting 50% of its target, self-lead bonus stacked on top,
        /// and the DC/Product-person self-lead 40/60 split of the flat base-rate amount).
        private async Task AddSalePersonEntriesAsync(ProBix.Entity.Sale.Sale sale, PurposeType purpose, List<SaleCommissionEntry> entries)
        {
            var salePersonSelfGenerated = sale.LeadSourcePersonId.HasValue && sale.LeadSourcePersonId.Value == sale.SalePersonId;

            if (purpose == PurposeType.Rent)
            {
                var rule = await _resolver.ResolveAsync(ECommissionParticipantType.SalePerson, sale.SalePersonId, purpose);
                if (rule != null)
                    entries.Add(BuildPercentageEntry(sale, sale.SalePersonId, ECommissionParticipantType.SalePerson, rule, rule.Percentage ?? 0m));
                return;
            }

            if (purpose == PurposeType.Land)
            {
                var rule = await _resolver.ResolveAsync(ECommissionParticipantType.SalePerson, sale.SalePersonId, purpose);
                if (rule != null)
                {
                    var pct = (rule.Percentage ?? 0m) + (salePersonSelfGenerated ? (rule.SelfGeneratedBonusPercentage ?? 0m) : 0m);
                    entries.Add(BuildPercentageEntry(sale, sale.SalePersonId, ECommissionParticipantType.SalePerson, rule, pct));
                }

                var bonusTier = await _tierService.ResolveLandProfitBonusAsync(sale.TotalCommission);
                if (bonusTier != null)
                    entries.Add(BuildFlatEntry(sale, sale.SalePersonId, ECommissionParticipantType.SalePerson, bonusTier.BonusAmount, "Land profit-tier bonus"));

                return;
            }

            // Sell / Apartment
            var ordinal = await _tierService.GetSalePersonMonthlyOrdinalAsync(sale.SalePersonId, sale.Month, sale.Year);
            var targetMet = await _tierService.IsBranchApartmentTargetMetAsync(sale.BranchId, sale.Month, sale.Year, sale.Id);

            var baseRule = await _resolver.ResolveAsync(ECommissionParticipantType.SalePerson, sale.SalePersonId, purpose);
            var baseRate = baseRule?.Percentage ?? 0m;
            var selfGenBonus = salePersonSelfGenerated ? (baseRule?.SelfGeneratedBonusPercentage ?? 0m) : 0m;
            var baseAmount = Math.Round(sale.NetCommission * (baseRate / 100m), 2);

            decimal effectiveRate;
            decimal? tierFlatBonus = null;

            var tier = targetMet ? await _tierService.ResolveSalesCountTierAsync(ordinal, ECommissionParticipantType.SalePerson, purpose) : null;
            if (tier != null)
            {
                effectiveRate = tier.Percentage + selfGenBonus;
                tierFlatBonus = tier.FlatBonusAmount;
            }
            else
            {
                effectiveRate = baseRate + selfGenBonus;
            }

            var fullAmount = Math.Round(sale.NetCommission * (effectiveRate / 100m), 2);

            // DC/Product-person self-generated-lead 40/60 split — operates on the flat base-rate amount
            // only; the escalation above it (tiering, self-gen bonus) stays with the sale person untouched.
            int? splitPartnerUserId = null;
            var splitPartnerType = ECommissionParticipantType.DataCollector;
            if (sale.DataCollectorId.HasValue && sale.LeadSourcePersonId == sale.DataCollectorId)
            {
                splitPartnerUserId = sale.DataCollectorId;
                splitPartnerType = ECommissionParticipantType.DataCollector;
            }
            else if (sale.ProductPersonId.HasValue && sale.LeadSourcePersonId == sale.ProductPersonId)
            {
                splitPartnerUserId = sale.ProductPersonId;
                splitPartnerType = ECommissionParticipantType.ProductPerson;
            }

            decimal salePersonAmount;
            if (splitPartnerUserId.HasValue)
            {
                var escalationDelta = fullAmount - baseAmount;
                salePersonAmount = Math.Round(baseAmount * 0.6m, 2) + escalationDelta;

                entries.Add(new SaleCommissionEntry
                {
                    SaleId = sale.Id,
                    UserId = splitPartnerUserId.Value,
                    ParticipantType = splitPartnerType,
                    CommissionRuleId = null,
                    Percentage = null,
                    NetCommissionBase = sale.NetCommission,
                    Amount = Math.Round(baseAmount * 0.4m, 2),
                    Month = sale.Month,
                    Year = sale.Year,
                    Status = EAdjustmentStatus.Pending,
                    Note = "Self-generated-lead 40% split of sale person's base commission"
                });
            }
            else
            {
                salePersonAmount = fullAmount;
            }

            entries.Add(new SaleCommissionEntry
            {
                SaleId = sale.Id,
                UserId = sale.SalePersonId,
                ParticipantType = ECommissionParticipantType.SalePerson,
                CommissionRuleId = baseRule?.Id,
                Percentage = effectiveRate,
                NetCommissionBase = sale.NetCommission,
                Amount = Math.Round(salePersonAmount, 2),
                Month = sale.Month,
                Year = sale.Year,
                Status = EAdjustmentStatus.Pending,
                Note = splitPartnerUserId.HasValue ? "Net of self-generated-lead 40% split" : null
            });

            if (tierFlatBonus.HasValue && tierFlatBonus.Value != 0)
            {
                entries.Add(new SaleCommissionEntry
                {
                    SaleId = sale.Id,
                    UserId = sale.SalePersonId,
                    ParticipantType = ECommissionParticipantType.SalePerson,
                    CommissionRuleId = null,
                    Percentage = null,
                    NetCommissionBase = null,
                    Amount = tierFlatBonus.Value,
                    Month = sale.Month,
                    Year = sale.Year,
                    Status = EAdjustmentStatus.Pending,
                    Note = "Monthly sale-count tier flat bonus"
                });
            }
        }

        /// ProductPerson / DataCollector / LeadSourcePerson — plain Purpose-scoped rate lookups, no
        /// tiering or self-lead bonus of their own (their only self-lead-related payout is the additional
        /// 40% split entry added above, on top of whatever their normal entry here comes out to).
        private async Task AddSimpleParticipantEntriesAsync(ProBix.Entity.Sale.Sale sale, PurposeType purpose, List<SaleCommissionEntry> entries)
        {
            var participants = new (int? UserId, ECommissionParticipantType Type)[]
            {
                (sale.ProductPersonId, ECommissionParticipantType.ProductPerson),
                (sale.DataCollectorId, ECommissionParticipantType.DataCollector),
                (sale.LeadSourcePersonId, ECommissionParticipantType.LeadSourcePerson),
            };

            foreach (var p in participants)
            {
                if (!p.UserId.HasValue) continue;

                var rule = await _resolver.ResolveAsync(p.Type, p.UserId.Value, purpose);
                if (rule == null) continue;

                entries.Add(BuildPercentageEntry(sale, p.UserId.Value, p.Type, rule, rule.Percentage ?? 0m));
            }
        }

        /// Sales/Product Manager override commission — Sell-purpose only, per where the policy places it.
        private async Task AddManagerEntryAsync(ProBix.Entity.Sale.Sale sale, PurposeType purpose, List<SaleCommissionEntry> entries)
        {
            if (!sale.ManagerId.HasValue || purpose != PurposeType.Sell) return;

            var rule = await _resolver.ResolveAsync(ECommissionParticipantType.Manager, sale.ManagerId.Value, purpose);
            if (rule == null) return;

            entries.Add(BuildPercentageEntry(sale, sale.ManagerId.Value, ECommissionParticipantType.Manager, rule, rule.Percentage ?? 0m));
        }

        /// The six flat per-sale stipend slots (Call Center/Marketing/Accounts/HR/Legal/Support). Expects
        /// Mode == FixedAmount rules; typically configured Purpose-agnostic (Purpose == null), though the
        /// resolver still allows a purpose-specific override if ever needed.
        private async Task AddStipendEntriesAsync(ProBix.Entity.Sale.Sale sale, PurposeType purpose, List<SaleCommissionEntry> entries)
        {
            var stipendParticipants = new List<(int? UserId, ECommissionParticipantType Type)>
            {
                (sale.CallCenterPersonId, ECommissionParticipantType.CallCenter),
                (sale.AccountsPersonId, ECommissionParticipantType.Accounts),
                (sale.HrPersonId, ECommissionParticipantType.HR),
                (sale.LegalPersonId, ECommissionParticipantType.Legal),
            };

            stipendParticipants.AddRange((sale.MarketingPersons ?? Enumerable.Empty<SaleMarketingPerson>())
                .Select(mp => ((int?)mp.UserId, ECommissionParticipantType.Marketing)));
            stipendParticipants.AddRange((sale.SupportStaffPersons ?? Enumerable.Empty<SaleSupportStaffPerson>())
                .Select(sp => ((int?)sp.UserId, ECommissionParticipantType.SupportStaff)));

            foreach (var p in stipendParticipants)
            {
                if (!p.UserId.HasValue) continue;

                var rule = await _resolver.ResolveAsync(p.Type, p.UserId.Value, purpose);
                if (rule == null || rule.Mode != ECommissionRuleMode.FixedAmount || !rule.FixedAmount.HasValue) continue;

                entries.Add(new SaleCommissionEntry
                {
                    SaleId = sale.Id,
                    UserId = p.UserId.Value,
                    ParticipantType = p.Type,
                    CommissionRuleId = rule.Id,
                    Percentage = null,
                    NetCommissionBase = null,
                    Amount = rule.FixedAmount.Value,
                    Month = sale.Month,
                    Year = sale.Year,
                    Status = EAdjustmentStatus.Pending
                });
            }
        }

        private static SaleCommissionEntry BuildPercentageEntry(ProBix.Entity.Sale.Sale sale, int userId, ECommissionParticipantType type, CommissionRule rule, decimal percentage)
        {
            return new SaleCommissionEntry
            {
                SaleId = sale.Id,
                UserId = userId,
                ParticipantType = type,
                CommissionRuleId = rule.Id,
                Percentage = percentage,
                NetCommissionBase = sale.NetCommission,
                Amount = Math.Round(sale.NetCommission * (percentage / 100m), 2),
                Month = sale.Month,
                Year = sale.Year,
                Status = EAdjustmentStatus.Pending
            };
        }

        private static SaleCommissionEntry BuildFlatEntry(ProBix.Entity.Sale.Sale sale, int userId, ECommissionParticipantType type, decimal amount, string note)
        {
            return new SaleCommissionEntry
            {
                SaleId = sale.Id,
                UserId = userId,
                ParticipantType = type,
                CommissionRuleId = null,
                Percentage = null,
                NetCommissionBase = null,
                Amount = amount,
                Month = sale.Month,
                Year = sale.Year,
                Status = EAdjustmentStatus.Pending,
                Note = note
            };
        }
    }
}
