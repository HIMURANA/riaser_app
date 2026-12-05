using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Product;

namespace ProBix.Data.Configurations
{
    public class ProductOnboardActivityConfiguration : IEntityTypeConfiguration<ProductOnboardActivity>
    {
        public void Configure(EntityTypeBuilder<ProductOnboardActivity> builder)
        {
            // Speeds up the "latest activity/status per product" grouped subquery and
            // per-row Activities lookup in ProductRepository.GetProductBasicInfo, which
            // previously only had a single-column index on ProductId.
            builder.HasIndex(a => new { a.ProductId, a.CreatedAt });
        }
    }
}
