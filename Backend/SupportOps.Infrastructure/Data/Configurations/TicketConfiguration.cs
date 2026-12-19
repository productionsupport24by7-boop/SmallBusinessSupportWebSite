using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportOps.Domain.Entities;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Infrastructure.Data.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TicketNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(t => t.TicketNumber)
            .IsUnique();

        builder.HasIndex(t => new { t.OrganizationId, t.CreatedOn });
        builder.HasIndex(t => new { t.OrganizationId, t.Status, t.CreatedOn });
        builder.HasIndex(t => new { t.OrganizationId, t.Priority, t.CreatedOn });
        builder.HasIndex(t => new { t.OrganizationId, t.Category, t.CreatedOn });
        builder.HasIndex(t => new { t.OrganizationId, t.AssignedToUserId, t.CreatedOn });
        builder.Property(t => t.RowVersion).IsRowVersion();

        builder.Property(t => t.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.Priority)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(t => t.Status)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(t => t.Category)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.UpdatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.ResolvedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organization>()
            .WithMany()
            .HasForeignKey(t => t.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}