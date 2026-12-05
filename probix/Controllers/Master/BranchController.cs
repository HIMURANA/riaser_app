using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Master;
using ProBix.Model.Master;
using ProBix.Repository;
using ProBix.Service;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    [SelfService("lookup list for pickers; add / edit / delete need the master data permission on each action")]
    public class BranchController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<Branch> _branchRepository;
        private readonly MasterDataCacheService _cacheService;

        public BranchController(IMapper mapper, IRepository<Branch> branchRepository, MasterDataCacheService cacheService)
        {
            _mapper = mapper;
            _branchRepository = branchRepository;
            _cacheService = cacheService;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetBranches()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var branches = await _branchRepository.GetAsync();

                if (branches == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Branches Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = branches
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Write)]
        //[Authorize]
        public async Task<IActionResult> AddBranch([FromBody] BranchRequest branchRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var branch = _mapper.Map<Branch>(branchRequest);

                var createResult = await _branchRepository.AddAsync(branch);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Branch Add failed!"
                    });

                // Refresh cache after CRUD
                await _cacheService.RefreshCacheAsync();

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Write)]
        //[Authorize]
        public async Task<IActionResult> UpdateBranch([FromBody] BranchUpdateRequest branchUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var existingEntity = await _branchRepository.FindOneAsync(b => b.Id.Equals(branchUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _branchRepository.UpdatePartialAsync(existingEntity, branchUpdateRequest);

                // Refresh cache after CRUD
                await _cacheService.RefreshCacheAsync();

                return Ok(new
                {
                    success = true,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id}")]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Delete)]
        //[Authorize]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var branch = await _branchRepository.FindOneAsync(p => p.Id.Equals(id));

                if (branch == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _branchRepository.DeleteAsync(branch);

                // Refresh cache after CRUD
                await _cacheService.RefreshCacheAsync();

                return Ok(new
                {
                    success = true,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
