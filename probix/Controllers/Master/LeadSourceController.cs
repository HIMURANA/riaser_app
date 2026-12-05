using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Master;
using ProBix.Model.Master;
using ProBix.Repository;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    [SelfService("lookup list for pickers; add / edit / delete need the master data permission on each action")]
    public class LeadSourceController : ControllerBase

    {
        private readonly IMapper _mapper;
        private readonly IRepository<LeadSource> _leadSourceRepository;
        private readonly MasterDataCacheService _cacheService;

        public LeadSourceController(IMapper mapper, IRepository<LeadSource> leadSourceRepository, MasterDataCacheService cacheService)
        {
            _mapper = mapper;
            _leadSourceRepository = leadSourceRepository;
            _cacheService = cacheService;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetLeadSources()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var leadSources = await _leadSourceRepository.GetAsync();

                if (leadSources == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Lead Source Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = leadSources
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
        public async Task<IActionResult> AddLeadSource([FromBody] LeadSourceRequest leadSourceRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var leadSource = _mapper.Map<LeadSource>(leadSourceRequest);

                var createResult = await _leadSourceRepository.AddAsync(leadSource);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Lead Source Add failed!"
                    });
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
        public async Task<IActionResult> UpdateLeadSource([FromBody] LeadSourceUpdateRequest leadSourceUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var existingEntity = await _leadSourceRepository.FindOneAsync(b => b.Id.Equals(leadSourceUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _leadSourceRepository.UpdatePartialAsync(existingEntity, leadSourceUpdateRequest);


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
        public async Task<IActionResult> DeleteLeadSource(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var leadSource = await _leadSourceRepository.FindOneAsync(p => p.Id.Equals(id));

                if (leadSource == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _leadSourceRepository.DeleteAsync(leadSource);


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
