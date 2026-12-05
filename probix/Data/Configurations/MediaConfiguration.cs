using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Media;

namespace ProBix.Data.Configurations
{
    public class MediaRequestConfiguration : IEntityTypeConfiguration<MediaRequest>
    {
        public void Configure(EntityTypeBuilder<MediaRequest> builder)
        {
            builder.HasOne(r => r.Product).WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(r => r.FollowUp).WithMany().HasForeignKey(r => r.FollowUpId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(r => r.Requester).WithMany().HasForeignKey(r => r.RequestedBy).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(r => r.Assignee).WithMany().HasForeignKey(r => r.AssigneeId).OnDelete(DeleteBehavior.NoAction);

            builder.HasIndex(r => new { r.Status, r.ScheduledDate });

            // One open request per property. Keep the filter in sync with MediaWorkflowService.ClosedStatuses.
            builder.HasIndex(r => r.ProductId)
                .IsUnique()
                .HasFilter($"\"status\" <> {(int)MediaRequestStatus.Completed} AND \"status\" <> {(int)MediaRequestStatus.Rejected} AND \"status\" <> {(int)MediaRequestStatus.Cancelled}") // filtered indexes reject NOT IN
                .HasDatabaseName("IX_media_request_product_id_open");
        }
    }

    public class MediaRequestLogConfiguration : IEntityTypeConfiguration<MediaRequestLog>
    {
        public void Configure(EntityTypeBuilder<MediaRequestLog> builder)
        {
            builder.HasOne(l => l.Request).WithMany(r => r.Logs).HasForeignKey(l => l.RequestId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(l => new { l.RequestId, l.CreatedAt });
        }
    }

    public class MediaEditTaskConfiguration : IEntityTypeConfiguration<MediaEditTask>
    {
        public void Configure(EntityTypeBuilder<MediaEditTask> builder)
        {
            builder.HasOne(t => t.Request).WithMany(r => r.EditTasks).HasForeignKey(t => t.RequestId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(t => new { t.RequestId, t.Kind }).IsUnique();
            builder.HasIndex(t => new { t.AssigneeId, t.Status });
        }
    }

    public class MediaPublishTaskConfiguration : IEntityTypeConfiguration<MediaPublishTask>
    {
        public void Configure(EntityTypeBuilder<MediaPublishTask> builder)
        {
            builder.HasOne(t => t.EditTask).WithMany().HasForeignKey(t => t.EditTaskId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(t => t.WorkItem).WithMany().HasForeignKey(t => t.WorkItemId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(t => t.Editor).WithMany().HasForeignKey(t => t.EditorId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(t => t.Handler).WithMany().HasForeignKey(t => t.HandledBy).OnDelete(DeleteBehavior.NoAction);
            builder.HasIndex(t => new { t.Status, t.EditedAt });
            builder.HasIndex(t => t.EditTaskId);
            builder.HasIndex(t => t.WorkItemId);
        }
    }

    public class AdCampaignConfiguration : IEntityTypeConfiguration<AdCampaign>
    {
        public void Configure(EntityTypeBuilder<AdCampaign> builder)
        {
            builder.HasOne(c => c.Request).WithMany(r => r.Campaigns).HasForeignKey(c => c.RequestId).OnDelete(DeleteBehavior.NoAction);
            builder.HasOne(c => c.Product).WithMany().HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.NoAction);
            builder.Property(c => c.LeadGoal).HasDefaultValue(AdLeadGoal.Buyers);
            builder.Property(c => c.BudgetAmount).HasPrecision(12, 2);
            builder.HasIndex(c => c.Status);
            builder.HasIndex(c => c.MetaAdId).IsUnique().HasFilter("\"meta_ad_id\" IS NOT NULL");
        }
    }

    public class AdPerformanceDailyConfiguration : IEntityTypeConfiguration<AdPerformanceDaily>
    {
        public void Configure(EntityTypeBuilder<AdPerformanceDaily> builder)
        {
            builder.HasOne(p => p.Campaign).WithMany(c => c.Performance).HasForeignKey(p => p.CampaignId).OnDelete(DeleteBehavior.Cascade);
            builder.Property(p => p.Ctr).HasPrecision(9, 4);
            builder.Property(p => p.Spend).HasPrecision(12, 2);
            builder.Property(p => p.CostPerLead).HasPrecision(12, 2);
            builder.Property(p => p.Cpc).HasPrecision(12, 4);
            builder.Property(p => p.Cpm).HasPrecision(12, 4);
            builder.Property(p => p.Frequency).HasPrecision(9, 4);
            builder.Property(p => p.CostPerResult).HasPrecision(12, 2);
            builder.HasIndex(p => new { p.CampaignId, p.Date }).IsUnique();
        }
    }
}

namespace ProBix.Data.Configurations
{
    public class AdQueryConfiguration : IEntityTypeConfiguration<ProBix.Entity.Lead.AdQuery>
    {
        public void Configure(EntityTypeBuilder<ProBix.Entity.Lead.AdQuery> builder)
        {
            builder.HasIndex(q => q.MetaLeadgenId).IsUnique();
            builder.HasIndex(q => new { q.Status, q.DueAt });
            builder.HasIndex(q => new { q.AssigneeId, q.Status });
            builder.HasIndex(q => q.Phone);
            builder.Property(q => q.Source).HasDefaultValue(ProBix.Entity.Lead.AdQuerySource.Meta);
            builder.HasIndex(q => q.PropertyInquiryId);
            builder.HasOne(q => q.AdCampaign).WithMany().HasForeignKey(q => q.AdCampaignId).OnDelete(DeleteBehavior.NoAction);
        }
    }

    public class AdQueryActivityConfiguration : IEntityTypeConfiguration<ProBix.Entity.Lead.AdQueryActivity>
    {
        public void Configure(EntityTypeBuilder<ProBix.Entity.Lead.AdQueryActivity> builder)
        {
            builder.HasOne(a => a.Query).WithMany(q => q.Activities).HasForeignKey(a => a.QueryId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(a => a.QueryId);
        }
    }
}
