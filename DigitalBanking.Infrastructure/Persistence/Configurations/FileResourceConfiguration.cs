using DigitalBanking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalBanking.Infrastructure.Persistence.Configurations;

public class FileResourceConfiguration : IEntityTypeConfiguration<FileResource>
{
    public void Configure(EntityTypeBuilder<FileResource> builder)
    {
        builder.ToTable("FILE_RESOURCES");
        
        builder.HasKey(f => f.Id);
        
        builder.Property(f => f.FileName)
            .IsRequired()
            .HasMaxLength(255);
        
        builder.Property(f => f.FilePath)
            .IsRequired()
            .HasMaxLength(500);
        
        builder.Property(f => f.ContentType)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(f => f.Type)
            .IsRequired()
            .HasMaxLength(50);
        
        builder.HasOne(f => f.User)
            .WithMany(u => u.FileResources)
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
