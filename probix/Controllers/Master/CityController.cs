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
    public class CityController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<City> _cityRepository;

        public CityController(IMapper mapper, IRepository<City> cityRepository)
        {
            _mapper = mapper;
            _cityRepository = cityRepository;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetCityes()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var Cityes = await _cityRepository.GetAsync();

                if (Cityes == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Cityes Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = Cityes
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
        public async Task<IActionResult> AddCity([FromBody] CityRequest CityRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var City = _mapper.Map<City>(CityRequest);

                var createResult = await _cityRepository.AddAsync(City);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "City Add failed!"
                    });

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
        public async Task<IActionResult> UpdateCity([FromBody] CityUpdateRequest cityUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var existingEntity = await _cityRepository.FindOneAsync(b => b.Id.Equals(cityUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _cityRepository.UpdatePartialAsync(existingEntity, cityUpdateRequest);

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
        public async Task<IActionResult> DeleteCity(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var City = await _cityRepository.FindOneAsync(p => p.Id.Equals(id));

                if (City == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _cityRepository.DeleteAsync(City);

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
