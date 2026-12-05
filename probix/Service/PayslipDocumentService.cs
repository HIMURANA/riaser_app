using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Payroll;
using ProBix.Repository;

namespace ProBix.Service
{
    public record PayslipPdfResult(byte[] Bytes, string FileName);

    /// <summary>
    /// Builds the payslip PDF (QuestPDF via PayslipPdfGenerator) from a Payslip's stored
    /// lines/user. Shared by the authenticated download endpoint (PayrollController) and the
    /// public signed-link endpoint (PublicDocumentController) so the two never drift apart.
    /// </summary>
    public class PayslipDocumentService
    {
        private readonly AppDbContext _db;
        private readonly IRepository<Entity.Auth.User> _userRepository;
        private readonly IRepository<Entity.Auth.UserRole> _userRoleRepository;
        private readonly IRepository<Entity.Auth.Role> _roleRepository;
        private readonly IRepository<Entity.Master.Department> _departmentRepository;

        public PayslipDocumentService(
            AppDbContext db,
            IRepository<Entity.Auth.User> userRepository,
            IRepository<Entity.Auth.UserRole> userRoleRepository,
            IRepository<Entity.Auth.Role> roleRepository,
            IRepository<Entity.Master.Department> departmentRepository)
        {
            _db = db;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _departmentRepository = departmentRepository;
        }

        public async Task<PayslipPdfResult?> BuildPdfAsync(int payslipId)
        {
            var payslip = await _db.Payslips
                .Include(p => p.User)
                .Include(p => p.Lines!).ThenInclude(l => l.PayHeadType)
                .FirstOrDefaultAsync(p => p.Id == payslipId);

            if (payslip == null) return null;

            var user = payslip.User ?? await _userRepository.FindOneAsync(u => u.Id == payslip.UserId);

            var userRole = await _userRoleRepository.FindOneAsync(ur => ur.UserId == payslip.UserId);
            string? designation = null;
            string? department = null;
            if (userRole != null)
            {
                var role = await _roleRepository.FindOneAsync(r => r.Id == userRole.RoleId);
                designation = role?.Name;
                if (role?.DepartmentId.HasValue == true)
                {
                    var dept = await _departmentRepository.FindOneAsync(d => d.Id == role.DepartmentId.Value);
                    department = dept?.Name;
                }
            }

            var lines = payslip.Lines ?? new List<PayslipLine>();
            var pdfData = new PayslipPdfData
            {
                Name = user?.Name ?? "Employee",
                EmployeeId = user?.EmployeeId,
                Designation = designation,
                Department = department,
                Month = payslip.Month,
                Year = payslip.Year,
                GrossSalary = payslip.GrossSalary,
                PresentDays = payslip.PresentDays,
                AbsentDays = payslip.AbsentDays,
                LateCount = payslip.LateCount,
                Earnings = lines.Where(l => l.LineType == EPayHeadCategory.Allowance)
                    .Select(l => new PayslipLineData { Label = l.Label, Amount = l.Amount }).ToList(),
                Deductions = lines.Where(l => l.LineType == EPayHeadCategory.Deduction)
                    .Select(l => new PayslipLineData { Label = l.Label, Amount = l.Amount }).ToList(),
                TotalEarnings = payslip.TotalEarnings,
                TotalDeductions = payslip.TotalDeductions,
                NetPay = payslip.NetPay
            };

            var generator = new PayslipPdfGenerator();
            var pdfBytes = generator.GeneratePdf(pdfData);

            var safeName = string.Join("_", (user?.Name ?? "Employee").Split(Path.GetInvalidFileNameChars()));
            var monthLabel = new DateTime(payslip.Year, payslip.Month, 1).ToString("MMM_yyyy");

            return new PayslipPdfResult(pdfBytes, $"{safeName}_Payslip_{monthLabel}.pdf");
        }
    }
}
