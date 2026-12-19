using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportOps.Domain.Entities;

namespace SupportOps.Infrastructure.Data.Configurations;

public sealed class SitePageConfiguration : IEntityTypeConfiguration<SitePage>
{
    public void Configure(EntityTypeBuilder<SitePage> builder)
    {
        builder.HasKey(page => page.Id);
        builder.Property(page => page.Slug).HasMaxLength(80).IsRequired();
        builder.HasIndex(page => page.Slug).IsUnique();
        builder.Property(page => page.Title).HasMaxLength(160).IsRequired();
        builder.Property(page => page.Subtitle).HasMaxLength(400).IsRequired();
        builder.Property(page => page.Body).HasMaxLength(6000).IsRequired();
        builder.Property(page => page.ActionLabel).HasMaxLength(80);
        builder.Property(page => page.ActionUrl).HasMaxLength(500);
        builder.HasMany(page => page.Sections)
            .WithOne(section => section.SitePage)
            .HasForeignKey(section => section.SitePageId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
