using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Sale;
using ProBix.Model.Sale;
using ProBix.Repository;
using ProBix.Service;
using System.Security.Claims;

namespace ProBix.Controllers.Sale
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SaleController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly SaleConfirmationService _confirmationService;

        public SaleController(
            AppDbContext db,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository,
            SaleConfirmationService confirmationService)
        {
            _db = db;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _confirmationService = confirmationService;
        }

        /// Same rationale as CommissionRuleController.IsCallerAuthorized — sale entry is an
        /// accounts/finance function, not pinned to a single fixed DepartmentId.
        private async Task<bool> IsCallerAuthorized()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

            if (userIdClaim == null) return false;

            var user = await _userRepository.FindOneAsync(u => u.Id.ToString() == userIdClaim);
            if (user?.IsSuper == true) return true;

            if (userRoleIdClaim == null) return false;
            var userRole = await _userRoleRepository.FindOneAsync(ur => ur.Id.ToString() == userRoleIdClaim);
            if (userRole == null) return false;

            var role = await _roleRepository.FindOneAsync(r => r.Id == userRole.RoleId);
            return role != null && role.AccessLevel > 0;
        }

        private int? CallerId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out var id) ? id : null;
        }

        [HttpGet]
        public async Task<IActionResult> GetSales([FromQuery] int? month, [FromQuery] int? year, [FromQuery] int? productId, [FromQuery] ESaleStatus? status, [FromQuery] int? branchId)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to view sales" });

                var query = _db.Sales
                    .Include(s => s.Product).ThenInclude(p => p!.Area)
                    .Include(s => s.Product).ThenInclude(p => p!.City)
                    .Include(s => s.Product).ThenInclude(p => p!.Zone)
                    .Include(s => s.Product).ThenInclude(p => p!.MeasurementUnit)
                    .Include(s => s.Branch)
                    .Include(s => s.SalePerson)
                    .Include(s => s.ProductPerson)
                    .Include(s => s.DataCollector)
                    .Include(s => s.LeadSourcePerson)
                    .Include(s => s.Manager)
                    .Include(s => s.CallCenterPerson)
                    .Include(s => s.MarketingPersons!).ThenInclude(mp => mp.User)
                    .Include(s => s.AccountsPerson)
                    .Include(s => s.HrPerson)
                    .Include(s => s.LegalPerson)
                    .Include(s => s.SupportStaffPersons!).ThenInclude(sp => sp.User)
                    .Include(s => s.Expenses)
                    .AsQueryable();

                if (month.HasValue) query = query.Where(s => s.Month == month.Value);
                if (year.HasValue) query = query.Where(s => s.Year == year.Value);
                if (productId.HasValue) query = query.Where(s => s.ProductId == productId.Value);
                if (status.HasValue) query = query.Where(s => s.Status == status.Value);
                if (branchId.HasValue) query = query.Where(s => s.BranchId == branchId.Value);

                var sales = await query.OrderByDescending(s => s.SaleDate).ToListAsync();
                foreach (var sale in sales) ApplyDraftNetCommission(sale);
                return Ok(new { success = true, data = sales });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetSale(int id)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this sale" });

                var sale = await _db.Sales
                    .Include(s => s.Product).ThenInclude(p => p!.Area)
                    .Include(s => s.Product).ThenInclude(p => p!.City)
                    .Include(s => s.Product).ThenInclude(p => p!.Zone)
                    .Include(s => s.Product).ThenInclude(p => p!.MeasurementUnit)
                    .Include(s => s.Branch)
                    .Include(s => s.SalePerson)
                    .Include(s => s.ProductPerson)
                    .Include(s => s.DataCollector)
                    .Include(s => s.LeadSourcePerson)
                    .Include(s => s.Manager)
                    .Include(s => s.CallCenterPerson)
                    .Include(s => s.MarketingPersons!).ThenInclude(mp => mp.User)
                    .Include(s => s.AccountsPerson)
                    .Include(s => s.HrPerson)
                    .Include(s => s.LegalPerson)
                    .Include(s => s.SupportStaffPersons!).ThenInclude(sp => sp.User)
                    .Include(s => s.Expenses)
                    .Include(s => s.IndividualCommissions!).ThenInclude(c => c.User)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (sale == null) return Ok(new { success = false, message = "Sale not found." });
                ApplyDraftNetCommission(sale);

                var commissionEntries = await _db.SaleCommissionEntries
                    .Include(c => c.User)
                    .Where(c => c.SaleId == id)
                    .ToListAsync();

                return Ok(new { success = true, data = new { sale, commissionEntries } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] SaleRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to create sales" });

                var product = await _db.ProductBasicInfo.FirstOrDefaultAsync(p => p.Id == request.ProductId);
                if (product == null) return Ok(new { success = false, message = "Product not found." });

                var entity = new ProBix.Entity.Sale.Sale
                {
                    ProductId = request.ProductId,
                    Month = request.Month,
                    Year = request.Year,
                    SaleDate = request.SaleDate,
                    TotalCommission = request.TotalCommission,
                    BranchId = request.BranchId,
                    SalePersonId = request.SalePersonId,
                    ProductPersonId = request.ProductPersonId ?? product.ProductPersonId,
                    DataCollectorId = request.DataCollectorId ?? product.DcId,
                    LeadSourcePersonId = request.LeadSourcePersonId,
                    ManagerId = request.ManagerId,
                    CallCenterPersonId = request.CallCenterPersonId,
                    AccountsPersonId = request.AccountsPersonId,
                    HrPersonId = request.HrPersonId,
                    LegalPersonId = request.LegalPersonId,
                    Note = request.Note,
                    Status = ESaleStatus.Draft
                };

                _db.Sales.Add(entity);
                await _db.SaveChangesAsync();

                ApplyChildren(entity.Id, request);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] SaleRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to edit sales" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });

                var existing = await _db.Sales.FirstOrDefaultAsync(s => s.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Sale not found." });
                if (existing.Status != ESaleStatus.Draft) return Ok(new { success = false, message = "Only draft sales can be edited." });

                existing.ProductId = request.ProductId;
                existing.Month = request.Month;
                existing.Year = request.Year;
                existing.SaleDate = request.SaleDate;
                existing.TotalCommission = request.TotalCommission;
                existing.BranchId = request.BranchId;
                existing.SalePersonId = request.SalePersonId;
                existing.ProductPersonId = request.ProductPersonId;
                existing.DataCollectorId = request.DataCollectorId;
                existing.LeadSourcePersonId = request.LeadSourcePersonId;
                existing.ManagerId = request.ManagerId;
                existing.CallCenterPersonId = request.CallCenterPersonId;
                existing.AccountsPersonId = request.AccountsPersonId;
                existing.HrPersonId = request.HrPersonId;
                existing.LegalPersonId = request.LegalPersonId;
                existing.Note = request.Note;

                var oldExpenses = await _db.SaleExpenses.Where(e => e.SaleId == existing.Id).ToListAsync();
                _db.SaleExpenses.RemoveRange(oldExpenses);
                var oldBonuses = await _db.SaleIndividualCommissions.Where(c => c.SaleId == existing.Id).ToListAsync();
                _db.SaleIndividualCommissions.RemoveRange(oldBonuses);
                var oldMarketingPersons = await _db.SaleMarketingPersons.Where(m => m.SaleId == existing.Id).ToListAsync();
                _db.SaleMarketingPersons.RemoveRange(oldMarketingPersons);
                var oldSupportStaffPersons = await _db.SaleSupportStaffPersons.Where(s => s.SaleId == existing.Id).ToListAsync();
                _db.SaleSupportStaffPersons.RemoveRange(oldSupportStaffPersons);
                await _db.SaveChangesAsync();

                ApplyChildren(existing.Id, request);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPost("{id}/confirm")]
        public async Task<IActionResult> Confirm(int id)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to confirm sales" });

                var callerId = CallerId();
                if (!callerId.HasValue) return Unauthorized(new { success = false, message = "Unauthorized User" });

                var sale = await _confirmationService.ConfirmAsync(id, callerId.Value);
                return Ok(new { success = true, data = sale });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to delete sales" });

                var existing = await _db.Sales.FirstOrDefaultAsync(s => s.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Sale not found." });
                if (existing.Status != ESaleStatus.Draft) return Ok(new { success = false, message = "Only draft sales can be deleted." });

                var expenses = await _db.SaleExpenses.Where(e => e.SaleId == id).ToListAsync();
                var bonuses = await _db.SaleIndividualCommissions.Where(c => c.SaleId == id).ToListAsync();
                var marketingPersons = await _db.SaleMarketingPersons.Where(m => m.SaleId == id).ToListAsync();
                var supportStaffPersons = await _db.SaleSupportStaffPersons.Where(s => s.SaleId == id).ToListAsync();
                _db.SaleExpenses.RemoveRange(expenses);
                _db.SaleIndividualCommissions.RemoveRange(bonuses);
                _db.SaleMarketingPersons.RemoveRange(marketingPersons);
                _db.SaleSupportStaffPersons.RemoveRange(supportStaffPersons);
                _db.Sales.Remove(existing);
                await _db.SaveChangesAsync();

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// NetCommission is only persisted when a sale is confirmed (see SaleConfirmationService); a Draft
        /// sale's stored value is still the entity default of 0. Compute the live preview here so list/detail
        /// reads reflect TotalCommission minus expenses-so-far instead of showing 0 before confirmation.
        private static void ApplyDraftNetCommission(ProBix.Entity.Sale.Sale sale)
        {
            if (sale.Status != ESaleStatus.Draft) return;
            sale.NetCommission = sale.TotalCommission - (sale.Expenses?.Sum(e => e.Amount) ?? 0m);
        }

        private void ApplyChildren(int saleId, SaleRequest request)
        {
            var expenses = request.Expenses.Select(e => new SaleExpense
            {
                SaleId = saleId,
                Label = e.Label,
                Amount = e.Amount
            }).ToList();
            _db.SaleExpenses.AddRange(expenses);

            var bonuses = request.IndividualCommissions.Select(c => new SaleIndividualCommission
            {
                SaleId = saleId,
                UserId = c.UserId,
                Amount = c.Amount,
                Note = c.Note
            }).ToList();
            _db.SaleIndividualCommissions.AddRange(bonuses);

            var marketingPersons = request.MarketingPersonIds.Distinct().Select(userId => new SaleMarketingPerson
            {
                SaleId = saleId,
                UserId = userId
            }).ToList();
            _db.SaleMarketingPersons.AddRange(marketingPersons);

            var supportStaffPersons = request.SupportStaffPersonIds.Distinct().Select(userId => new SaleSupportStaffPerson
            {
                SaleId = saleId,
                UserId = userId
            }).ToList();
            _db.SaleSupportStaffPersons.AddRange(supportStaffPersons);
        }
    }
}
