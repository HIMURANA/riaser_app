using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Submission;

namespace ProBix.Data.Configurations
{
    /// Every relationship is NoAction/Cascade-from-submission only, so SQL Server never sees multiple cascade paths
    /// and a submission can never delete master data, users or properties.
    public class PropertySubmissionConfiguration : IEntityTypeConfiguration<PropertySubmission>
    {
        public void Configure(EntityTypeBuilder<PropertySubmission> b)
        {
            b.HasOne(x => x.PropertyType).WithMany().HasForeignKey(x => x.PropertyTypeId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne(x => x.Area).WithMany().HasForeignKey(x => x.AreaId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne(x => x.MeasurementUnit).WithMany().HasForeignKey(x => x.MeasurementUnitId).OnDelete(DeleteBehavior.NoAction);
            b.HasOne(x => x.AssignedUser).WithMany().HasForeignKey(x => x.AssignedTo).OnDelete(DeleteBehavior.NoAction);
            b.HasOne(x => x.ConvertedProduct).WithMany().HasForeignKey(x => x.ConvertedProductId).OnDelete(DeleteBehavior.NoAction);
            b.HasIndex(x => x.ConvertedProductId);
            b.HasIndex(x => x.CreatedAt);
            b.HasIndex(x => x.AssignedTo);
            b.HasOne(x => x.OnboardingAssignee).WithMany().HasForeignKey(x => x.OnboardingAssigneeId).OnDelete(DeleteBehavior.NoAction);
            b.HasIndex(x => x.OnboardingAssigneeId);
            b.HasOne(x => x.AdCampaign).WithMany().HasForeignKey(x => x.AdCampaignId).OnDelete(DeleteBehavior.NoAction);
            b.HasIndex(x => x.AdCampaignId);
            b.HasIndex(x => x.MetaLeadgenId).IsUnique().HasFilter("\"meta_leadgen_id\" IS NOT NULL");
            b.HasIndex(x => new { x.Status, x.NextActionAt });
        }
    }

    public class PropertySubmissionImageConfiguration : IEntityTypeConfiguration<PropertySubmissionImage>
    {
        public void Configure(EntityTypeBuilder<PropertySubmissionImage> b)
        {
            b.HasOne(x => x.Submission).WithMany(s => s.Images).HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class PropertySubmissionHistoryConfiguration : IEntityTypeConfiguration<PropertySubmissionHistory>
    {
        public void Configure(EntityTypeBuilder<PropertySubmissionHistory> b)
        {
            b.HasOne(x => x.Submission).WithMany(s => s.History).HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.SubmissionId);
        }
    }
}
