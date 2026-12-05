using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using ProBix.Repository;
using System.Security.Claims;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    public class RoleController : ControllerBase
    {

        private readonly IMapper _mapper;
        private readonly IRepository<Role> _roleRepository;
        private readonly MasterDataCacheService _cacheService;

        public RoleController(IMapper mapper, IRepository<Role> roleRepository, MasterDataCacheService cacheService)
        {
            _mapper = mapper;
            _roleRepository = roleRepository;
            _cacheService = cacheService;
        }

        [HttpGet()]
        [Authorize]
        public async Task<IActionResult> GetRoles()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (userId == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var roles = await _roleRepository.GetAsync();

                if (roles == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Roles Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = roles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
