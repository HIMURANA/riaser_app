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
    public class DepartmentController : ControllerBase
    {

        private readonly IMapper _mapper;
        private readonly IRepository<Department> _departmentRepository;

        public DepartmentController(IMapper mapper, IRepository<Department> departmentRepository)
        {
            _mapper = mapper;
            _departmentRepository = departmentRepository;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetDepartmentes()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var departmentes = await _departmentRepository.GetAsync();

                if (departmentes == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Departmentes Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = departmentes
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
        public async Task<IActionResult> AddDepartment([FromBody] DepartmentRequest departmentRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var department = _mapper.Map<Department>(departmentRequest);

                var createResult = await _departmentRepository.AddAsync(department);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Department Add failed!"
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
        public async Task<IActionResult> UpdateDepartment([FromBody] DepartmentUpdateRequest departmentUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var existingEntity = await _departmentRepository.FindOneAsync(b => b.Id.Equals(departmentUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _departmentRepository.UpdatePartialAsync(existingEntity, departmentUpdateRequest);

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
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var Department = await _departmentRepository.FindOneAsync(p => p.Id.Equals(id));

                if (Department == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _departmentRepository.DeleteAsync(Department);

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
