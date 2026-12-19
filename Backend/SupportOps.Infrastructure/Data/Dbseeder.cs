
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportOps.Infrastructure.Identity;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;

namespace SupportOps.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        SupportOpsDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<int>> roleManager)
    {
        await context.Database.MigrateAsync();

        string[] roles =
        {
            "Admin",
            "PlatformAdmin",
            "OrganizationAdmin",
            "SupportLead",
            "Customer",
            "SupportAgent"
        };

        // Create roles if they do not exist.
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(
                    new IdentityRole<int>(role));
            }
        }

        // Create default users.
        await CreateUserAsync(
            userManager,
            "Ishwor",
            "Admin",
            "admin@supportops.com",
            "Admin@123",
            "Admin");
        var existingAdmins = await userManager.GetUsersInRoleAsync("Admin");
        foreach (var existingAdmin in existingAdmins)
        {
            if (!await userManager.IsInRoleAsync(existingAdmin, "PlatformAdmin"))
            {
                var roleResult = await userManager.AddToRoleAsync(existingAdmin, "PlatformAdmin");
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to migrate legacy Admin role for user {existingAdmin.Id}: " +
                        string.Join(", ", roleResult.Errors.Select(error => error.Description)));
                }

                var stampResult = await userManager.UpdateSecurityStampAsync(existingAdmin);
                if (!stampResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to revoke legacy Admin sessions for user {existingAdmin.Id}: " +
                        string.Join(", ", stampResult.Errors.Select(error => error.Description)));
                }
            }
        }

        await CreateUserAsync(
            userManager,
            "John",
            "Doe",
            "john.doe@supportops.com",
            "Customer@123",
            "Customer");

        await CreateUserAsync(
            userManager,
            "Jane",
            "Smith",
            "jane.smith@supportops.com",
            "SupportAgent@123",
            "SupportAgent");

        await SeedDefaultOrganizationAsync(context, userManager);
        await SeedCustomerInvitationTemplateAsync(context);
        await SeedDefaultSitePagesAsync(context);
    }

    private static async Task SeedCustomerInvitationTemplateAsync(SupportOpsDbContext context)
    {
        if (await context.EmailTemplates.AnyAsync(
                template => template.TemplateCode == "CUSTOMER_INVITATION"))
        {
            return;
        }

        context.EmailTemplates.Add(new EmailTemplate
        {
            TemplateCode = "CUSTOMER_INVITATION",
            Subject = "Invitation to join {{OrganizationName}}",
            Body = """
                   <p>You have been invited to join {{OrganizationName}} in SupportOps.</p>
                   <p><a href="{{InvitationUrl}}">Accept your invitation</a></p>
                   <p>This invitation expires at {{ExpiresOn}} UTC.</p>
                   """,
            IsActive = true,
            CreatedOn = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private static async Task SeedDefaultOrganizationAsync(
        SupportOpsDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        var organization = await context.Organizations
            .SingleOrDefaultAsync(item => item.Slug == OrganizationDefaults.Slug);
        if (organization is null)
        {
            var now = DateTimeOffset.UtcNow;
            organization = new Organization
            {
                Name = OrganizationDefaults.Name,
                Slug = OrganizationDefaults.Slug,
                Status = "Active",
                TimeZone = "UTC",
                CreatedOn = now,
                UpdatedOn = now
            };
            context.Organizations.Add(organization);
            await context.SaveChangesAsync();
        }
        else if (organization.Status != "Active")
        {
            throw new InvalidOperationException(
                $"The default organization '{OrganizationDefaults.Slug}' must be active.");
        }

        var existingMemberships = await context.OrganizationUsers
            .Select(membership => membership.UserId)
            .ToHashSetAsync();

        var roleMappings = new[]
        {
            ("OrganizationAdmin", OrganizationRoles.OrganizationAdmin),
            ("SupportLead", OrganizationRoles.SupportLead),
            ("SupportAgent", OrganizationRoles.SupportAgent),
            ("Customer", OrganizationRoles.Customer),
            ("Admin", OrganizationRoles.OrganizationAdmin)
        };

        foreach (var (identityRole, organizationRole) in roleMappings)
        {
            var users = await userManager.GetUsersInRoleAsync(identityRole);
            foreach (var user in users)
            {
                if (!existingMemberships.Add(user.Id))
                {
                    continue;
                }

                context.OrganizationUsers.Add(new OrganizationUser
                {
                    OrganizationId = organization.Id,
                    UserId = user.Id,
                    OrganizationRole = organizationRole,
                    IsActive = true
                });
            }
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }

        await context.Tickets
            .Where(ticket =>
                ticket.OrganizationId == null &&
                context.OrganizationUsers.Any(membership =>
                    membership.UserId == ticket.CustomerId &&
                    membership.IsActive &&
                    membership.Organization.Status == "Active"))
            .ExecuteUpdateAsync(update => update.SetProperty(
                ticket => ticket.OrganizationId,
                ticket => context.OrganizationUsers
                    .Where(membership =>
                        membership.UserId == ticket.CustomerId &&
                        membership.IsActive &&
                        membership.Organization.Status == "Active")
                    .Select(membership => (int?)membership.OrganizationId)
                    .FirstOrDefault()));
    }

    private static async Task SeedDefaultSitePagesAsync(SupportOpsDbContext context)
    {
        var existingSlugs = await context.SitePages
            .Select(page => page.Slug)
            .ToHashSetAsync();

        var pages = new[]
        {
            new SitePage
            {
                Slug = "home",
                Title = "Reliable IT support for your business",
                Subtitle = "Production support and technology operations for small and medium-sized businesses.",
                Body = "Get practical help with application incidents, database performance, cloud infrastructure, and everyday technology operations.",
                ActionLabel = "Request a consultation",
                ActionUrl = "/contact",
                IsPublished = true,
                SortOrder = 0,
                Sections =
                [
                    new SitePageSection
                    {
                        Heading = "Incident support",
                        Body = "Get a clear path from issue report through investigation, communication, and resolution.",
                        Icon = "support_agent",
                        BulletPoints = "Application troubleshooting\nIncident coordination\nRoot cause follow-up",
                        IsPublished = true,
                        SortOrder = 0
                    },
                    new SitePageSection
                    {
                        Heading = "Database and cloud operations",
                        Body = "Improve the reliability and day-to-day operation of the systems your business depends on.",
                        Icon = "cloud",
                        BulletPoints = "SQL Server support\nCloud operations\nDeployment assistance",
                        IsPublished = true,
                        SortOrder = 1
                    }
                ]
            },
            new SitePage
            {
                Slug = "about",
                Title = "Practical technology support, built around your business",
                Subtitle = "Clear communication, thoughtful troubleshooting, and support focused on business needs.",
                Body = "We help small and medium-sized businesses maintain reliable applications and infrastructure. Our approach is to understand the impact, explain the options, and work with your team on a practical next step.",
                IsPublished = true,
                SortOrder = 10,
                Sections =
                [
                    new SitePageSection
                    {
                        Heading = "Understand the impact",
                        Body = "We start by clarifying who and what is affected so the response is focused on the business need.",
                        IsPublished = true,
                        SortOrder = 0
                    },
                    new SitePageSection
                    {
                        Heading = "Communicate clearly",
                        Body = "We keep technical findings and recommended actions understandable to both technical and business stakeholders.",
                        IsPublished = true,
                        SortOrder = 1
                    }
                ]
            },
            new SitePage
            {
                Slug = "services",
                Title = "Our services",
                Subtitle = "Reliable IT operations for small and medium-sized businesses.",
                Body = "Choose focused support for the applications, databases, and infrastructure that keep your business running.",
                ActionLabel = "Discuss your needs",
                ActionUrl = "/contact",
                IsPublished = true,
                SortOrder = 20,
                Sections =
                [
                    new SitePageSection
                    {
                        Heading = "Production Support",
                        Body = "Application and production incident investigation, communication, and follow-up.",
                        Icon = "support_agent",
                        BulletPoints = "Incident management\nRoot cause analysis\nApplication monitoring\nSLA reporting",
                        ActionLabel = "Ask about production support",
                        ActionUrl = "/contact",
                        IsPublished = true,
                        SortOrder = 0
                    },
                    new SitePageSection
                    {
                        Heading = "SQL Server",
                        Body = "Practical help diagnosing database reliability and performance issues.",
                        Icon = "storage",
                        BulletPoints = "Performance tuning\nDeadlock analysis\nIndex review\nBackup and recovery planning",
                        ActionLabel = "Ask about SQL Server support",
                        ActionUrl = "/contact",
                        IsPublished = true,
                        SortOrder = 1
                    },
                    new SitePageSection
                    {
                        Heading = "Cloud and Azure",
                        Body = "Operational support for cloud-hosted applications and infrastructure.",
                        Icon = "cloud",
                        BulletPoints = "Azure App Service\nAzure SQL\nApplication Insights\nAzure Monitor",
                        ActionLabel = "Ask about cloud support",
                        ActionUrl = "/contact",
                        IsPublished = true,
                        SortOrder = 2
                    },
                    new SitePageSection
                    {
                        Heading = "DevOps",
                        Body = "Support for safer, more repeatable software delivery and release operations.",
                        Icon = "settings",
                        BulletPoints = "CI/CD pipelines\nDeployment automation\nRelease support\nOperational handover",
                        ActionLabel = "Ask about DevOps",
                        ActionUrl = "/contact",
                        IsPublished = true,
                        SortOrder = 3
                    }
                ]
            },
            new SitePage
            {
                Slug = "contact",
                Title = "Talk with our support team",
                Subtitle = "Tell us about your systems, challenges, and support needs.",
                Body = "Share a few details using the form and we will follow up using your preferred contact information.",
                IsPublished = true,
                SortOrder = 30,
                Sections =
                [
                    new SitePageSection
                    {
                        Heading = "Helpful details to include",
                        Body = "A little context helps us understand your request.",
                        BulletPoints = "The application or service involved\nThe impact and urgency\nAny relevant error message or recent change",
                        IsPublished = true,
                        SortOrder = 0
                    }
                ]
            }
        };

        var newPages = pages.Where(page => !existingSlugs.Contains(page.Slug)).ToArray();
        if (newPages.Length == 0)
        {
            return;
        }

        context.SitePages.AddRange(newPages);
        await context.SaveChangesAsync();
    }

    private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string firstName,
        string lastName,
        string email,
        string password,
        string role)
    {
        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser != null)
            return;

        var user = new ApplicationUser
        {
            FirstName = firstName,
            LastName = lastName,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = true,
            CreatedOn = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"Could not create user {email}: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                roleResult.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"Could not assign role {role} to {email}: {errors}");
        }
    }
}



