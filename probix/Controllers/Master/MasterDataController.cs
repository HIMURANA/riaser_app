using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Security.Claims;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    public class MasterDataController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IUserRepository _userRoleRepository;
        private readonly MasterDataCacheService _cacheService;

        public MasterDataController(
            IMapper mapper,
            IUserRepository userRoleRepository,
            MasterDataCacheService cacheService
            )
        {
            _mapper = mapper;
            _userRoleRepository = userRoleRepository;
            _cacheService = cacheService;
        }

        [HttpGet("init")]
        [SelfService("lookup data and the caller's own (scoped) dashboard counts")]
        public async Task<IActionResult> GetInit()
        {
            try
            {
                var data = await _cacheService.GetMasterDataAsync();
                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("dashboard")]
        [Authorize]
        [SelfService("lookup data and the caller's own (scoped) dashboard counts")]
        public async Task<IActionResult> GetDashboardData()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                //if (userRole?.Role?.DepartmentId != 2 && (userRole.Role.DepartmentId != 2 && userRole.Role.AccessLevel < 2))
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}
                var data = await _cacheService.GetDashboardDataAsync(userRole);
                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}

