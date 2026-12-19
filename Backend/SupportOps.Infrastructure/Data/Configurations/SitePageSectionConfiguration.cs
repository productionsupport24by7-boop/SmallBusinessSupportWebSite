using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportOps.Domain.Entities;

namespace SupportOps.Infrastructure.Data.Configurations;

public sealed class SitePageSectionConfiguration : IEntityTypeConfiguration<SitePageSection>
{
    public void Configure(EntityTypeBuilder<SitePageSection> builder)
    {
        builder.HasKey(section => section.Id);
        builder.Property(section => section.Heading).HasMaxLength(160).IsRequired();
        builder.Property(section => section.Body).HasMaxLength(3000).IsRequired();
        builder.Property(section => section.Icon).HasMaxLength(80);
        builder.Property(section => section.BulletPoints).HasMaxLength(3000).IsRequired();
        builder.Property(section => section.ActionLabel).HasMaxLength(80);
        builder.Property(section => section.ActionUrl).HasMaxLength(500);
        builder.HasIndex(section => new { section.SitePageId, section.SortOrder });
    }
}
