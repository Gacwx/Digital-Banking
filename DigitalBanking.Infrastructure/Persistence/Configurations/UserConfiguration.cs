using DigitalBanking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalBanking.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("USERS");
        
        builder.HasKey(u => u.Id);
        
        builder.Property(u => u.UserName)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);
        
        builder.Property(u => u.PasswordHash)
            .IsRequired();
        
        builder.Property(u => u.FirstName)
            .IsRequired();
        
        builder.Property(u => u.LastName)
            .IsRequired();
        
        builder.Property(u => u.Balance)
            .HasPrecision(18, 2);
        
        builder.Property(u => u.Role)
            .IsRequired();
        
        builder.Property(u => u.IsBlocked)
            .HasColumnType("NUMBER(1)");
        
        builder.HasIndex(u => u.Email)
            .IsUnique();
        
        builder.HasIndex(u => u.UserName)
            .IsUnique();
        
        builder.HasMany(u => u.TransactionsFrom)
            .WithOne(t => t.FromUser)
            .HasForeignKey(t => t.FromUserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasMany(u => u.TransactionsTo)
            .WithOne(t => t.ToUser)
            .HasForeignKey(t => t.ToUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
