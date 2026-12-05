using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Master;

namespace ProBix.Data.Configurations
{
    public class LeadSourceConfiguration : IEntityTypeConfiguration<LeadSource>
    {

        public void Configure(EntityTypeBuilder<LeadSource> builder)
        {
            builder.HasData(
                new LeadSource { Id = 1, Name = "Facebook", SerialNo = 1, },
                new LeadSource { Id = 2, Name = "Bikroy", SerialNo = 2, },
                new LeadSource { Id = 3, Name = "WhatsApp", SerialNo = 3, },
                new LeadSource { Id = 4, Name = "Incomming Call", SerialNo = 4, },
                new LeadSource { Id = 5, Name = "YouTube", SerialNo = 5, },
                new LeadSource { Id = 6, Name = "Website", SerialNo = 6, },
                new LeadSource { Id = 7, Name = "LinkedIn", SerialNo = 7, },
                new LeadSource { Id = 8, Name = "In House", SerialNo = 8, },
                new LeadSource { Id = 9, Name = "Existint Client", SerialNo = 9, },
                new LeadSource { Id = 10, Name = "Reference", SerialNo = 10, },
                new LeadSource { Id = 11, Name = "Offline Marketing", SerialNo = 11, },
                new LeadSource { Id = 12, Name = "News Paper", SerialNo = 12, },
                new LeadSource { Id = 13, Name = "Instagram", SerialNo = 13, },
                new LeadSource { Id = 14, Name = "SMS Marketing", SerialNo = 14, }
                
            );
        }
    }
}
