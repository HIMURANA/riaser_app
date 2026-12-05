using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Payroll;
using ProBix.Entity.Recruitment;
using ProBix.Model.Employee;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Recruitment;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;

namespace ProBix.Controllers.Employee
{
    /// HR creates the Probix account of a new employee — directly, or by converting a hired candidate — in one step:
    /// user, roles, starting salary, and the candidate link.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class EmployeeOnboardingController : ControllerBase
    {
        private const string ContentKey = "user_management";
        private const string PasswordAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IEmailSender _email;
        private readonly IConfiguration _config;
        private readonly ILeaveBalanceService _leave;

        public EmployeeOnboardingController(AppDbContext db, IMenuPermissionChecker permissions, IEmailSender email, IConfiguration config, ILeaveBalanceService leave)
        {
            _db = db;
            _permissions = permissions;
            _email = email;
            _config = config;
            _leave = leave;
        }

        private int CurrentUserId() => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

        private static string GeneratePassword(int length = 10)
        {
            var chars = new char[length];
            for (var i = 0; i < length; i++) chars[i] = PasswordAlphabet[RandomNumberGenerator.GetInt32(PasswordAlphabet.Length)];
            return new string(chars);
        }

        private static bool IsValidEmail(string email)
        {
            try { return new MailAddress(email).Address == email; }
            catch (FormatException) { return false; }
        }

        [HttpPost("create")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Create([FromBody] EmployeeCreateRequest request)
        {
            try
            {
                // Either the dedicated "Add Employee" menu permission or general User Management write access is enough.
                if (!await _permissions.HasAsync(User, "add_employee", EPermissionType.Write) && !await _permissions.HasAsync(User, ContentKey, EPermissionType.Write))
                    return StatusCode(403, new { success = false, message = "You don't have permission to add employees." });
                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var name = request.Name.Trim();
                var phone = request.Phone.Trim();
                var email = request.Email.Trim();
                if (name.Length == 0) return Ok(new { success = false, message = "Name is required." });
                if (!IsValidEmail(email)) return Ok(new { success = false, message = "Enter a valid email address." });
                if (PhoneNumberHelper.ToBangladeshiMsisdn(phone) == null) return Ok(new { success = false, message = "Enter a valid phone number." });

                var generated = string.IsNullOrWhiteSpace(request.Password);
                var password = generated ? GeneratePassword() : request.Password!.Trim();
                if (password.Length < 6) return Ok(new { success = false, message = "The password must be at least 6 characters." });

                // Roles: at least one, each real, no repeats.
                var roles = request.Roles.GroupBy(r => (r.RoleId, r.BranchId)).Select(g => g.Key).ToList();
                if (roles.Count == 0) return Ok(new { success = false, message = "Assign at least one role." });
                foreach (var (roleId, branchId) in roles)
                {
                    if (!await _db.Roles.AnyAsync(r => r.Id == roleId)) return Ok(new { success = false, message = "One of the selected roles no longer exists." });
                    if (!await _db.Branches.AnyAsync(b => b.Id == branchId)) return Ok(new { success = false, message = "Choose a branch for every role." });
                }

                // Duplicates: same email, or the same phone number written differently (01711… / +8801711…).
                if (await _db.Users.AnyAsync(u => u.Email == email)) return Ok(new { success = false, message = "This email address is already registered." });
                var phoneKey = PhoneNumberHelper.ToBangladeshiMsisdn(phone);
                var phones = await _db.Users.AsNoTracking().Select(u => u.Phone).ToListAsync();
                if (phones.Any(p => PhoneNumberHelper.ToBangladeshiMsisdn(p) == phoneKey)) return Ok(new { success = false, message = "This phone number is already registered." });

                // Converting a candidate: they must have accepted an offer, and not be an employee already.
                Candidate? candidate = null;
                if (request.CandidateId.HasValue)
                {
                    candidate = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == request.CandidateId);
                    if (candidate == null) return Ok(new { success = false, message = "Candidate not found!" });
                    if (candidate.UserId != null || candidate.Status == ECandidateStatus.Joined) return Ok(new { success = false, message = "This candidate has already been converted to an employee." });
                    if (candidate.Status == ECandidateStatus.Rejected) return Ok(new { success = false, message = "This candidate is rejected." });

                    var accepted = await _db.CandidateLetters.AnyAsync(l => l.CandidateId == candidate.Id && l.Status == ELetterStatus.Accepted);
                    if (!accepted) return Ok(new { success = false, message = "The candidate hasn't accepted an offer yet. Record their acceptance on the Offer Letters page first." });
                }

                var callerId = CurrentUserId();
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                await using var tx = await _db.Database.BeginTransactionAsync();

                var user = new User
                {
                    Name = name,
                    Phone = phone,
                    Email = email,
                    Password = password, // same scheme as sign-up/login today (plain); hashing is a separate, app-wide change
                    EmployeeId = string.IsNullOrWhiteSpace(request.EmployeeId) ? null : request.EmployeeId.Trim(),
                    JoiningDate = request.JoiningDate,
                    Dob = request.Dob,
                    AlternativePhone = string.IsNullOrWhiteSpace(request.AlternativePhone) ? null : request.AlternativePhone.Trim(),
                    Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
                    IsActive = true,
                    IsSuper = false
                };
                _db.Users.Add(user);
                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    return Ok(new { success = false, message = "An account with this email or phone number already exists." });
                }

                foreach (var (roleId, branchId) in roles)
                    _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId, BranchId = branchId, AssignBy = callerId, AssignAt = now });

