using ProBix.Model.Report;

namespace ProBix.Repository
{
    public interface IReportRepository
    {
        Task<List<FollowUpReportDto>> GetProductFollowUpAsync(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<List<FollowUpReportDto>> GetLeadFollowUpAsync(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<List<DataEntryReportDto>> GetDataEntryReportAsync(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<List<DataEntryReportDto>> GetLeadEntryReportAsync(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null);
    }
}
