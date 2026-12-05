 using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Auth;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class BranchConfiguration : IEntityTypeConfiguration<Branch>
    {
        public void Configure(EntityTypeBuilder<Branch> builder)
        {
            builder.HasData(
                new Branch { Id = 1, Name = "Uttara", Address = "Uttara, Dhaka" },
                new Branch { Id = 2, Name = "Bashundhara", Address = "Rupayan Shopping Square, Unit-E7 (Lift-7),\r\nPlot-C2, Block-G, Bashundhara R/A, Dhaka, Bangladesh" }
            );
        }
    }
}
