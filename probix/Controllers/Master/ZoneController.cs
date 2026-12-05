using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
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
    public class ZoneController : ControllerBase
    {

        private readonly IMapper _mapper;
        private readonly IRepository<Zone> _zoneRepository;
        private readonly AppDbContext _context;
        private readonly MasterDataCacheService _cacheService;

        public ZoneController(IMapper mapper, IRepository<Zone> zoneRepository, AppDbContext context, MasterDataCacheService cacheService)
        {
            _mapper = mapper;
            _zoneRepository = zoneRepository;
            _context = context;
            _cacheService = cacheService;
        }

        /// <summary>Returns an error message when the area is missing or another zone in the same area already has this name; otherwise null.</summary>
        private async Task<string?> ValidateNameAndAreaAsync(string name, int areaId, int? ignoreId)
        {
            if (!await _context.Areas.AnyAsync(a => a.Id == areaId)) return "The selected area does not exist.";
            var exists = await _context.Zones.AnyAsync(z => z.AreaId == areaId && z.Name.ToLower() == name.ToLower() && (ignoreId == null || z.Id != ignoreId));
            return exists ? $"A zone named \"{name}\" already exists in this area." : null;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetZones()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var zones = await _zoneRepository.GetAsync();

                if (zones == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Branches Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = zones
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
        public async Task<IActionResult> AddZone([FromBody] ZoneRequest zoneRequest)
        {
            try
            {
                zoneRequest.Name = zoneRequest.Name.Trim();
                zoneRequest.NameBn = zoneRequest.NameBn.Trim();
                if (zoneRequest.Name.Length == 0 || zoneRequest.NameBn.Length == 0)
                    return Ok(new { success = false, message = "Name and Name (BN) are required." });

                var invalid = await ValidateNameAndAreaAsync(zoneRequest.Name, zoneRequest.AreaId, null);
                if (invalid != null) return Ok(new { success = false, message = invalid });

                var zone = _mapper.Map<Zone>(zoneRequest);

                var createResult = await _zoneRepository.AddAsync(zone);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Zone Add failed!"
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
        public async Task<IActionResult> UpdateZone([FromBody] ZoneUpdateRequest zoneUpdateRequest)
        {
            try
            {
                var existingEntity = await _zoneRepository.FindOneAsync(b => b.Id.Equals(zoneUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                zoneUpdateRequest.Name = zoneUpdateRequest.Name?.Trim();
                zoneUpdateRequest.NameBn = zoneUpdateRequest.NameBn?.Trim();
                if (zoneUpdateRequest.Name?.Length == 0 || zoneUpdateRequest.NameBn?.Length == 0)
                    return Ok(new { success = false, message = "Name and Name (BN) cannot be empty." });

                var newAreaId = zoneUpdateRequest.AreaId ?? existingEntity.AreaId;
                var invalid = await ValidateNameAndAreaAsync(zoneUpdateRequest.Name ?? existingEntity.Name, newAreaId, existingEntity.Id);
                if (invalid != null) return Ok(new { success = false, message = invalid });

                // Properties store the zone and the area separately: moving a used zone to another area would leave them inconsistent.
                if (newAreaId != existingEntity.AreaId && await _context.ProductBasicInfo.AnyAsync(p => p.ZoneId == existingEntity.Id))
                    return Ok(new { success = false, message = $"\"{existingEntity.Name}\" is used by properties, so it cannot be moved to another area." });

                await _zoneRepository.UpdatePartialAsync(existingEntity, zoneUpdateRequest);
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
        public async Task<IActionResult> DeleteZone(int id)
        {
            try
            {
                var zone = await _zoneRepository.FindOneAsync(p => p.Id.Equals(id));

                if (zone == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                var products = await _context.ProductBasicInfo.CountAsync(p => p.ZoneId == id);
                if (products > 0)
                    return Ok(new { success = false, message = $"\"{zone.Name}\" cannot be deleted because {products} propert(ies) use it. Move or remove those first." });

                await _zoneRepository.DeleteAsync(zone);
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
