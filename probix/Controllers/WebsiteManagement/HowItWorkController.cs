using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Website;
using ProBix.Model.Website;
using ProBix.Repository;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("site_sections")] // website screen; flag from HTTP method
    public class HowItWorkController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<HowItWork> _howItWorkRepository;

        public HowItWorkController(IMapper mapper, IRepository<HowItWork> howItWorkRepository)
        {
            _mapper = mapper;
            _howItWorkRepository = howItWorkRepository;
        }

        [HttpGet()]
        public async Task<IActionResult> GetHowItWorks()
        {
            try
            {
                var items = await _howItWorkRepository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "How It Works Get failed!" });

                return Ok(new { success = true, data = items.OrderBy(x => x.SerialNo) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> AddHowItWork([FromBody] HowItWorkRequest request)
        {
            try
            {
                var entity = _mapper.Map<HowItWork>(request);

                var createResult = await _howItWorkRepository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "How It Works Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> UpdateHowItWork([FromBody] HowItWorkUpdateRequest request)
        {
            try
            {
                var existingEntity = await _howItWorkRepository.FindOneAsync(p => p.Id.Equals(request.Id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _howItWorkRepository.UpdatePartialAsync(existingEntity, request);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHowItWork(int id)
        {
            try
            {
                var existingEntity = await _howItWorkRepository.FindOneAsync(p => p.Id.Equals(id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _howItWorkRepository.DeleteAsync(existingEntity);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
