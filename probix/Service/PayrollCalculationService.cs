using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Payroll;
using ProBix.Entity.Sale;
using ProBix.Repository;

namespace ProBix.Service
{
    public class PayrollCalculationService
    {
        private readonly AppDbContext _db;
        private readonly MonthlyAttendanceSummaryService _attendanceSummaryService;
        private readonly IRepository<Payslip> _payslipRepository;
        private readonly IWhatsAppNotificationService _waNotificationService;

        public PayrollCalculationService(
            AppDbContext db,
            MonthlyAttendanceSummaryService attendanceSummaryService,
            IRepository<Payslip> payslipRepository,
            IWhatsAppNotificationService waNotificationService)
        {
            _db = db;
            _attendanceSummaryService = attendanceSummaryService;
            _payslipRepository = payslipRepository;
            _waNotificationService = waNotificationService;
        }

        public async Task<Payslip> GeneratePayslipAsync(int userId, int month, int year, int payrollRunId)
        {
            return await _payslipRepository.ExecuteInTransactionAsync(async () =>
            {
                // Wipe any existing (Draft) payslips for this user+month+year so regeneration is clean.
                var existingDrafts = await _db.Payslips
                    .Where(p => p.UserId == userId && p.Month == month && p.Year == year && p.Status == EPayrollRunStatus.Draft)
                    .ToListAsync();

                if (existingDrafts.Any())
                {
                    var draftIds = existingDrafts.Select(d => d.Id).ToList();
                    var existingLines = await _db.PayslipLines.Where(l => draftIds.Contains(l.PayslipId)).ToListAsync();
                    _db.PayslipLines.RemoveRange(existingLines);
                    _db.Payslips.RemoveRange(existingDrafts);
                    await _db.SaveChangesAsync();
                }

                var salary = await _db.EmployeeSalaries
                    .Where(s => s.UserId == userId && s.IsActive)
                    .OrderByDescending(s => s.EffectiveFrom)
                    .FirstOrDefaultAsync();

                if (salary == null)
                    throw new InvalidOperationException("No salary assigned for this employee.");

                var structure = salary.SalaryStructureId.HasValue
                    ? await _db.SalaryStructures.FirstOrDefaultAsync(s => s.Id == salary.SalaryStructureId.Value)
                    : await _db.SalaryStructures.FirstOrDefaultAsync(s => s.IsDefault && s.UserId == null && s.IsActive);

                if (structure == null)
                    throw new InvalidOperationException("No salary structure (company default or assigned) is configured.");

                var structureItems = await _db.SalaryStructureItems
                    .Include(i => i.PayHeadType)
                    .Where(i => i.SalaryStructureId == structure.Id)
                    .ToListAsync();

                var summary = await _attendanceSummaryService.GetSummaryAsync(userId, month, year);

                var payslip = new Payslip
                {
                    PayrollRunId = payrollRunId,
                    UserId = userId,
                    Month = month,
                    Year = year,
                    GrossSalary = salary.GrossSalary,
                    CalendarDays = summary.CalendarDays,
                    WorkingDays = summary.WorkingDays,
                    PresentDays = summary.PresentDays,
                    PaidLeaveDays = summary.PaidLeaveDays,
                    AbsentDays = summary.AbsentDays,
                    LateCount = summary.LateCount,
                    LateDeductionDays = summary.LateDeductionDays,
                    Status = EPayrollRunStatus.Draft
                };

                var lines = new List<PayslipLine>();

                foreach (var item in structureItems)
                {
                    if (item.PayHeadType == null) continue;
                    var amount = item.PayHeadType.CalculationType == EPayHeadCalculationType.Fixed
                        ? (item.FixedAmount ?? 0m)
                        : Math.Round(salary.GrossSalary * ((item.Percentage ?? 0m) / 100m), 2);

                    lines.Add(new PayslipLine
                    {
                        PayHeadTypeId = item.PayHeadTypeId,
                        LineType = EPayHeadCategory.Allowance,
                        Label = item.PayHeadType.Name,
                        Amount = amount
                    });
                }

                // Calculate Per Day Rate based on total base structure earnings so fixed allowances are also prorated
                var baseEarnings = lines.Where(l => l.LineType == EPayHeadCategory.Allowance).Sum(l => l.Amount);
                var perDayRate = summary.CalendarDays > 0 ? baseEarnings / (decimal)summary.CalendarDays : 0m;
                payslip.PerDayRate = Math.Round(perDayRate, 2);

                var absentType = await _db.PayHeadTypes.FirstOrDefaultAsync(t => t.Category == EPayHeadCategory.Deduction && t.CalculationType == EPayHeadCalculationType.SystemComputed && t.Name == "Absent");
                var lateType = await _db.PayHeadTypes.FirstOrDefaultAsync(t => t.Category == EPayHeadCategory.Deduction && t.CalculationType == EPayHeadCalculationType.SystemComputed && t.Name == "Late");

                if (absentType != null)
                {
                    // No-pay days = true unexplained absence + approved-but-unpaid leave — both mean no
                    // salary for that day, even though only the former is reported as "Absent" elsewhere.
                    var noPayDays = summary.AbsentDays + summary.UnpaidLeaveDays;

                    var absentAmount = 0m;
                    // If employee was completely absent for the whole month, deduction exactly equals base earnings to cancel it out
                    if (summary.PresentDays == 0 && summary.PaidLeaveDays == 0 && noPayDays > 0)
                    {
                        absentAmount = baseEarnings;
                    }
                    else
                    {
                        absentAmount = Math.Round(perDayRate * noPayDays, 2);
                    }

                    lines.Add(new PayslipLine
                    {
                        PayHeadTypeId = absentType.Id,
                        LineType = EPayHeadCategory.Deduction,
                        Label = absentType.Name,
                        Amount = absentAmount
                    });
                }

                if (lateType != null && summary.LateDeductionDays > 0)
                {
                    lines.Add(new PayslipLine
                    {
                        PayHeadTypeId = lateType.Id,
                        LineType = EPayHeadCategory.Deduction,
                        Label = lateType.Name,
                        Amount = Math.Round(perDayRate * summary.LateDeductionDays, 2)
                    });
                }

                var pendingAdjustments = await _db.PayrollAdjustments
                    .Include(a => a.PayHeadType)
                    .Where(a => a.UserId == userId && a.Month == month && a.Year == year && a.Status == EAdjustmentStatus.Pending)
                    .ToListAsync();

                foreach (var adj in pendingAdjustments)
                {
                    lines.Add(new PayslipLine
                    {
                        PayHeadTypeId = adj.PayHeadTypeId,
                        LineType = EPayHeadCategory.Deduction,
                        Label = adj.PayHeadType?.Name ?? "Adjustment",
                        Amount = adj.Amount,
                        SourceAdjustmentId = adj.Id,
                        Note = adj.Reason
                    });
                }

                var commissionType = await _db.PayHeadTypes.FirstOrDefaultAsync(t => t.Category == EPayHeadCategory.Allowance && t.Name == "Commission");

                if (commissionType != null)
                {
                    var pendingCommissions = await _db.SaleCommissionEntries
                        .Include(c => c.Sale!).ThenInclude(s => s!.Product)
                        .Where(c => c.UserId == userId && c.Month == month && c.Year == year && c.Status == EAdjustmentStatus.Pending)
                        .ToListAsync();

                    foreach (var commission in pendingCommissions)
                    {
                        var productTitle = commission.Sale?.Product?.Title ?? $"Property #{commission.Sale?.ProductId}";
                        lines.Add(new PayslipLine
                        {
                            PayHeadTypeId = commissionType.Id,
                            LineType = EPayHeadCategory.Allowance,
                            Label = $"Commission - {commission.ParticipantType} - {productTitle}",
                            Amount = commission.Amount,
                            SourceSaleCommissionId = commission.Id
                        });
                    }
                }

                payslip.TotalEarnings = lines.Where(l => l.LineType == EPayHeadCategory.Allowance).Sum(l => l.Amount);
                payslip.TotalDeductions = lines.Where(l => l.LineType == EPayHeadCategory.Deduction).Sum(l => l.Amount);
                payslip.NetPay = payslip.TotalEarnings - payslip.TotalDeductions;

                _db.Payslips.Add(payslip);
                await _db.SaveChangesAsync();

                foreach (var line in lines) line.PayslipId = payslip.Id;
                _db.PayslipLines.AddRange(lines);
                await _db.SaveChangesAsync();

                payslip.Lines = lines;
                return payslip;
            });
        }

