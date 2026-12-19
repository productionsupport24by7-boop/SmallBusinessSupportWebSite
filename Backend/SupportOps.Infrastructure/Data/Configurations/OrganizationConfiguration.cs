using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportOps.Domain.Entities;

namespace SupportOps.Infrastructure.Data.Configurations;

public sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.HasKey(organization => organization.Id);
        builder.Property(organization => organization.Name).HasMaxLength(160).IsRequired();
        builder.Property(organization => organization.Slug).HasMaxLength(80).IsRequired();
        builder.Property(organization => organization.LegalName).HasMaxLength(200);
        builder.Property(organization => organization.Status).HasMaxLength(20).IsRequired();
        builder.Property(organization => organization.ContactEmail).HasMaxLength(254);
        builder.Property(organization => organization.ContactPhone).HasMaxLength(40);
        builder.Property(organization => organization.TimeZone).HasMaxLength(100).IsRequired();
        builder.HasIndex(organization => organization.Slug).IsUnique();
        builder.HasIndex(organization => organization.Status);
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Organizations_Status",
            "[Status] IN ('Active', 'Inactive')"));
    }
}
