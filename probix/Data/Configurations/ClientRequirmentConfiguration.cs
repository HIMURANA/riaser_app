using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Lead;

namespace ProBix.Data.Configurations
{
    public class ClientRequirmentConfiguration : IEntityTypeConfiguration<ClientRequirment>
    {
        public void Configure(EntityTypeBuilder<ClientRequirment> builder)
        {
            // LeadRepository.GetLead filters leads by Lead.ClientRequirment.Purpose.
            builder.HasIndex(c => c.Purpose);
        }
    }
}
