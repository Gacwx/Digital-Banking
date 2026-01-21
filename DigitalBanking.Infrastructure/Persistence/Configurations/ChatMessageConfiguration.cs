using DigitalBanking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalBanking.Infrastructure.Persistence.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("CHAT_MESSAGES");
        
        builder.HasKey(c => c.Id);
        
        builder.Property(c => c.Text)
            .IsRequired();
        
        builder.HasOne(c => c.FromUser)
            .WithMany(u => u.ChatMessagesFrom)
            .HasForeignKey(c => c.FromUserId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasOne(c => c.ToUser)
            .WithMany(u => u.ChatMessagesTo)
            .HasForeignKey(c => c.ToUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
