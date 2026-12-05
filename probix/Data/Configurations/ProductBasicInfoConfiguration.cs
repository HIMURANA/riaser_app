using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Product;

namespace ProBix.Data.Configurations
{
    public class ProductBasicInfoConfiguration : IEntityTypeConfiguration<ProductBasicInfo>
    {
        public void Configure(EntityTypeBuilder<ProductBasicInfo> builder)
        {
            // ProductRepository.GetProductBasicInfo filters directly on Purpose.
            builder.HasIndex(p => p.Purpose);

            // PI code: unique once assigned (QC sets it in the media workflow, onboard approval may change it).
            builder.Property(p => p.PropertyId).HasMaxLength(50);
            builder.HasIndex(p => p.PropertyId).IsUnique().HasFilter("\"property_id\" IS NOT NULL");
        }
    }
}
