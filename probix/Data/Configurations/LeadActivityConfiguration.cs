using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Lead;

namespace ProBix.Data.Configurations
{
    public class LeadActivityConfiguration : IEntityTypeConfiguration<LeadActivity>
    {
        public void Configure(EntityTypeBuilder<LeadActivity> builder)
        {
            // Speeds up the "latest activity per lead" / "latest assign per lead"
            // correlated subqueries in LeadRepository.GetLead, which previously
            // only had a single-column index on LeadId and had to sort every
            // lead's activities by CreatedAt at query time.
            builder.HasIndex(a => new { a.LeadId, a.CreatedAt });
        }
    }
}
