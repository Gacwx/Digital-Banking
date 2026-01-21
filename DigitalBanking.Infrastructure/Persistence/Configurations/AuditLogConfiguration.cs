using DigitalBanking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalBanking.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AUDIT_LOGS");
        
        builder.HasKey(a => a.Id);
        
        builder.Property(a => a.ActionType)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(a => a.EntityName)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(a => a.EntityId)
            .IsRequired();
        
        builder.Property(a => a.Details)
            .IsRequired();
        
        builder.Property(a => a.IpAddress)
            .IsRequired()
            .HasMaxLength(50);
        
        builder.HasOne(a => a.User)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
