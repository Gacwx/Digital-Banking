using DigitalBanking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalBanking.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("TRANSACTIONS");
        
        builder.HasKey(t => t.Id);
        
        builder.Property(t => t.Amount)
            .HasPrecision(18, 2);
        
        builder.Property(t => t.Currency)
            .IsRequired()
            .HasMaxLength(10);
        
        builder.Property(t => t.Status)
            .IsRequired();
        
        builder.Property(t => t.Type)
            .IsRequired();
        
        builder.HasOne(t => t.FromUser)
            .WithMany(u => u.TransactionsFrom)
            .HasForeignKey(t => t.FromUserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasOne(t => t.ToUser)
            .WithMany(u => u.TransactionsTo)
            .HasForeignKey(t => t.ToUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
