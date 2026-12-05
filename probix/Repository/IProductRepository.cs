using ProBix.Entity.Auth;
using ProBix.Entity.Product;
using ProBix.Model.Product.Dto;

namespace ProBix.Repository
{
    public interface IProductRepository
    {
        Task<List<ProductBasicInfoDto>> GetProductBasicInfo(UserRole role, PurposeType? purpose, ProductOnboardStatus? status, string? dcId, string? branch, string? productPerson);
        /// Light list for product dropdowns: only what a label needs, no activities.
        Task<List<ProductPickerOptionDto>> GetProductPickerOptions(UserRole role, ProductOnboardStatus? status);
        Task<ProductBasicInfoDto?> GetProductBasicInfoById(int id);
    }
}