                var leaveSummary = await AssignStartingLeaveAsync(user.Id, request.JoiningDate ?? now);

                if (request.GrossSalary is > 0)
                {
                    _db.EmployeeSalaries.Add(new EmployeeSalary
                    {
                        UserId = user.Id,
                        GrossSalary = request.GrossSalary.Value,
                        EffectiveFrom = request.JoiningDate ?? now,
                        IsActive = true,
                        Note = candidate != null ? "Set when the candidate joined (from the offer letter)." : "Set when the employee was added."
                    });
                }

                if (candidate != null)
                {
                    candidate.UserId = user.Id;
                    candidate.Status = ECandidateStatus.Joined;
                }

                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                // The account exists now; a failed welcome email must not undo it.
                bool? emailSent = null;
                string? emailError = null;
                if (request.SendWelcomeEmail)
                {
                    (emailSent, emailError) = await SendWelcomeAsync(user, password, callerId);
                }

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = user.Id,
                        name = user.Name,
                        email = user.Email,
                        phone = user.Phone,
                        password = generated ? password : null, // shown once so HR can pass it on; never returned otherwise
                        email_sent = emailSent,
                        email_error = emailError,
                        leave_balances = leaveSummary
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Could not create the employee.", error = ex.Message });
            }
        }

        /// Gives a new employee their starting leave. For every leave type marked "auto assign to new employees" a stored
        /// balance is created for their first leave year: the type's yearly maximum pro-rated by the months left in that
        /// year (the joining month counts), rounded to half days. It applies to that leave year only — from the next leave
        /// year the employee gets the full allowance like everyone else. Roster-earned and unlimited types are skipped
        /// (they have no yearly maximum to share out); types without the setting keep the default balance.
        private async Task<List<object>> AssignStartingLeaveAsync(int userId, long joiningMs)
        {
            var summary = new List<object>();

            var joining = DateTimeOffset.FromUnixTimeMilliseconds(joiningMs).UtcDateTime;
            var joiningYear = _leave.LeaveYearOf(joining);
            var currentYear = _leave.LeaveYearOf(DateTime.UtcNow);

            // Joining now or later: pro-rate from the joining month to the end of that leave year.
            // Back-dated account (joined in an earlier leave year): this year's allowance is the full one.
            var year = Math.Max(joiningYear, currentYear);
            var (_, periodEnd) = _leave.Period(year);
            var monthsLeft = joiningYear >= currentYear
                ? (periodEnd.Year * 12 + periodEnd.Month) - (joining.Year * 12 + joining.Month)
                : 12;
            monthsLeft = Math.Clamp(monthsLeft, 1, 12);

            var types = await _db.LeaveTypes
                .Where(t => t.AutoAssignNewEmployeeEnabled && !t.IsRoaster && t.MaxDaysAllowed != null)
                .ToListAsync();

            foreach (var t in types)
            {
                var days = Math.Round(t.MaxDaysAllowed!.Value * monthsLeft / 12m * 2m, MidpointRounding.AwayFromZero) / 2m;
                _db.LeaveBalances.Add(new Entity.Leave.LeaveBalance
                {
                    UserId = userId,
                    LeaveTypeId = t.Id,
                    Year = year,
                    AllocatedLeaveDays = days,
                    RemainingLeaveDays = days
                });
                summary.Add(new { leave_type = t.Name, days });
            }

            return summary;
        }

        private async Task<(bool Sent, string? Error)> SendWelcomeAsync(User user, string password, int callerId)
        {
            if (!_email.IsConfigured) return (false, "Email sending is not set up on the server.");

            var company = _config["Recruitment:CompanyName"] is { Length: > 0 } c ? c : "the company";
            var loginUrl = _config["App:LoginUrl"];
            var me = await _db.Users.AsNoTracking().Where(u => u.Id == callerId).Select(u => new { u.Name, u.Email }).FirstOrDefaultAsync();

            var body = $"Dear {user.Name},\n\nWelcome to {company}! Your Probix account is ready.\n\n" +
                       (string.IsNullOrWhiteSpace(loginUrl) ? "" : $"Sign in: {loginUrl}\n") +
                       $"Login: {user.Email} (or {user.Phone})\nTemporary password: {password}\n\n" +
                       "Please sign in and change your password right away.\n\n" +
                       $"Best regards,\n{me?.Name ?? "HR Team"}";

            var (ok, error) = await _email.SendAsync(user.Email!, user.Name, $"Your {company} Probix account", body, me?.Email, me?.Name);
            return (ok, error);
        }
    }
}
