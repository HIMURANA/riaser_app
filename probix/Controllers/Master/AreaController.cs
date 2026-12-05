using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity;
using ProBix.Entity.Master;
using ProBix.Model;
using ProBix.Model.Master;
using ProBix.Repository;
using System.Security.Claims;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    [SelfService("lookup list for pickers; add / edit / delete need the master data permission on each action")]
    public class AreaController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<Area> _areaRepository;
        private readonly AppDbContext _context;
        private readonly MasterDataCacheService _cacheService;

        public AreaController(IMapper mapper, IRepository<Area> areaRepository, AppDbContext context, MasterDataCacheService cacheService)
        {
            _mapper = mapper;
            _areaRepository = areaRepository;
            _context = context;
            _cacheService = cacheService;
        }

        /// <summary>Returns an error message when the city is missing or another area in the same city already has this name; otherwise null.</summary>
        private async Task<string?> ValidateNameAndCityAsync(string name, int cityId, int? ignoreId)
        {
            if (!await _context.Cities.AnyAsync(c => c.Id == cityId)) return "The selected city does not exist.";
            var exists = await _context.Areas.AnyAsync(a => a.CityId == cityId && a.Name.ToLower() == name.ToLower() && (ignoreId == null || a.Id != ignoreId));
            return exists ? $"An area named \"{name}\" already exists in this city." : null;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetAreas()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var areas = await _areaRepository.GetAsync();

                if (areas == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Area Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = areas
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Write)]
        [Authorize]
        public async Task<IActionResult> AddArea([FromBody] AreaRequest areaRequest)
        {
            try
            {
                areaRequest.Name = areaRequest.Name.Trim();
                areaRequest.NameBn = areaRequest.NameBn.Trim();
                if (areaRequest.Name.Length == 0 || areaRequest.NameBn.Length == 0)
                    return Ok(new { success = false, message = "Name and Name (BN) are required." });

                var invalid = await ValidateNameAndCityAsync(areaRequest.Name, areaRequest.CityId, null);
                if (invalid != null) return Ok(new { success = false, message = invalid });

                var area = _mapper.Map<Area>(areaRequest);
                area.ContentKey = $"{area.CityId}_{area.Name}";

                var createResult = await _areaRepository.AddAsync(area);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Area Add failed!"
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
        [Authorize]
        public async Task<IActionResult> UpdateArea([FromBody] AreaUpdateRequest areaUpdateRequest)
        {
            try
            {
                var existingEntity = await _areaRepository.FindOneAsync(p => p.Id.Equals(areaUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                areaUpdateRequest.Name = areaUpdateRequest.Name?.Trim();
                areaUpdateRequest.NameBn = areaUpdateRequest.NameBn?.Trim();
                if (areaUpdateRequest.Name?.Length == 0 || areaUpdateRequest.NameBn?.Length == 0)
                    return Ok(new { success = false, message = "Name and Name (BN) cannot be empty." });

                // The content key is a stable identifier, so it is kept when the area is renamed.
                var invalid = await ValidateNameAndCityAsync(areaUpdateRequest.Name ?? existingEntity.Name, areaUpdateRequest.CityId ?? existingEntity.CityId, existingEntity.Id);
                if (invalid != null) return Ok(new { success = false, message = invalid });

                // Properties and lead requirements store the city and the area separately: moving a used area to another city would leave them inconsistent.
                var newCityId = areaUpdateRequest.CityId ?? existingEntity.CityId;
                if (newCityId != existingEntity.CityId
                    && (await _context.ProductBasicInfo.AnyAsync(p => p.AreaId == existingEntity.Id) || await _context.ClientRequirments.AnyAsync(r => r.AreaId == existingEntity.Id)))
                    return Ok(new { success = false, message = $"\"{existingEntity.Name}\" is used by properties or leads, so it cannot be moved to another city." });

                await _areaRepository.UpdatePartialAsync(existingEntity, areaUpdateRequest);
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
        [Authorize]
        public async Task<IActionResult> DeleteArea(int id)
        {
            try
            {
                var expense = await _areaRepository.FindOneAsync(p => p.Id.Equals(id));

                if (expense == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                // Zones, properties, lead requirements, submissions, area guides and ad campaigns point at the area by id: never leave them orphaned.
                var inUse = new List<string>();
                var zones = await _context.Zones.CountAsync(z => z.AreaId == id);
                if (zones > 0) inUse.Add($"{zones} zone(s)");
                var products = await _context.ProductBasicInfo.CountAsync(p => p.AreaId == id);
                if (products > 0) inUse.Add($"{products} propert(ies)");
                var requirements = await _context.ClientRequirments.CountAsync(r => r.AreaId == id);
                if (requirements > 0) inUse.Add($"{requirements} lead requirement(s)");
                var submissions = await _context.PropertySubmissions.CountAsync(s => s.AreaId == id);
                if (submissions > 0) inUse.Add($"{submissions} property submission(s)");
                var guides = await _context.AreaGuideDetails.CountAsync(g => g.AreaId == id) + await _context.AreaGuideLists.CountAsync(g => g.ListingAreaId == id);
                if (guides > 0) inUse.Add($"{guides} area guide(s)");
                var campaigns = await _context.AdCampaigns.CountAsync(c => c.QueryAreaId == id);
                if (campaigns > 0) inUse.Add($"{campaigns} ad campaign(s)");
                if (inUse.Count > 0)
                    return Ok(new { success = false, message = $"\"{expense.Name}\" cannot be deleted because it is used by {string.Join(", ", inUse)}. Move or remove those first." });

                await _areaRepository.DeleteAsync(expense);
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
