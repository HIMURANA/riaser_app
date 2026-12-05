using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using ProBix.Model.Lead.Dto;
using static ProBix.Repository.LeadRepository;

namespace ProBix.Repository
{
    public interface ILeadRepository
    {
        Task<List<LeadDto>> GetLead(UserRole userRole, PurposeType? purpose, LeadActivityStatus? status, string? source, string? customerCareId, string? seller, LeadListFilter? filter = null);
        /// <summary>How many leads each state of the lead list holds, under the same scope and filters as <see cref="GetLead"/>.</summary>
        Task<LeadStateCounts> GetLeadCounts(UserRole userRole, PurposeType? purpose, string? customerCareId, string? seller, LeadListFilter? filter = null);
        /// <summary>
        /// Why a sales advisor may not change a lead any more: "transferred" (it now belongs to someone else) or "missed"
        /// (their first follow-up deadline passed and it is waiting to be reassigned). Null when they may work it.
        /// </summary>
        Task<string?> GetReadOnlyReasonAsync(int leadId, int userId);
        /// <summary>The lead is inside the caller's data scope (lead_manage own / branch / all) and business lines (purpose_*).</summary>
        Task<bool> CanSeeLeadAsync(UserRole userRole, int leadId);
        Task<LeadDto> GetLeadById(string leadId);
    }
}
