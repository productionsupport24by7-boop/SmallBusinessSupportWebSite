using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportOps.Domain.Entities;

namespace SupportOps.Infrastructure.Data.Configurations;

public sealed class ServiceAgreementConfiguration : IEntityTypeConfiguration<ServiceAgreement>
{
    public void Configure(EntityTypeBuilder<ServiceAgreement> builder)
    {
        builder.HasKey(agreement => agreement.Id);
        builder.Property(agreement => agreement.Name).HasMaxLength(160).IsRequired();
        builder.Property(agreement => agreement.Description).HasMaxLength(4000).IsRequired();
        builder.Property(agreement => agreement.Status).HasMaxLength(20).IsRequired();
        builder.Property(agreement => agreement.SupportHours).HasMaxLength(1000).IsRequired();
        builder.HasIndex(agreement => new { agreement.OrganizationId, agreement.Status });
        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(agreement => agreement.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_ServiceAgreements_Status",
            "[Status] IN ('Draft', 'Active', 'Expired', 'Cancelled')"));
    }
}
