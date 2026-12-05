using ProBix.Entity.Auth;
using ProBix.Model.Auth;
using ProBix.Model.Master.Dto;

namespace ProBix.Repository
{
    public interface IUserRepository
    {
        Task<List<UserRoles>> GetAllUserRolesAsync();
        Task<List<MenuPermissionDto>> GetMenuByRoleAsync(int roleId);
        Task<UserRole?> GetUserRolesByIdAsync(string id);
        Task<UserRoles?> GetUserRolesByUserIdAsync(int userId);
    }
}
