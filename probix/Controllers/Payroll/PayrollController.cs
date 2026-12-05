using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using ProBix.Entity.Payroll;
using ProBix.Model.Payroll;
using ProBix.Repository;
using ProBix.Service;
using System.Security.Claims;

namespace ProBix.Controllers.Payroll
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PayrollController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<Department> _departmentRepository;
        private readonly PayrollCalculationService _calculationService;
        private readonly PayslipDocumentService _payslipDocumentService;
        private readonly string _uploadFolderPath;

        public PayrollController(
            AppDbContext db,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository,
            IRepository<Department> departmentRepository,
            PayrollCalculationService calculationService,
            PayslipDocumentService payslipDocumentService,
            IWebHostEnvironment environment)
        {
            _db = db;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _departmentRepository = departmentRepository;
            _calculationService = calculationService;
            _payslipDocumentService = payslipDocumentService;
            _uploadFolderPath = Path.Combine(environment.ContentRootPath, "uploads");
        }

        private async Task<bool> IsCallerHrOrAdmin()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

            if (userIdClaim == null) return false;

            var user = await _userRepository.FindOneAsync(u => u.Id.ToString() == userIdClaim);
            if (user?.IsSuper == true) return true;

            if (userRoleIdClaim == null) return false;
            var userRole = await _userRoleRepository.FindOneAsync(ur => ur.Id.ToString() == userRoleIdClaim);
            if (userRole == null) return false;

            var role = await _roleRepository.FindOneAsync(r => r.Id == userRole.RoleId);
            return role != null && role.DepartmentId == 6 && role.AccessLevel > 0;
        }

        // POST /api/Payroll/generate — creates/refreshes a Draft run and generates a payslip per matching employee.
        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] PayrollGenerateRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to generate payroll" });

                // Payroll is attendance-driven, so the running month's data isn't final yet —
                // only a fully completed past month can be generated.
                var now = DateTime.Now;
                bool isPastMonth = request.Year < now.Year || (request.Year == now.Year && request.Month < now.Month);
                if (!isPastMonth)
                    return Ok(new { success = false, message = "Payroll can only be generated for a completed past month, not the current or a future month." });

                var run = await _db.PayrollRuns.FirstOrDefaultAsync(r =>
                    r.Month == request.Month && r.Year == request.Year && r.BranchId == request.BranchId && r.DepartmentId == request.DepartmentId);

                if (run == null)
                {
                    run = new PayrollRun
                    {
                        Month = request.Month,
                        Year = request.Year,
                        BranchId = request.BranchId,
                        DepartmentId = request.DepartmentId,
                        Status = EPayrollRunStatus.Draft,
                        GeneratedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    };
                    _db.PayrollRuns.Add(run);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    run.GeneratedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    await _db.SaveChangesAsync();
                }

                // Resolve target employees: active users with an active salary, optionally scoped by
                // branch/department through their UserRole (AND-combined when both are supplied).
                var userRolesQuery = _db.UserRoles.Include(ur => ur.Role).AsQueryable();
                if (request.BranchId.HasValue) userRolesQuery = userRolesQuery.Where(ur => ur.BranchId == request.BranchId.Value);
                if (request.DepartmentId.HasValue) userRolesQuery = userRolesQuery.Where(ur => ur.Role != null && ur.Role.DepartmentId == request.DepartmentId.Value);

                var candidateUserIds = await userRolesQuery.Select(ur => ur.UserId).Distinct().ToListAsync();

                var activeUserIds = await _db.Users
                    .Where(u => candidateUserIds.Contains(u.Id) && u.IsActive != false)
                    .Select(u => u.Id)
                    .ToListAsync();

                // A resigned employee is deactivated once they leave, but their final salary is often
                // generated afterwards (e.g. resigns 15-Aug, deactivated same day, accountant runs
                // August payroll on 10-Sep). They must still get that final month — but never a later
                // one, since by then they genuinely didn't work at all. LastWorkingDate (set when HR
                // approves their Resignation — see ResignationController) is the authoritative source
                // for this, replacing the earlier "existing draft" / "deactivated this same month"
                // heuristics: eligible as long as the requested month starts on or before it.
                var requestMonthStartMs = new DateTimeOffset(new DateTime(request.Year, request.Month, 1), TimeSpan.Zero).ToUnixTimeMilliseconds();

                var eligibleAfterLastWorkingDateUserIds = await _db.Users
                    .Where(u => candidateUserIds.Contains(u.Id) && u.IsActive == false
                        && u.LastWorkingDate.HasValue && u.LastWorkingDate.Value >= requestMonthStartMs)
                    .Select(u => u.Id)
                    .ToListAsync();

                var targetUserIds = activeUserIds.Union(eligibleAfterLastWorkingDateUserIds).ToList();

                var results = new List<object>();
                var errors = new List<object>();

                foreach (var userId in targetUserIds)
                {
                    var hasSalary = await _db.EmployeeSalaries.AnyAsync(s => s.UserId == userId && s.IsActive);
                    if (!hasSalary) continue;

                    var isFinalized = await _db.Payslips.AnyAsync(p => p.UserId == userId && p.Month == request.Month && p.Year == request.Year && p.Status == EPayrollRunStatus.Finalized);
                    if (isFinalized) continue;

                    try
                    {
                        var payslip = await _calculationService.GeneratePayslipAsync(userId, request.Month, request.Year, run.Id);
                        results.Add(new { userId, payslipId = payslip.Id, payslip.NetPay });
                    }
                    catch (Exception ex)
                    {
                        errors.Add(new { userId, message = ex.Message });
                    }
                }

                if (results.Count > 0 && run.Status == EPayrollRunStatus.Finalized)
                {
                    run.Status = EPayrollRunStatus.Draft;
                    await _db.SaveChangesAsync();
                }

                return Ok(new { success = true, data = new { run, generated = results, errors } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("runs")]
        public async Task<IActionResult> GetRuns([FromQuery] int? year, [FromQuery] int? month)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view payroll runs" });

                var query = _db.PayrollRuns.Include(r => r.Branch).Include(r => r.Department).AsQueryable();
                if (year.HasValue) query = query.Where(r => r.Year == year.Value);
                if (month.HasValue) query = query.Where(r => r.Month == month.Value);

                var runs = await query.OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync();
                return Ok(new { success = true, data = runs });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("runs/{id}/payslips")]
        public async Task<IActionResult> GetRunPayslips(int id)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view payslips" });

                var payslips = await _db.Payslips
                    .Include(p => p.User)
                    .Include(p => p.Lines!).ThenInclude(l => l.PayHeadType)
                    .Where(p => p.PayrollRunId == id)
                    .ToListAsync();

                return Ok(new { success = true, data = payslips });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("payslips")]
        public async Task<IActionResult> GetPayslips([FromQuery] int year, [FromQuery] int month, [FromQuery] int? branchId, [FromQuery] int? departmentId)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view payslips" });

                var query = _db.Payslips
                    .Include(p => p.User)
                    .Include(p => p.Lines!).ThenInclude(l => l.PayHeadType)
                    .Where(p => p.Year == year && p.Month == month);

                if (branchId.HasValue || departmentId.HasValue)
                {
                    var userRolesQuery = _db.UserRoles.Include(ur => ur.Role).AsQueryable();
                    if (branchId.HasValue) userRolesQuery = userRolesQuery.Where(ur => ur.BranchId == branchId.Value);
                    if (departmentId.HasValue) userRolesQuery = userRolesQuery.Where(ur => ur.Role != null && ur.Role.DepartmentId == departmentId.Value);
                    
                    var userIds = await userRolesQuery.Select(ur => ur.UserId).Distinct().ToListAsync();
                    query = query.Where(p => userIds.Contains(p.UserId));
                }

                var payslips = await query.ToListAsync();

                // Clean up duplicates: one payslip per employee, prioritizing Finalized over Draft, then newest ID
                payslips = payslips
                    .GroupBy(p => p.UserId)
                    .Select(g => g.OrderByDescending(p => p.Status == EPayrollRunStatus.Finalized ? 1 : 0).ThenByDescending(p => p.Id).First())
                    .ToList();

                return Ok(new { success = true, data = payslips });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPost("runs/{id}/finalize")]
        public async Task<IActionResult> FinalizeRun(int id)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to finalize payroll" });

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                await _calculationService.FinalizeRunAsync(id, callerId);
                return Ok(new { success = true });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("payslip/{payslipId}")]
        public async Task<IActionResult> GetPayslip(int payslipId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var payslip = await _db.Payslips
                    .Include(p => p.User)
                    .Include(p => p.Lines!).ThenInclude(l => l.PayHeadType)
                    .FirstOrDefaultAsync(p => p.Id == payslipId);

                if (payslip == null) return Ok(new { success = false, message = "Payslip not found." });

                if (payslip.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this payslip" });

                return Ok(new { success = true, data = payslip });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // GET /api/Payroll/user/{userId} — payslip history for a specific employee (self, or HR viewing anyone).
        // Distinct from /my-payslips: this is what the Profile page's Payslips tab uses, since it may be
        // showing an employee other than the caller (HR looking at someone else's profile).
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetForUser(int userId, [FromQuery] int? year)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's payslips" });

                var query = _db.Payslips.Where(p => p.UserId == userId);
                if (year.HasValue) query = query.Where(p => p.Year == year.Value);

                var payslips = await query.OrderByDescending(p => p.Year).ThenByDescending(p => p.Month).ToListAsync();
                return Ok(new { success = true, data = payslips });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("my-payslips")]
        public async Task<IActionResult> GetMyPayslips([FromQuery] int? year)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var query = _db.Payslips.Where(p => p.UserId == callerId);
                if (year.HasValue) query = query.Where(p => p.Year == year.Value);

                var payslips = await query.OrderByDescending(p => p.Year).ThenByDescending(p => p.Month).ToListAsync();
                return Ok(new { success = true, data = payslips });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("payslip/{payslipId}/pdf")]
        public async Task<IActionResult> DownloadPayslipPdf(int payslipId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var payslip = await _db.Payslips.FirstOrDefaultAsync(p => p.Id == payslipId);
                if (payslip == null) return Ok(new { success = false, message = "Payslip not found." });

                if (payslip.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to download this payslip" });

                var result = await _payslipDocumentService.BuildPdfAsync(payslipId);
                if (result == null) return Ok(new { success = false, message = "Payslip not found." });

                return File(result.Bytes, "application/pdf", result.FileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
