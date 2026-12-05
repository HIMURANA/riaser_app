using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Service.Access;

namespace ProBix.Service.Media
{
    /// Finds the people who play a role in the media workflow from menu permissions — the same rows
    /// admins edit in Role Permission — so replacing Tanvir (or any designer) needs no code change.
    /// The menu-permission counterpart of NotificationService.NotifyHrAsync.
    public interface IMediaActorResolver
    {
        /// Active users holding Write on <paramref name="contentKey"/> through any of their roles.
        /// Falls back to super users when nobody holds it, so a hand-off never silently goes nowhere.
        Task<List<int>> GetWritersAsync(string contentKey);

        Task<bool> IsWriterAsync(int userId, string contentKey);

        /// Same as GetWritersAsync but without the super-user fallback: empty when nobody holds the key (for auto-assignment, which must not guess).
        Task<List<int>> GetHoldersAsync(string contentKey);

        /// Active, non-super users who hold a role of the Marketing department: the only people media work is given to.
        Task<List<int>> GetMarketingMembersAsync();
    }

    public class MediaActorResolver : IMediaActorResolver
    {
        private readonly AppDbContext _db;

        public MediaActorResolver(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<int>> GetWritersAsync(string contentKey)
        {
            var writers = await WritersQuery(contentKey).ToListAsync();
            if (writers.Count > 0) return writers;

            return await _db.Users
                .Where(u => u.IsSuper == true && u.IsActive != false)
                .Select(u => u.Id)
                .ToListAsync();
        }

        public Task<List<int>> GetHoldersAsync(string contentKey) => WritersQuery(contentKey).ToListAsync();

        public Task<List<int>> GetMarketingMembersAsync() =>
            _db.UserRoles.AsNoTracking()
                .Where(r => RowAccess.RolesWith(_db, AccessKeys.PoolMarketing).Contains(r.RoleId) && r.User!.IsActive != false && r.User.IsSuper != true)
                .Select(r => r.UserId).Distinct().ToListAsync();

        public Task<bool> IsWriterAsync(int userId, string contentKey) =>
            WritersQuery(contentKey).AnyAsync(id => id == userId);

        private IQueryable<int> WritersQuery(string contentKey) =>
            (from ur in _db.UserRoles
             join p in _db.MenuPermissions on ur.RoleId equals p.RoleId
             where p.Menu!.ContentKey == contentKey && p.IsWrite
                   && ur.User != null && ur.User.IsActive != false && ur.User.IsSuper != true
             select ur.UserId).Distinct();
    }
}
