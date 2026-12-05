using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Product;

namespace ProBix.Data.Configurations
{
    // Indexes for the public property search (price / feature tables are already indexed by their property_id foreign key). The website reads a cached snapshot, so these serve the snapshot rebuild
    // (which looks rows up by property id in bulk) and the single-property detail page / Property ID lookup.

    public class ProductImageVideoListingIndex : IEntityTypeConfiguration<ProductImageVideo>
    {
        public void Configure(EntityTypeBuilder<ProductImageVideo> b) => b.HasIndex(x => new { x.PropertyId, x.MediaType });
    }

    public class ProductOnboardActivityStatusIndex : IEntityTypeConfiguration<ProductOnboardActivity>
    {
        public void Configure(EntityTypeBuilder<ProductOnboardActivity> b) => b.HasIndex(x => new { x.Status, x.ProductId });
    }
}
