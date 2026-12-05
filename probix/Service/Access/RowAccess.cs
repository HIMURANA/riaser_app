using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;

namespace ProBix.Service.Access
{
    /// <summary>
    /// Row-level visibility of one user role for one feature, read from menu_permission (data scope of <c>scopeKey</c>)
    /// plus, optionally, membership of a user pool that decides what "own" means for that feature (e.g. a sales advisor's
    /// own leads are the leads assigned to them; anyone else's own leads are the leads they entered).
    /// Works with any AppDbContext, so repositories and singleton services can use it as well as controllers.
    /// </summary>
    public sealed class RowAccess
    {
        public EDataScope Scope { get; private init; }
        public int UserId { get; private init; }
        public int? BranchId { get; private init; }
        /// The role holds the pool key passed to <see cref="ForAsync"/> (false when no pool was asked for).
        public bool InPool { get; private init; }
        /// Business lines (Sell / Rent / Land) the role may see, from the purpose_* keys. Null = all (super users).
        public IReadOnlyCollection<PurposeType>? Purposes { get; private init; }

        public bool AllowsPurpose(PurposeType purpose) => Purposes == null || Purposes.Contains(purpose);

        public bool IsOwn => Scope == EDataScope.Own;
        public bool IsBranch => Scope == EDataScope.Branch;

        public static RowAccess All(int userId) => new() { Scope = EDataScope.All, UserId = userId };

        /// Business lines a role may see (null = every line, for super users), from its purpose_* keys.
        public static async Task<IReadOnlyCollection<PurposeType>?> PurposesAsync(AppDbContext db, int roleId, bool isSuper, CancellationToken ct = default)
        {
            if (isSuper) return null;
            var keys = AccessKeys.PurposeKeys.Keys.ToArray();
            var held = await db.MenuPermissions.AsNoTracking()
                .Where(p => p.RoleId == roleId && p.IsRead && keys.Contains(p.Menu!.ContentKey!))
                .Select(p => p.Menu!.ContentKey!)
                .ToListAsync(ct);
            return AccessKeys.PurposeKeys.Where(kv => held.Contains(kv.Key, StringComparer.OrdinalIgnoreCase)).Select(kv => kv.Value).ToList();
        }

        /// Business lines of the caller's selected role (null = all).
        public static async Task<IReadOnlyCollection<PurposeType>?> PurposesAsync(AppDbContext db, UserRole userRole, CancellationToken ct = default)
        {
            var isSuper = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userRole.UserId && u.IsSuper == true, ct);
            return await PurposesAsync(db, userRole.RoleId, isSuper, ct);
        }

        /// Leads of the business lines this role may see (by the purpose of the lead's requirement).
        public IQueryable<Lead> ApplyPurposeToLeads(IQueryable<Lead> query)
        {
            if (Purposes == null) return query;
            var allowed = Purposes.ToList();
            return query.Where(l => allowed.Contains(l.ClientRequirment!.Purpose));
        }

        /// Products of the business lines this role may see.
        public IQueryable<ProductBasicInfo> ApplyPurposeToProducts(IQueryable<ProductBasicInfo> query)
        {
            if (Purposes == null) return query;
            var allowed = Purposes.ToList();
            return query.Where(p => allowed.Contains(p.Purpose));
        }

        public static async Task<RowAccess> ForAsync(AppDbContext db, UserRole userRole, string scopeKey, string? poolKey = null, CancellationToken ct = default)
        {
            var isSuper = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userRole.UserId && u.IsSuper == true, ct);

            var keys = poolKey == null ? new[] { scopeKey } : new[] { scopeKey, poolKey };
            var rows = await db.MenuPermissions.AsNoTracking()
                .Where(p => p.RoleId == userRole.RoleId && keys.Contains(p.Menu!.ContentKey!))
                .Select(p => new { Key = p.Menu!.ContentKey!, p.IsRead, p.DataScope })
                .ToListAsync(ct);

            var scopeRow = rows.FirstOrDefault(r => string.Equals(r.Key, scopeKey, StringComparison.OrdinalIgnoreCase));
            return new RowAccess
            {
                // No row = the feature was never restricted for this role: everything (as before scopes existed).
                Scope = isSuper ? EDataScope.All : scopeRow?.DataScope ?? EDataScope.All,
                UserId = userRole.UserId,
                BranchId = userRole.BranchId,
                InPool = poolKey != null && rows.Any(r => r.IsRead && string.Equals(r.Key, poolKey, StringComparison.OrdinalIgnoreCase)),
                Purposes = await PurposesAsync(db, userRole.RoleId, isSuper, ct)
            };
        }

        /// Products visible under this access (manage_product scope with the pool_data_collector pool): own = collected by me
        /// (data collectors) or where I am the product person (everyone else); branch = products of my branch.
        /// The role's business lines are applied as well.
        public IQueryable<ProductBasicInfo> ApplyToProducts(IQueryable<ProductBasicInfo> query) => ApplyPurposeToProducts(Scope switch
        {
            EDataScope.Own => InPool ? query.Where(p => p.DcId == UserId) : query.Where(p => p.ProductPersonId == UserId),
            EDataScope.Branch => query.Where(p => p.BranchId == BranchId),
            _ => query
        });

        /// Ids of the roles that hold <paramref name="key"/> with read: a user pool ("who is a sales advisor") or a permission.
        /// For use inside other EF queries, e.g. <c>where RowAccess.RolesWith(db, key).Contains(ur.RoleId)</c>.
        public static IQueryable<int> RolesWith(AppDbContext db, string key) =>
            db.MenuPermissions.Where(p => p.IsRead && p.Menu!.ContentKey == key).Select(p => p.RoleId);

        /// Users holding any role in the caller's branch (only meaningful when <see cref="IsBranch"/>).
        public IQueryable<int> BranchUsers(AppDbContext db) =>
            db.UserRoles.Where(ur => ur.BranchId == BranchId).Select(ur => ur.UserId);
    }
}
