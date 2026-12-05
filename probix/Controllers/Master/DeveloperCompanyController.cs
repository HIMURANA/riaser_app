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
    public class DeveloperCompanyController : ControllerBase
    {


        private readonly IMapper _mapper;
        private readonly IRepository<DeveloperCompany> _developerCompanyRepository;
        private readonly MasterDataCacheService _cacheService;

        public DeveloperCompanyController(
            IMapper mapper,
            IRepository<DeveloperCompany> developerCompanyRepository,
            MasterDataCacheService cacheService)
        {
            _mapper = mapper;
            _developerCompanyRepository = developerCompanyRepository;
            _cacheService = cacheService;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetDeveloperCompanies()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var developerCompanies = await _developerCompanyRepository.GetAsync();

                if (developerCompanies == null)
                    return Ok(new
                    {
                        success = false,
                        message = "DeveloperCompany Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = developerCompanies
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
        public async Task<IActionResult> AddDeveloperCompany([FromBody] DeveloperCompanyRequest developerCompanyRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var developerCompany = _mapper.Map<DeveloperCompany>(developerCompanyRequest);

                var createResult = await _developerCompanyRepository.AddAsync(developerCompany);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "DeveloperCompany Add failed!"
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
        public async Task<IActionResult> UpdateDeveloperCompany([FromBody] DeveloperCompanyUpdateRequest developerCompanyUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var existingEntity = await _developerCompanyRepository.FindOneAsync(b => b.Id.Equals(developerCompanyUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _developerCompanyRepository.UpdatePartialAsync(existingEntity, developerCompanyUpdateRequest);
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
        public async Task<IActionResult> DeleteDeveloperCompany(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var Developercompany = await _developerCompanyRepository.FindOneAsync(p => p.Id.Equals(id));

                if (Developercompany == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _developerCompanyRepository.DeleteAsync(Developercompany);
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
