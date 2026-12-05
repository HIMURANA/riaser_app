using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProBix.Entity.Messaging;

namespace ProBix.Data.Configurations
{
    public class WhatsAppConversationConfiguration : IEntityTypeConfiguration<WhatsAppConversation>
    {
        public void Configure(EntityTypeBuilder<WhatsAppConversation> builder)
        {
            builder.HasIndex(c => c.WaId).IsUnique();
            builder.HasIndex(c => c.LastMessageAt);
            builder.HasIndex(c => c.VisitorTokenHash).IsUnique().HasFilter("\"visitor_token_hash\" IS NOT NULL");
        }
    }

    public class WhatsAppMessageConfiguration : IEntityTypeConfiguration<WhatsAppMessage>
    {
        public void Configure(EntityTypeBuilder<WhatsAppMessage> builder)
        {
            builder.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(m => new { m.ConversationId, m.SentAt });
            builder.HasIndex(m => m.WaMessageId).IsUnique().HasFilter("\"wa_message_id\" IS NOT NULL");
        }
    }
}