// using BCrypt.Net;
// using Microsoft.EntityFrameworkCore;
// using SupportOps.Domain.Entities;

// namespace SupportOps.Infrastructure.Data;

// public static class DbSeeder
// {
//     public static async Task SeedAsync(SupportOpsDbContext context)
//     {
//         await context.Database.MigrateAsync();

//         // if (await context.Users.AnyAsync())
//         //     return;

//         if (!await context.Users.AnyAsync(x => x.Role == "Admin"))
//         {
//             var admin = new User
//             {
//                 FirstName = "Ishwor",
//                 LastName = "Admin",
//                 Email = "admin@supportops.com",
//                 PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
//                 Role = "Admin",
//                 IsActive = true
//             };

//             context.Users.Add(admin);
//         }

//         if (!await context.Users.AnyAsync(x => x.Role == "Customer"))
//         {
//             var customer = new User
//             {
//                 FirstName = "John",
//                 LastName = "Doe",
//                 Email = "john.doe@supportops.com",
//                 PasswordHash = BCrypt.Net.BCrypt.HashPassword("Customer@123"),
//                 Role = "Customer",
//                 IsActive = true
//             };
//             context.Users.Add(customer);
//         }

//         if (!await context.Users.AnyAsync(x => x.Role == "SupportAgent"))
//         {
//             var supportAgent = new User
//             {
//                 FirstName = "Jane",
//                 LastName = "Smith",
//                 Email = "jane.smith@supportops.com",
//                 PasswordHash = BCrypt.Net.BCrypt.HashPassword("SupportAgent@123"),
//                 Role = "SupportAgent",
//                 IsActive = true
//             };
//             context.Users.Add(supportAgent);

//         }

//         await context.SaveChangesAsync();



//     }
// }