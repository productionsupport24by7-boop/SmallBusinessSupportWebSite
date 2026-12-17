using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportOps.Domain.Entities;

namespace SupportOps.Infrastructure.Data.Configurations;

public sealed class OrganizationSettingConfiguration : IEntityTypeConfiguration<OrganizationSetting>
{
    public void Configure(EntityTypeBuilder<OrganizationSetting> builder)
    {
        builder.HasKey(setting => setting.Id);
        builder.Property(setting => setting.SettingKey).HasMaxLength(100).IsRequired();
        builder.Property(setting => setting.SettingValue).HasMaxLength(4000).IsRequired();
        builder.HasIndex(setting => new { setting.OrganizationId, setting.SettingKey }).IsUnique();
        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(setting => setting.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
