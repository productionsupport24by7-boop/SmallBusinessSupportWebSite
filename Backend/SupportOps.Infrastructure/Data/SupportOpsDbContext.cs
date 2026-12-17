using Microsoft.EntityFrameworkCore;
using SupportOps.Domain.Entities;
using SupportOps.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;



namespace SupportOps.Infrastructure.Data;

// public class SupportOpsDbContext : DbContext
public class SupportOpsDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public SupportOpsDbContext(DbContextOptions<SupportOpsDbContext> options)
        : base(options)
    {
    }

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<ContactRequest> ContactRequests => Set<ContactRequest>();
    // public DbSet<User> Users => Set<User>();
    public DbSet<Ticket> Tickets { get; set; }

    public DbSet<EmailTemplate> EmailTemplates { get; set; }

    public DbSet<EmailOutbox> EmailOutbox { get; set; }
    public DbSet<TicketActivity> TicketActivities => Set<TicketActivity>();
    public DbSet<TicketNote> TicketNotes => Set<TicketNote>();
    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();
    public DbSet<SitePage> SitePages => Set<SitePage>();
    public DbSet<SitePageSection> SitePageSections => Set<SitePageSection>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationUser> OrganizationUsers => Set<OrganizationUser>();
    public DbSet<OrganizationSetting> OrganizationSettings => Set<OrganizationSetting>();
    public DbSet<OrganizationAuditLog> OrganizationAuditLogs => Set<OrganizationAuditLog>();
    public DbSet<CustomerInvitation> CustomerInvitations => Set<CustomerInvitation>();
    public DbSet<ServiceAgreement> ServiceAgreements => Set<ServiceAgreement>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SupportOpsDbContext).Assembly);
        modelBuilder.Entity<EmailTemplate>(entity =>
{
    entity.HasKey(e => e.Id);

    entity.HasIndex(e => e.TemplateCode)
          .IsUnique();

    entity.Property(e => e.TemplateCode)
          .HasMaxLength(100)
          .IsRequired();

    entity.Property(e => e.Subject)
          .HasMaxLength(250)
          .IsRequired();

    entity.Property(e => e.Body)
          .IsRequired();
});

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ToEmail)
                  .HasMaxLength(250)
                  .IsRequired();

            entity.Property(e => e.TemplateCode)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(e => e.Subject)
                  .HasMaxLength(250)
                  .IsRequired();

            entity.Property(e => e.Status)
                  .HasMaxLength(30)
                  .IsRequired();

            entity.HasIndex(e => new { e.Status, e.CreatedOn });
        });
    }


}