using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Website;
using ProBix.Repository;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    // Public-submission inbox: read/delete only, no create/update from the admin side.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("form_submissions")] // website screen; flag from HTTP method
    public class RequestPropertyFormController : ControllerBase
    {
        private readonly IRepository<RequestPropertyForm> _repository;

        public RequestPropertyFormController(IRepository<RequestPropertyForm> repository)
        {
            _repository = repository;
        }

        [HttpGet()]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var items = await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Request Property Form Get failed!" });

                return Ok(new { success = true, data = items.OrderByDescending(x => x.Id) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var existingEntity = await _repository.FindOneAsync(p => p.Id.Equals(id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _repository.DeleteAsync(existingEntity);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
