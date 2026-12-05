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
    [RequirePermission("faq")] // website screen; flag from HTTP method
    public class FaqController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<Faq> _faqRepository;

        public FaqController(IMapper mapper, IRepository<Faq> faqRepository)
        {
            _mapper = mapper;
            _faqRepository = faqRepository;
        }

        [HttpGet()]
        public async Task<IActionResult> GetFaqs()
        {
            try
            {
                var faqs = await _faqRepository.GetAsync();

                if (faqs == null)
                    return Ok(new { success = false, message = "Faq Get failed!" });

                return Ok(new { success = true, data = faqs.OrderBy(x => x.SerialNo) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> AddFaq([FromBody] FaqRequest faqRequest)
        {
            try
            {
                var faq = _mapper.Map<Faq>(faqRequest);

                var createResult = await _faqRepository.AddAsync(faq);

                if (createResult == null)
                    return Ok(new { success = false, message = "Faq Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> UpdateFaq([FromBody] FaqUpdateRequest faqUpdateRequest)
        {
            try
            {
                var existingEntity = await _faqRepository.FindOneAsync(p => p.Id.Equals(faqUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _faqRepository.UpdatePartialAsync(existingEntity, faqUpdateRequest);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFaq(int id)
        {
            try
            {
                var existingEntity = await _faqRepository.FindOneAsync(p => p.Id.Equals(id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _faqRepository.DeleteAsync(existingEntity);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
