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
    // Singleton-per-interior content block. Legacy PHP looked this up via a global first() with no
    // interior_id scoping, which silently corrupted data once a second interior existed. Fixed here:
    // every lookup/upsert is scoped by interior_id.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("interior_management")] // website screen; flag from HTTP method
    public class JustCallAwayController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<JustCallAway> _repository;

        public JustCallAwayController(IMapper mapper, IRepository<JustCallAway> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        [HttpGet()]
        public async Task<IActionResult> Get([FromQuery] int interiorId)
        {
            try
            {
                var existing = await _repository.FindOneAsync(x => x.InteriorId == interiorId);

                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Save([FromBody] JustCallAwayRequest request)
        {
            try
            {
                var existing = await _repository.FindOneAsync(x => x.InteriorId == request.InteriorId);

                if (existing == null)
                {
                    var entity = _mapper.Map<JustCallAway>(request);
                    var createResult = await _repository.AddAsync(entity);
                    return Ok(new { success = true, data = createResult });
                }

                existing.TitleEn = request.TitleEn;
                existing.TitleBn = request.TitleBn;
                existing.DescriptionEn = request.DescriptionEn;
                existing.DescriptionBn = request.DescriptionBn;
                existing.PhoneNo = request.PhoneNo;
                existing.Image = request.Image;

                var updateResult = await _repository.UpdateAsync(existing);

                return Ok(new { success = true, data = updateResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
