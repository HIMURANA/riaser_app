using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Repository;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json.Serialization;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    /// <summary>
    /// Token details of a lead (product, token amount, date, note), which live on the lead's latest Token activity.
    /// Lets a seller fix or complete them later, including for leads that reached Token before product and amount were required.
    /// Sales advisors may change only tokens they recorded themselves.
    /// </summary>
    [Route("api/lead-token")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class LeadTokenController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IUserRepository _userRoleRepository;

        public LeadTokenController(AppDbContext context, IUserRepository userRoleRepository)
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

            var role = (await _userRoleRepository.GetUserRolesByIdAsync(userRoleId))?.Role;
            if (role == null || !await this.HasPermissionAsync(AccessKeys.LeadAccess, EPermissionType.Read)) return null;

            return new Caller(userId, await this.InPoolAsync(AccessKeys.PoolSalesAdvisor));
        }

        private Task<LeadActivity?> LatestTokenAsync(int leadId, bool track) =>
            (track ? _context.LeadActivities : _context.LeadActivities.AsNoTracking())
                .Where(a => a.LeadId == leadId && a.Status == LeadActivityStatus.Token)
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .FirstOrDefaultAsync();

        /// <summary>The lead's current token details; data is null when the lead has no Token step.</summary>
        [HttpGet("{leadId:int}")]
        public async Task<IActionResult> Get(int leadId)
        {
            try
            {
                var caller = await GetCallerAsync();
                if (caller == null) return Unauthorized(new { success = false, message = "Unauthorized User" });

                var a = await LatestTokenAsync(leadId, false);
                if (a == null) return Ok(new { success = true, data = (object?)null });

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        leadId = a.LeadId,
                        productId = a.ProductIds is { Length: > 0 } ? a.ProductIds[0] : (int?)null,
                        tokenAmount = a.TokenAmount,
                        activityAt = a.ActivityAt ?? a.CreatedAt,
                        remarks = a.Remarks
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        /// <summary>Set the token's product, amount, date and note.</summary>
        [HttpPatch("{leadId:int}")]
        public async Task<IActionResult> Update(int leadId, [FromBody] LeadTokenUpdateRequest request)
        {
            try
            {
                var caller = await GetCallerAsync();
                if (caller == null) return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (request.TokenAmount <= 0)
                    return Ok(new { success = false, message = "Enter the token amount (more than 0)." });
                if (!await _context.ProductBasicInfo.AnyAsync(p => p.Id == request.ProductId))
                    return Ok(new { success = false, message = "The chosen product no longer exists." });

                var activity = await LatestTokenAsync(leadId, true);
                if (activity == null)
                    return Ok(new { success = false, message = "This lead has not reached the Token step." });
                if (caller.SeesOnlyOwn && activity.CreatedBy != caller.UserId)
                    return StatusCode(403, new { success = false, message = "You can change only tokens you recorded." });

                activity.ProductIds = new[] { request.ProductId };
                activity.TokenAmount = request.TokenAmount;
                if (request.ActivityAt.HasValue) activity.ActivityAt = request.ActivityAt.Value;
                activity.Remarks = request.Remarks;

                await _context.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }

    public class LeadTokenUpdateRequest
    {
        [JsonPropertyName("product_id")]
        public int ProductId { get; set; }

        [JsonPropertyName("token_amount")]
        public long TokenAmount { get; set; }

        [JsonPropertyName("activity_at")]
        public long? ActivityAt { get; set; }

        [MaxLength(1000)]
        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }
    }
}
