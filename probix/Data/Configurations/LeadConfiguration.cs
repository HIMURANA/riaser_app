using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Lead;
using ProBix.Entity.Media;

namespace ProBix.Data.Configurations
{
    public class LeadConfiguration : IEntityTypeConfiguration<Lead>
    {
        public void Configure(EntityTypeBuilder<Lead> builder)
        {
            // Ad attribution: lead → campaign (performance page counts CRM leads per campaign).
            builder.HasOne<AdCampaign>().WithMany().HasForeignKey(l => l.AdCampaignId).OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(l => l.MetaLeadgenId).IsUnique().HasFilter("\"meta_leadgen_id\" IS NOT NULL");
        }
    }
}
