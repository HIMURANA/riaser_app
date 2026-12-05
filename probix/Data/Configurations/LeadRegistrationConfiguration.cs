using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Lead;

namespace ProBix.Data.Configurations
{
    public class LeadRegistrationConfiguration : IEntityTypeConfiguration<LeadRegistration>
    {
        public void Configure(EntityTypeBuilder<LeadRegistration> builder)
        {
            builder.Property(r => r.RegistrationAmount).HasPrecision(18, 2);
            builder.Property(r => r.CommissionAmount).HasPrecision(18, 2);

            builder.HasIndex(r => r.RegisteredAt);
            builder.HasIndex(r => r.ProductId);
            builder.HasIndex(r => r.SellerId);
            builder.HasIndex(r => r.LeadActivityId);

            // Never cascade: removing a lead/product/activity must not silently delete money records.
            builder.HasOne(r => r.Lead).WithMany().HasForeignKey(r => r.LeadId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(r => r.LeadActivity).WithMany().HasForeignKey(r => r.LeadActivityId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(r => r.Product).WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
