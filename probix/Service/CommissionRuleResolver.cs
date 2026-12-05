using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Commission;
using ProBix.Entity.Product;

namespace ProBix.Service
{
    /// Resolves the applicable commission rule for a participant on a sale.
    /// Priority (most specific wins): Individual override -> Role+Department -> Role-only -> Department-only.
    /// Within each of those scope tiers, an exact Purpose match wins over a Purpose == null (wildcard) row
    /// at that same tier before falling through to the next tier.
    public class CommissionRuleResolver
    {
        private readonly AppDbContext _db;

        public CommissionRuleResolver(AppDbContext db)
        {
            _db = db;
        }

        public async Task<CommissionRule?> ResolveAsync(ECommissionParticipantType participantType, int userId, PurposeType? purpose)
        {
            var individual = await ResolveByPurposeAsync(_db.CommissionRules
                .Where(r => r.IsActive && r.ParticipantType == participantType && r.UserId == userId), purpose);
            if (individual != null) return individual;

            var userRole = await _db.UserRoles
                .Include(ur => ur.Role)
                .Where(ur => ur.UserId == userId)
                .OrderByDescending(ur => ur.Id)
                .FirstOrDefaultAsync();

            var roleId = userRole?.RoleId;
            var departmentId = userRole?.Role?.DepartmentId;

            if (roleId.HasValue && departmentId.HasValue)
            {
                var roleAndDept = await ResolveByPurposeAsync(_db.CommissionRules.Where(r =>
                    r.IsActive && r.ParticipantType == participantType && r.UserId == null &&
                    r.RoleId == roleId.Value && r.DepartmentId == departmentId.Value), purpose);
                if (roleAndDept != null) return roleAndDept;
            }

            if (roleId.HasValue)
            {
                var roleOnly = await ResolveByPurposeAsync(_db.CommissionRules.Where(r =>
                    r.IsActive && r.ParticipantType == participantType && r.UserId == null &&
                    r.RoleId == roleId.Value && r.DepartmentId == null), purpose);
                if (roleOnly != null) return roleOnly;
            }

            if (departmentId.HasValue)
            {
                var deptOnly = await ResolveByPurposeAsync(_db.CommissionRules.Where(r =>
                    r.IsActive && r.ParticipantType == participantType && r.UserId == null &&
                    r.DepartmentId == departmentId.Value && r.RoleId == null), purpose);
                if (deptOnly != null) return deptOnly;
            }

            return null;
        }

        private static async Task<CommissionRule?> ResolveByPurposeAsync(IQueryable<CommissionRule> scopeQuery, PurposeType? purpose)
        {
            if (purpose.HasValue)
            {
                var exact = await scopeQuery.FirstOrDefaultAsync(r => r.Purpose == purpose.Value);
                if (exact != null) return exact;
            }

            return await scopeQuery.FirstOrDefaultAsync(r => r.Purpose == null);
        }
    }
}
