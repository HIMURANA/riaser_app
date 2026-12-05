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
    // Singleton content block (one row, no list/delete).
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("privacy_policy")] // website screen; flag from HTTP method
    public class PrivacyPolicyController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<PrivacyPolicy> _repository;

        public PrivacyPolicyController(IMapper mapper, IRepository<PrivacyPolicy> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        [HttpGet()]
        public async Task<IActionResult> Get()
        {
            try
            {
                var items = await _repository.GetAsync();
                var existing = items.FirstOrDefault();

                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Save([FromBody] PrivacyPolicyRequest request)
        {
            try
            {
                var items = await _repository.GetAsync();
                var existing = items.FirstOrDefault();

                if (existing == null)
                {
                    var entity = _mapper.Map<PrivacyPolicy>(request);
                    var createResult = await _repository.AddAsync(entity);
                    return Ok(new { success = true, data = createResult });
                }

                _mapper.Map(request, existing);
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
