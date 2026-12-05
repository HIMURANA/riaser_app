using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Sale;

namespace ProBix.Data.Configurations
{
    /// Sale.ProductId and Sale.SalePersonId are required FKs that would otherwise default to
    /// Cascade, which conflicts with the existing Cascade path Users -> ProductBasicInfo.DcId ->
    /// (this table), producing SQL Server's "multiple cascade paths" error. Restrict avoids it;
    /// the app never expects deleting a User/Product to also silently delete sale history.
    public class SaleConfiguration : IEntityTypeConfiguration<ProBix.Entity.Sale.Sale>
    {
        public void Configure(EntityTypeBuilder<ProBix.Entity.Sale.Sale> builder)
        {
            builder.HasOne(s => s.Product).WithMany().HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(s => s.SalePerson).WithMany().HasForeignKey(s => s.SalePersonId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(s => s.Branch).WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SaleIndividualCommissionConfiguration : IEntityTypeConfiguration<SaleIndividualCommission>
    {
        public void Configure(EntityTypeBuilder<SaleIndividualCommission> builder)
        {
            builder.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SaleMarketingPersonConfiguration : IEntityTypeConfiguration<SaleMarketingPerson>
    {
        public void Configure(EntityTypeBuilder<SaleMarketingPerson> builder)
        {
            builder.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SaleSupportStaffPersonConfiguration : IEntityTypeConfiguration<SaleSupportStaffPerson>
    {
        public void Configure(EntityTypeBuilder<SaleSupportStaffPerson> builder)
        {
            builder.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SaleCommissionEntryConfiguration : IEntityTypeConfiguration<SaleCommissionEntry>
    {
        public void Configure(EntityTypeBuilder<SaleCommissionEntry> builder)
        {
            builder.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