        public async Task FinalizeRunAsync(int payrollRunId, int callerId)
        {
            var run = await _db.PayrollRuns.FirstOrDefaultAsync(r => r.Id == payrollRunId);
            if (run == null) throw new InvalidOperationException("Payroll run not found.");
            if (run.Status == EPayrollRunStatus.Finalized) throw new InvalidOperationException("This payroll run is already finalized.");

            var payslips = await _db.Payslips.Where(p => p.PayrollRunId == payrollRunId).ToListAsync();
            var payslipIds = payslips.Select(p => p.Id).ToList();
            var lines = await _db.PayslipLines.Where(l => payslipIds.Contains(l.PayslipId) && l.SourceAdjustmentId.HasValue).ToListAsync();

            foreach (var payslip in payslips) payslip.Status = EPayrollRunStatus.Finalized;

            var adjustmentIds = lines.Select(l => l.SourceAdjustmentId!.Value).Distinct().ToList();
            var adjustments = await _db.PayrollAdjustments.Where(a => adjustmentIds.Contains(a.Id)).ToListAsync();
            foreach (var adj in adjustments)
            {
                var line = lines.First(l => l.SourceAdjustmentId == adj.Id);
                adj.Status = EAdjustmentStatus.Applied;
                adj.AppliedPayslipId = line.PayslipId;
            }

            var commissionLines = await _db.PayslipLines.Where(l => payslipIds.Contains(l.PayslipId) && l.SourceSaleCommissionId.HasValue).ToListAsync();
            var commissionEntryIds = commissionLines.Select(l => l.SourceSaleCommissionId!.Value).Distinct().ToList();
            var commissionEntries = await _db.SaleCommissionEntries.Where(c => commissionEntryIds.Contains(c.Id)).ToListAsync();
            foreach (var entry in commissionEntries)
            {
                var line = commissionLines.First(l => l.SourceSaleCommissionId == entry.Id);
                entry.Status = EAdjustmentStatus.Applied;
                entry.AppliedPayslipId = line.PayslipId;
            }

            run.Status = EPayrollRunStatus.Finalized;
            run.FinalizedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            run.FinalizedBy = callerId;

            await _db.SaveChangesAsync();

            await _waNotificationService.NotifyPayslipsFinalizedAsync(payslipIds);
        }
    }
}
