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
    // Singleton content block (one row, no list/delete) — mirrors the legacy "Apply Loan Instruction" page.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("loan_management")] // website screen; flag from HTTP method
    public class LoanInstructionController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<LoanInstruction> _repository;

        public LoanInstructionController(IMapper mapper, IRepository<LoanInstruction> repository)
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
        public async Task<IActionResult> Save([FromBody] LoanInstructionRequest request)
        {
            try
            {
                var items = await _repository.GetAsync();
                var existing = items.FirstOrDefault();

                if (existing == null)
                {
                    var entity = _mapper.Map<LoanInstruction>(request);
                    var createResult = await _repository.AddAsync(entity);
                    return Ok(new { success = true, data = createResult });
                }

                existing.TitleEn = request.TitleEn;
                existing.TitleBn = request.TitleBn;
                existing.DescriptionEn = request.DescriptionEn;
                existing.DescriptionBn = request.DescriptionBn;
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
