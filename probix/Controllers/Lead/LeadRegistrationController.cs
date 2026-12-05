using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Model.Lead;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Security.Claims;

namespace ProBix.Controllers
{
    /// <summary>
    /// The Registered Products list: every product registered through a lead's Registration step, with the registration
    /// amount and commission. Sellers see and edit only their own registrations; everyone else with lead access sees all.
    /// </summary>
    [Route("api/lead-registration")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class LeadRegistrationController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IUserRepository _userRoleRepository;

        public LeadRegistrationController(AppDbContext context, IUserRepository userRoleRepository)
        {
            _context = context;
            _userRoleRepository = userRoleRepository;
        }

        private sealed record Caller(int UserId, bool SeesOnlyOwn);

        /// <summary>Same rule as opening leads (Access Rules > lead_access). Sales advisors (pool_sales_advisor) are limited to their own rows.</summary>
        private async Task<Caller?> GetCallerAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return null;
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(userRoleId)) return null;

            var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            var role = userRole?.Role;
            if (role == null || !await this.HasPermissionAsync(AccessKeys.LeadAccess, EPermissionType.Read)) return null;

            return new Caller(userId, await this.InPoolAsync(AccessKeys.PoolSalesAdvisor));
        }

        [HttpGet("")]
        public async Task<IActionResult> GetAll([FromQuery] long? from, [FromQuery] long? to, [FromQuery] int? seller, [FromQuery] int? productId, [FromQuery] int? leadId, [FromQuery] string? search)
        {
            try
            {
                var caller = await GetCallerAsync();
                if (caller == null) return Unauthorized(new { success = false, message = "Unauthorized User" });

                var query = _context.LeadRegistrations.AsNoTracking().AsQueryable();
                var regLines = await this.BusinessLinesAsync(_context);
                var regAll = regLines.All;
                var regList = regLines.List;
                query = query.Where(r => regAll || regList.Contains(r.Lead!.ClientRequirment!.Purpose)); // business lines
                if (caller.SeesOnlyOwn) query = query.Where(r => r.SellerId == caller.UserId);
                else if (seller.HasValue) query = query.Where(r => r.SellerId == seller.Value);

                if (from.HasValue) query = query.Where(r => r.RegisteredAt >= from.Value);
                if (to.HasValue) query = query.Where(r => r.RegisteredAt <= to.Value);
                if (productId.HasValue) query = query.Where(r => r.ProductId == productId.Value);
                if (leadId.HasValue) query = query.Where(r => r.LeadId == leadId.Value);

                var term = search?.Trim();
                if (!string.IsNullOrEmpty(term))
                {
                    // Phone ignores formatting: "01675827778" finds "+880 1675-827778" (both reduce to "1675827778").
                    var phoneKey = PhoneNumberHelper.ToContainsKey(term) ?? "";
                    query = query.Where(r =>
                        (r.Product!.PropertyId != null && r.Product.PropertyId.Contains(term)) ||
                        r.Lead!.ClientInformation!.FullName.Contains(term) ||
                        r.Lead.ClientInformation.Phone.Contains(term) ||
                        (phoneKey != "" && r.Lead.ClientInformation.Phone != null &&
                         r.Lead.ClientInformation.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey)));
                }

                var rows = await query
                    .OrderByDescending(r => r.RegisteredAt).ThenByDescending(r => r.Id)
                    .Select(r => new
                    {
                        id = r.Id,
                        leadId = r.LeadId,
                        clientName = r.Lead!.ClientInformation!.FullName,
                        clientPhone = r.Lead.ClientInformation.Phone,
                        productId = r.ProductId,
                        propertyCode = r.Product!.PropertyId,
                        houseNo = r.Product.HouseNo,
                        road = r.Product.Road,
                        areaName = r.Product.Area != null ? r.Product.Area.Name : null,
                        zoneName = r.Product.Zone != null ? r.Product.Zone.Name : null,
                        sellerId = r.SellerId,
                        registrationAmount = r.RegistrationAmount,
                        commissionAmount = r.CommissionAmount,
                        registeredAt = r.RegisteredAt,
                        remarks = r.Remarks
                    })
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = rows,
                    totals = new { count = rows.Count, registrationAmount = rows.Sum(x => x.registrationAmount), commissionAmount = rows.Sum(x => x.commissionAmount) }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// For a lead whose Registration step was saved before registration details existed: records the product, amounts and date now,
        /// attached to the lead's Registration activity, and marks the product SoldOut. One record per Registration activity.
        /// </summary>
        [HttpPut("")]
        public async Task<IActionResult> Create([FromBody] LeadRegistrationCreateRequest request)
        {
            try
            {
                var caller = await GetCallerAsync();
                if (caller == null) return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (request.RegistrationAmount <= 0)
                    return Ok(new { success = false, message = "Enter the registration amount (more than 0)." });
                if (request.CommissionAmount < 0)
                    return Ok(new { success = false, message = "Commission amount cannot be negative." });
                if (!await _context.ProductBasicInfo.AnyAsync(p => p.Id == request.ProductId))
                    return Ok(new { success = false, message = "The chosen product no longer exists." });

                var activity = await _context.LeadActivities
                    .Where(a => a.LeadId == request.LeadId && a.Status == LeadActivityStatus.Registration)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .FirstOrDefaultAsync();
                if (activity == null)
                    return Ok(new { success = false, message = "This lead has not reached the Registration step." });

                if (caller.SeesOnlyOwn && activity.CreatedBy != caller.UserId)
                    return StatusCode(403, new { success = false, message = "You can add details only to your own registrations." });

                if (await _context.LeadRegistrations.AnyAsync(r => r.LeadActivityId == activity.Id))
                    return Ok(new { success = false, message = "Registration details already exist for this lead. Edit them instead." });

                await using var tx = await _context.Database.BeginTransactionAsync();

                _context.LeadRegistrations.Add(new LeadRegistration
                {
                    LeadId = request.LeadId,
                    LeadActivityId = activity.Id,
                    ProductId = request.ProductId,
                    SellerId = activity.CreatedBy,
                    RegistrationAmount = request.RegistrationAmount,
                    CommissionAmount = request.CommissionAmount,
                    RegisteredAt = request.RegisteredAt ?? activity.ActivityAt ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Remarks = request.Remarks ?? activity.Remarks
                });
                activity.ProductIds = new[] { request.ProductId };
                await RegistrationProductStatus.MarkSoldOutAsync(_context, request.ProductId, $"Registered for lead #{request.LeadId}");

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>Change the registered product, the amounts, the date or the note. Moving to another product frees the old one.</summary>
        [HttpPatch("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] LeadRegistrationUpdateRequest request)
        {
            try
            {
                var caller = await GetCallerAsync();
                if (caller == null) return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (request.RegistrationAmount <= 0)
                    return Ok(new { success = false, message = "Enter the registration amount (more than 0)." });
                if (request.CommissionAmount < 0)
                    return Ok(new { success = false, message = "Commission amount cannot be negative." });
                if (!await _context.ProductBasicInfo.AnyAsync(p => p.Id == request.ProductId))
                    return Ok(new { success = false, message = "The chosen product no longer exists." });

                var registration = await _context.LeadRegistrations.FirstOrDefaultAsync(r => r.Id == id);
                if (registration == null) return NotFound(new { success = false, message = "Registration not found." });
                if (caller.SeesOnlyOwn && registration.SellerId != caller.UserId)
                    return StatusCode(403, new { success = false, message = "You can edit only your own registrations." });

                await using var tx = await _context.Database.BeginTransactionAsync();

                var oldProductId = registration.ProductId;
                if (request.ProductId != oldProductId)
                {
                    await RegistrationProductStatus.ReleaseAsync(_context, oldProductId, registration.Id, $"Registration of lead #{registration.LeadId} moved to another product");
                    await RegistrationProductStatus.MarkSoldOutAsync(_context, request.ProductId, $"Registered for lead #{registration.LeadId}");
                    registration.ProductId = request.ProductId;

                    var activity = await _context.LeadActivities.FirstOrDefaultAsync(a => a.Id == registration.LeadActivityId);
                    if (activity != null) activity.ProductIds = new[] { request.ProductId };
                }

                registration.RegistrationAmount = request.RegistrationAmount;
                registration.CommissionAmount = request.CommissionAmount;
                if (request.RegisteredAt.HasValue) registration.RegisteredAt = request.RegisteredAt.Value;
                registration.Remarks = request.Remarks;

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
