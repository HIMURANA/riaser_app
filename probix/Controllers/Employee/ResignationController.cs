using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Employee;
using ProBix.Entity.Notification;
using ProBix.Model.Employee;
using ProBix.Repository;
using ProBix.Service;
using System.Security.Claims;

namespace ProBix.Controllers.Employee
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ResignationController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly INotificationService _notificationService;
        private readonly IWhatsAppNotificationService _waNotificationService;

        public ResignationController(
            AppDbContext db,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository,
            INotificationService notificationService,
            IWhatsAppNotificationService waNotificationService)
        {
            _db = db;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _notificationService = notificationService;
            _waNotificationService = waNotificationService;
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

        // GET /api/Resignation?userId= — an employee's own resignation history (self, or HR viewing anyone).
        [HttpGet]
        public async Task<IActionResult> GetForUser([FromQuery] int userId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's resignation history" });

                var items = await _db.Resignations
                    .Where(r => r.UserId == userId)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();

                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load resignation history", error = ex.Message });
            }
        }

        // GET /api/Resignation/All?status= — HR's review queue, mirroring the Leave dashboard widget.
        [HttpGet("All")]
        public async Task<IActionResult> GetAll([FromQuery] EResignationStatus? status)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view resignation requests" });

                var query = _db.Resignations.Include(r => r.User).AsQueryable();
                if (status.HasValue) query = query.Where(r => r.Status == status.Value);

                var items = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load resignation requests", error = ex.Message });
            }
        }

        // PUT /api/Resignation — an employee applies for resignation (self, or HR filing on their behalf).
        [HttpPut]
        public async Task<IActionResult> Apply([FromBody] ResignationApplyRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (request.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to file a resignation for this employee" });

                var target = await _userRepository.FindOneAsync(u => u.Id == request.UserId);
                if (target == null) return Ok(new { success = false, message = "Employee not found." });

                var alreadyPending = await _db.Resignations.AnyAsync(r => r.UserId == request.UserId && r.Status == EResignationStatus.Pending);
                if (alreadyPending)
                    return Ok(new { success = false, message = "There is already a pending resignation request for this employee." });

                var todayStartMs = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero).ToUnixTimeMilliseconds();
                if (request.LastWorkingDate < todayStartMs)
                    return Ok(new { success = false, message = "Last working day cannot be in the past." });

                var entity = new Resignation
                {
                    UserId = request.UserId,
                    LastWorkingDate = request.LastWorkingDate,
                    Reason = request.Reason,
                    Status = EResignationStatus.Pending
                };

                _db.Resignations.Add(entity);
                await _db.SaveChangesAsync();

                await _notificationService.NotifyHrAsync(
                    ENotificationType.ResignationApplied,
                    "New resignation request",
                    $"{target.Name} has applied for resignation.",
                    link: "/dashboard",
                    relatedId: entity.Id);

                await _waNotificationService.NotifyResignationAppliedAsync(entity.Id);

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to submit resignation request", error = ex.Message });
            }
        }

        // DELETE /api/Resignation/{id} — withdraw a still-pending request (self, or HR).
        [HttpDelete("{id}")]
        public async Task<IActionResult> Cancel(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var existing = await _db.Resignations.FirstOrDefaultAsync(r => r.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Resignation request not found." });

                if (existing.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to withdraw this resignation request" });

                if (existing.Status != EResignationStatus.Pending)
                    return Ok(new { success = false, message = "Only a pending resignation request can be withdrawn." });

                existing.Status = EResignationStatus.Cancelled;
                await _db.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to withdraw resignation request", error = ex.Message });
            }
        }

        // PUT /api/Resignation/{id}/approve — HR approval. This is what actually locks in the employee's
        // LastWorkingDate, which Payroll relies on to keep paying them through their final month.
        [HttpPut("{id}/approve")]
        public async Task<IActionResult> Approve(int id, [FromBody] ResignationActionRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to approve resignation requests" });

                var existing = await _db.Resignations.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Resignation request not found." });
                if (existing.Status != EResignationStatus.Pending)
                    return Ok(new { success = false, message = "Only a pending resignation request can be approved." });

                existing.Status = EResignationStatus.Approved;
                existing.ReviewedBy = callerId;
                existing.ReviewedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                existing.ReviewNote = request.Note;

                if (existing.User != null) existing.User.LastWorkingDate = existing.LastWorkingDate;

                await _db.SaveChangesAsync();

                await _notificationService.NotifyUserAsync(
                    existing.UserId,
                    ENotificationType.ResignationApproved,
                    "Resignation approved",
                    "Your resignation request has been approved.",
                    link: "/profile");

                await _waNotificationService.NotifyResignationDecisionAsync(existing.Id, approved: true);

                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to approve resignation request", error = ex.Message });
            }
        }

        // PUT /api/Resignation/{id}/reject — HR rejection. Does not touch LastWorkingDate.
        [HttpPut("{id}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] ResignationActionRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to reject resignation requests" });

                var existing = await _db.Resignations.FirstOrDefaultAsync(r => r.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Resignation request not found." });
                if (existing.Status != EResignationStatus.Pending)
                    return Ok(new { success = false, message = "Only a pending resignation request can be rejected." });

                existing.Status = EResignationStatus.Rejected;
                existing.ReviewedBy = callerId;
                existing.ReviewedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                existing.ReviewNote = request.Note;

                await _db.SaveChangesAsync();

                await _notificationService.NotifyUserAsync(
                    existing.UserId,
                    ENotificationType.ResignationRejected,
                    "Resignation rejected",
                    "Your resignation request has been rejected.",
                    link: "/profile");

                await _waNotificationService.NotifyResignationDecisionAsync(existing.Id, approved: false);

                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to reject resignation request", error = ex.Message });
            }
        }
    }
}
