using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportOps.Application.DTOs.Organizations;
using SupportOps.Application.DTOs.Tickets;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Tests;

[Trait("Category", "Integration")]
public sealed class OrganizationTenantIsolationTests : IAsyncLifetime
{
    private TenantApiFactory _factory = null!;

    public async Task InitializeAsync()
    {
        _factory = new TenantApiFactory(Guid.NewGuid().ToString());
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        await SeedAsync(dbContext);
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task TicketReadsAndCreationStayWithinAuthenticatedMembership()
    {
        using var customerClient = CreateClient(userId: 2, role: "Customer");

        var myTicketsResponse = await customerClient.GetAsync("/api/tickets/my");
        Assert.Equal(HttpStatusCode.OK, myTicketsResponse.StatusCode);
        var myTickets = await myTicketsResponse.Content.ReadFromJsonAsync<List<TicketResponse>>();
        Assert.NotNull(myTickets);
        Assert.Equal([101], myTickets.Select(ticket => ticket.Id));

        using (var queueSeedScope = _factory.Services.CreateScope())
        {
            var queueSeedContext = queueSeedScope.ServiceProvider
                .GetRequiredService<SupportOpsDbContext>();
            queueSeedContext.Tickets.Add(new Ticket
            {
                Id = 104,
                TicketNumber = "TENANT-A-104",
                CustomerId = 2,
                OrganizationId = 1,
                Title = "Tenant A second ticket",
                Description = "A second ticket for pagination.",
                Category = "Technical"
            });
            await queueSeedContext.SaveChangesAsync();
        }

        var queueResponse = await customerClient.GetAsync(
            "/api/tickets/queue?pageNumber=1&pageSize=1&search=Tenant%20A&sortBy=ticketNumber&sortDirection=asc");
        Assert.Equal(HttpStatusCode.OK, queueResponse.StatusCode);
        var queue = await queueResponse.Content.ReadFromJsonAsync<PagedResult<TicketResponse>>();
        Assert.NotNull(queue);
        Assert.Equal(2, queue.TotalCount);
        Assert.Equal(2, queue.TotalPages);
        Assert.Equal(101, Assert.Single(queue.Items).Id);

        var secondQueuePage = await customerClient.GetAsync(
            "/api/tickets/queue?pageNumber=2&pageSize=1&search=Tenant%20A&sortBy=ticketNumber&sortDirection=asc");
        Assert.Equal(HttpStatusCode.OK, secondQueuePage.StatusCode);
        var secondPage =
            await secondQueuePage.Content.ReadFromJsonAsync<PagedResult<TicketResponse>>();
        Assert.NotNull(secondPage);
        Assert.Equal(104, Assert.Single(secondPage.Items).Id);

        var crossOrganizationQueue = await customerClient.GetAsync(
            "/api/tickets/queue?search=Tenant%20B");
        Assert.Equal(HttpStatusCode.OK, crossOrganizationQueue.StatusCode);
        var emptyQueue =
            await crossOrganizationQueue.Content.ReadFromJsonAsync<PagedResult<TicketResponse>>();
        Assert.NotNull(emptyQueue);
        Assert.Empty(emptyQueue.Items);

        var crossOrganizationTicket = await customerClient.GetAsync("/api/tickets/102");
        Assert.Equal(HttpStatusCode.NotFound, crossOrganizationTicket.StatusCode);

        var unassignedLegacyTicket = await customerClient.GetAsync("/api/tickets/103");
        Assert.Equal(HttpStatusCode.NotFound, unassignedLegacyTicket.StatusCode);

        var createResponse = await customerClient.PostAsJsonAsync(
            "/api/tickets",
            new
            {
                title = "A new tenant ticket",
                description = "This ticket belongs to the authenticated tenant.",
                priority = "Medium",
                category = "Technical",
                organizationId = 2
            });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
        var createdTicket = await dbContext.Tickets.SingleAsync(
            ticket => ticket.Title == "A new tenant ticket");
        Assert.Equal(1, createdTicket.OrganizationId);
    }

    [Fact]
    public async Task PlatformAdminCanReadCrossOrganizationAndUnassignedTickets()
    {
        using var platformClient = CreateClient(userId: 1, role: OrganizationRoles.PlatformAdmin);

        var ticketsResponse = await platformClient.GetAsync("/api/tickets/my");
        Assert.Equal(HttpStatusCode.OK, ticketsResponse.StatusCode);
        var tickets = await ticketsResponse.Content.ReadFromJsonAsync<List<TicketResponse>>();
        Assert.NotNull(tickets);
        Assert.Equal([101, 102, 103], tickets.Select(ticket => ticket.Id).Order());

        var crossOrganizationTicket = await platformClient.GetAsync("/api/tickets/102");
        Assert.Equal(HttpStatusCode.OK, crossOrganizationTicket.StatusCode);

        var unassignedLegacyTicket = await platformClient.GetAsync("/api/tickets/103");
        Assert.Equal(HttpStatusCode.OK, unassignedLegacyTicket.StatusCode);

        var unassignedTicketActivities = await platformClient.GetAsync("/api/tickets/103/activities");
        Assert.Equal(HttpStatusCode.OK, unassignedTicketActivities.StatusCode);

        var unassignedTicketNotes = await platformClient.GetAsync("/api/tickets/103/notes");
        Assert.Equal(HttpStatusCode.OK, unassignedTicketNotes.StatusCode);
    }

    [Fact]
    public async Task TicketUpdatesEnforceTransitionsAndRejectStaleRowVersions()
    {
        using var managerClient = CreateClient(userId: 5, role: "OrganizationAdmin");

        var closeResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/101",
            new UpdateTicketRequest
            {
                Status = "Closed",
                RowVersion = [1]
            });
        Assert.Equal(HttpStatusCode.NoContent, closeResponse.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var ticket = await dbContext.Tickets.SingleAsync(item => item.Id == 101);
            ticket.RowVersion = [2];
            await dbContext.SaveChangesAsync();
        }

        var staleUpdateResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/101",
            new UpdateTicketRequest
            {
                Title = "A stale update attempt",
                RowVersion = [1]
            });
        Assert.Equal(HttpStatusCode.Conflict, staleUpdateResponse.StatusCode);

        var invalidTransitionResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/101",
            new UpdateTicketRequest
            {
                Status = "Open",
                RowVersion = [2]
            });
        Assert.Equal(HttpStatusCode.BadRequest, invalidTransitionResponse.StatusCode);
    }

    [Fact]
    public async Task TicketAssignmentValidatesTenantAgentMembershipAndRowVersion()
    {
        using var managerClient = CreateClient(userId: 5, role: "OrganizationAdmin");

        var assignmentResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/101/assign",
            new { assignedToUserId = 6, rowVersion = new byte[] { 1 } });
        Assert.Equal(HttpStatusCode.NoContent, assignmentResponse.StatusCode);

        var crossTenantAgentResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/101/assign",
            new { assignedToUserId = 7, rowVersion = new byte[] { 1 } });
        Assert.Equal(HttpStatusCode.BadRequest, crossTenantAgentResponse.StatusCode);

        var crossTenantTicketResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/102/assign",
            new { assignedToUserId = 6, rowVersion = new byte[] { 1 } });
        Assert.Equal(HttpStatusCode.NotFound, crossTenantTicketResponse.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var ticket = await dbContext.Tickets.SingleAsync(item => item.Id == 101);
            Assert.Equal(6, ticket.AssignedToUserId);
            ticket.RowVersion = [2];
            await dbContext.SaveChangesAsync();
        }

        var staleAssignmentResponse = await managerClient.PutAsJsonAsync(
            "/api/tickets/101/assign",
            new { assignedToUserId = 8, rowVersion = new byte[] { 1 } });
        Assert.Equal(HttpStatusCode.Conflict, staleAssignmentResponse.StatusCode);
    }

    [Fact]
    public async Task CustomerInvitationCreatesMembershipAndCanOnlyBeAcceptedOnce()
    {
        using var managerClient = CreateClient(userId: 5, role: "OrganizationAdmin");
        var invitationResponse = await managerClient.PostAsJsonAsync(
            "/api/organizations/1/invitations",
            new CreateCustomerInvitationRequest { Email = "invited@example.test" });
        Assert.Equal(HttpStatusCode.Created, invitationResponse.StatusCode);
        var invitationResult =
            await invitationResponse.Content.ReadFromJsonAsync<CustomerInvitationResponse>();
        Assert.NotNull(invitationResult);
        Assert.Equal("Pending", invitationResult.Status);
        Assert.InRange(
            invitationResult.ExpiresOn - invitationResult.CreatedOn,
            TimeSpan.FromDays(7) - TimeSpan.FromSeconds(2),
            TimeSpan.FromDays(7) + TimeSpan.FromSeconds(2));

        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var invitation = await dbContext.CustomerInvitations.SingleAsync();
            var outboxEmail = await dbContext.EmailOutbox.SingleAsync();
            token = Regex.Match(outboxEmail.Body, @"token=([^""&]+)").Groups[1].Value;
            Assert.NotEmpty(token);
            Assert.NotEqual(token, invitation.TokenHash);
        }

        var acceptanceRequest = new AcceptCustomerInvitationRequest
        {
            Token = token,
            FirstName = "Invited",
            LastName = "Customer",
            Password = "Invitation@12345"
        };
        var acceptanceResponse = await managerClient.PostAsJsonAsync(
            "/api/invitations/accept",
            acceptanceRequest);
        Assert.Equal(HttpStatusCode.OK, acceptanceResponse.StatusCode);

        var repeatedAcceptance = await managerClient.PostAsJsonAsync(
            "/api/invitations/accept",
            acceptanceRequest);
        Assert.Equal(HttpStatusCode.BadRequest, repeatedAcceptance.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
        var invitedUser = await verifyDbContext.Users.SingleAsync(
            user => user.Email == "invited@example.test");
        var membership = await verifyDbContext.OrganizationUsers.SingleAsync(
            item => item.UserId == invitedUser.Id);
        Assert.Equal(1, membership.OrganizationId);
        Assert.Equal(OrganizationRoles.Customer, membership.OrganizationRole);

        var expiredInvitationResponse = await managerClient.PostAsJsonAsync(
            "/api/organizations/1/invitations",
            new CreateCustomerInvitationRequest { Email = "expired@example.test" });
        Assert.Equal(HttpStatusCode.Created, expiredInvitationResponse.StatusCode);

        string expiredToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var invitation = await dbContext.CustomerInvitations.SingleAsync(
                item => item.NormalizedEmail == "EXPIRED@EXAMPLE.TEST");
            invitation.ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(-1);
            await dbContext.SaveChangesAsync();

            var outboxEmail = await dbContext.EmailOutbox.SingleAsync(
                email => email.ToEmail == "expired@example.test");
            expiredToken = Regex.Match(outboxEmail.Body, @"token=([^""&]+)").Groups[1].Value;
        }

        var expiredAcceptance = await managerClient.PostAsJsonAsync(
            "/api/invitations/accept",
            new AcceptCustomerInvitationRequest
            {
                Token = expiredToken,
                FirstName = "Expired",
                LastName = "Customer",
                Password = "Invitation@12345"
            });
        Assert.Equal(HttpStatusCode.BadRequest, expiredAcceptance.StatusCode);
    }

    [Fact]
    public async Task CustomerInvitationReactivatesAnExistingInactiveMembership()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var membership = await dbContext.OrganizationUsers.SingleAsync(
                item => item.UserId == 2);
            membership.IsActive = false;
            await dbContext.SaveChangesAsync();
        }

        using var managerClient = CreateClient(userId: 5, role: "OrganizationAdmin");
        var invitationResponse = await managerClient.PostAsJsonAsync(
            "/api/organizations/1/invitations",
            new CreateCustomerInvitationRequest { Email = "tenant-customer@example.test" });
        Assert.Equal(HttpStatusCode.Created, invitationResponse.StatusCode);

        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var outboxEmail = await dbContext.EmailOutbox.SingleAsync(
                email => email.ToEmail == "tenant-customer@example.test");
            token = Regex.Match(outboxEmail.Body, @"token=([^""&]+)").Groups[1].Value;
            Assert.NotEmpty(token);
        }

        var acceptanceResponse = await managerClient.PostAsJsonAsync(
            "/api/invitations/accept",
            new AcceptCustomerInvitationRequest
            {
                Token = token,
                FirstName = "Tenant",
                LastName = "Customer",
                Password = "Invitation@12345"
            });
        Assert.Equal(HttpStatusCode.OK, acceptanceResponse.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDbContext = verifyScope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
        var reactivatedMembership = await verifyDbContext.OrganizationUsers.SingleAsync(
            item => item.UserId == 2);
        Assert.Equal(1, reactivatedMembership.OrganizationId);
        Assert.Equal("Customer", reactivatedMembership.OrganizationRole);
        Assert.True(reactivatedMembership.IsActive);
    }

    [Fact]
    public async Task OrganizationAdminCanManageServiceAgreementsWithoutCrossTenantAccess()
    {
        using var managerClient = CreateClient(userId: 5, role: "OrganizationAdmin");
        var createRequest = new SaveServiceAgreementRequest
        {
            Name = "Standard support",
            Description = "Business-hours application and database support.",
            EffectiveFrom = DateTimeOffset.UtcNow.Date,
            EffectiveTo = DateTimeOffset.UtcNow.Date.AddYears(1),
            Status = "Active",
            SupportHours = "Monday-Friday, 09:00-17:00 UTC"
        };

        var createResponse = await managerClient.PostAsJsonAsync(
            "/api/organizations/1/service-agreements",
            createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var agreement =
            await createResponse.Content.ReadFromJsonAsync<ServiceAgreementResponse>();
        Assert.NotNull(agreement);

        var getResponse = await managerClient.GetAsync(
            $"/api/organizations/1/service-agreements/{agreement.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var crossTenantResponse = await managerClient.GetAsync(
            $"/api/organizations/2/service-agreements/{agreement.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);

        createRequest.Name = "Enhanced support";
        var updateResponse = await managerClient.PutAsJsonAsync(
            $"/api/organizations/1/service-agreements/{agreement.Id}",
            createRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var cancelResponse = await managerClient.DeleteAsync(
            $"/api/organizations/1/service-agreements/{agreement.Id}");
        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);
    }

    [Fact]
    public async Task OrganizationAdminCanManageOnlyTheirOrganization()
    {
        using var platformClient = CreateClient(userId: 1, role: "PlatformAdmin");
        var firstOrganizationResponse = await platformClient.PostAsJsonAsync(
            "/api/organizations",
            CreateOrganization("Tenant One", "tenant-one"));
        Assert.Equal(HttpStatusCode.Created, firstOrganizationResponse.StatusCode);
        var firstOrganization =
            await firstOrganizationResponse.Content.ReadFromJsonAsync<OrganizationResponse>();
        Assert.NotNull(firstOrganization);

        var secondOrganizationResponse = await platformClient.PostAsJsonAsync(
            "/api/organizations",
            CreateOrganization("Tenant Two", "tenant-two"));
        Assert.Equal(HttpStatusCode.Created, secondOrganizationResponse.StatusCode);
        var secondOrganization =
            await secondOrganizationResponse.Content.ReadFromJsonAsync<OrganizationResponse>();
        Assert.NotNull(secondOrganization);

        var addMemberResponse = await platformClient.PostAsJsonAsync(
            $"/api/organizations/{firstOrganization.Id}/members",
            new SetOrganizationMemberRequest
            {
                UserId = 3,
                OrganizationRole = "OrganizationAdmin"
            });
        Assert.Equal(HttpStatusCode.OK, addMemberResponse.StatusCode);

        using var organizationAdminClient = CreateClient(userId: 3, role: "OrganizationAdmin");
        var updateOwnOrganization = await organizationAdminClient.PutAsJsonAsync(
            $"/api/organizations/{firstOrganization.Id}",
            CreateOrganization("Renamed Tenant", "renamed-tenant"));
        Assert.Equal(HttpStatusCode.OK, updateOwnOrganization.StatusCode);

        var readOtherOrganization = await organizationAdminClient.GetAsync(
            $"/api/organizations/{secondOrganization.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, readOtherOrganization.StatusCode);

        var lastAdminRemoval = await organizationAdminClient.DeleteAsync(
            $"/api/organizations/{firstOrganization.Id}/members/3");
        Assert.Equal(HttpStatusCode.Conflict, lastAdminRemoval.StatusCode);

        var auditResponse = await organizationAdminClient.GetAsync(
            $"/api/organizations/{firstOrganization.Id}/audit");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        var audit = await auditResponse.Content.ReadFromJsonAsync<List<OrganizationAuditResponse>>();
        Assert.NotNull(audit);
        Assert.Contains(audit, item => item.Action == "OrganizationUpdated");
    }

    [Fact]
    public async Task RegisteredCustomerCanCreateAndReadTicketsInDefaultOrganization()
    {
        using var client = _factory.CreateClient();
        var registrationResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                firstName = "New",
                lastName = "Customer",
                email = "new.customer@example.test",
                password = "Customer@123",
                confirmPassword = "Customer@123"
            });
        Assert.Equal(HttpStatusCode.Created, registrationResponse.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
        var customer = await dbContext.Users.SingleAsync(
            user => user.Email == "new.customer@example.test");
        var membership = await dbContext.OrganizationUsers.SingleAsync(
            item => item.UserId == customer.Id);
        Assert.Equal(OrganizationDefaults.Slug, await dbContext.Organizations
            .Where(organization => organization.Id == membership.OrganizationId)
            .Select(organization => organization.Slug)
            .SingleAsync());
        Assert.Equal("Customer", membership.OrganizationRole);

        client.DefaultRequestHeaders.Add("X-Test-UserId", customer.Id.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Role", "Customer");
        var initialTickets = await client.GetAsync("/api/tickets/my");
        Assert.Equal(HttpStatusCode.OK, initialTickets.StatusCode);

        var createResponse = await client.PostAsJsonAsync(
            "/api/tickets",
            new
            {
                title = "Ticket created after registration",
                description = "A registered customer can submit this ticket.",
                priority = "Medium",
                category = "Technical"
            });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var ticketsResponse = await client.GetAsync("/api/tickets/my");
        Assert.Equal(HttpStatusCode.OK, ticketsResponse.StatusCode);
        var tickets = await ticketsResponse.Content.ReadFromJsonAsync<List<TicketResponse>>();
        Assert.NotNull(tickets);
        Assert.Single(tickets);
    }

    private HttpClient CreateClient(int userId, string role)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    private static CreateOrganizationRequest CreateOrganization(string name, string slug) => new()
    {
        Name = name,
        Slug = slug,
        TimeZone = "UTC"
    };

    private static async Task SeedAsync(SupportOpsDbContext dbContext)
    {
        dbContext.Users.AddRange(
            new ApplicationUser
            {
                Id = 1,
                UserName = "platform-admin",
                NormalizedUserName = "PLATFORM-ADMIN",
                Email = "platform-admin@example.test",
                NormalizedEmail = "PLATFORM-ADMIN@EXAMPLE.TEST",
                SecurityStamp = "platform-admin-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 2,
                UserName = "tenant-customer",
                NormalizedUserName = "TENANT-CUSTOMER",
                Email = "tenant-customer@example.test",
                NormalizedEmail = "TENANT-CUSTOMER@EXAMPLE.TEST",
                SecurityStamp = "customer-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 3,
                UserName = "tenant-admin",
                NormalizedUserName = "TENANT-ADMIN",
                Email = "tenant-admin@example.test",
                NormalizedEmail = "TENANT-ADMIN@EXAMPLE.TEST",
                SecurityStamp = "tenant-admin-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 4,
                UserName = "other-customer",
                NormalizedUserName = "OTHER-CUSTOMER",
                Email = "other-customer@example.test",
                NormalizedEmail = "OTHER-CUSTOMER@EXAMPLE.TEST",
                SecurityStamp = "other-customer-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 5,
                UserName = "tenant-manager",
                NormalizedUserName = "TENANT-MANAGER",
                Email = "tenant-manager@example.test",
                NormalizedEmail = "TENANT-MANAGER@EXAMPLE.TEST",
                SecurityStamp = "manager-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 6,
                UserName = "tenant-agent-one",
                NormalizedUserName = "TENANT-AGENT-ONE",
                Email = "agent-one@example.test",
                NormalizedEmail = "AGENT-ONE@EXAMPLE.TEST",
                SecurityStamp = "agent-one-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 7,
                UserName = "other-tenant-agent",
                NormalizedUserName = "OTHER-TENANT-AGENT",
                Email = "agent-other@example.test",
                NormalizedEmail = "AGENT-OTHER@EXAMPLE.TEST",
                SecurityStamp = "agent-other-stamp",
                IsActive = true
            },
            new ApplicationUser
            {
                Id = 8,
                UserName = "tenant-agent-two",
                NormalizedUserName = "TENANT-AGENT-TWO",
                Email = "agent-two@example.test",
                NormalizedEmail = "AGENT-TWO@EXAMPLE.TEST",
                SecurityStamp = "agent-two-stamp",
                IsActive = true
            });
        dbContext.Roles.AddRange(new IdentityRole<int>
        {
            Id = 1,
            Name = "PlatformAdmin",
            NormalizedName = "PLATFORMADMIN",
            ConcurrencyStamp = "platform-admin-role"
        }, new IdentityRole<int>
        {
            Id = 2,
            Name = "Customer",
            NormalizedName = "CUSTOMER",
            ConcurrencyStamp = "customer-role"
        });
        dbContext.EmailTemplates.Add(new EmailTemplate
        {
            Id = 1,
            TemplateCode = "CUSTOMER_INVITATION",
            Subject = "Join {{OrganizationName}}",
            Body = "<a href=\"{{InvitationUrl}}\">Accept invitation</a>",
            IsActive = true
        });
        dbContext.UserRoles.Add(new IdentityUserRole<int> { UserId = 1, RoleId = 1 });
        dbContext.Organizations.AddRange(
            new Organization { Id = 1, Name = "Tenant A", Slug = "tenant-a" },
            new Organization { Id = 2, Name = "Tenant B", Slug = "tenant-b" },
            new Organization
            {
                Id = 3,
                Name = OrganizationDefaults.Name,
                Slug = OrganizationDefaults.Slug
            });
        dbContext.OrganizationUsers.AddRange(
            new OrganizationUser
            {
                OrganizationId = 1,
                UserId = 2,
                OrganizationRole = "Customer",
                IsActive = true
            },
            new OrganizationUser
            {
                OrganizationId = 2,
                UserId = 4,
                OrganizationRole = "Customer",
                IsActive = true
            },
            new OrganizationUser
            {
                OrganizationId = 1,
                UserId = 5,
                OrganizationRole = "OrganizationAdmin",
                IsActive = true
            },
            new OrganizationUser
            {
                OrganizationId = 1,
                UserId = 6,
                OrganizationRole = "SupportAgent",
                IsActive = true
            },
            new OrganizationUser
            {
                OrganizationId = 2,
                UserId = 7,
                OrganizationRole = "SupportAgent",
                IsActive = true
            },
            new OrganizationUser
            {
                OrganizationId = 1,
                UserId = 8,
                OrganizationRole = "SupportAgent",
                IsActive = true
            });
        dbContext.Tickets.AddRange(
            new Ticket
            {
                Id = 101,
                TicketNumber = "TENANT-A-101",
                CustomerId = 2,
                OrganizationId = 1,
                Title = "Tenant A ticket",
                Description = "Tenant A content",
                Category = "Technical",
                RowVersion = [1]
            },
            new Ticket
            {
                Id = 102,
                TicketNumber = "TENANT-B-102",
                CustomerId = 2,
                OrganizationId = 2,
                Title = "Tenant B ticket",
                Description = "Tenant B content",
                Category = "Technical"
            },
            new Ticket
            {
                Id = 103,
                TicketNumber = "LEGACY-103",
                CustomerId = 2,
                OrganizationId = null,
                Title = "Unassigned legacy ticket",
                Description = "Legacy ticket without verified tenant mapping",
                Category = "Technical"
            });
        await dbContext.SaveChangesAsync();
    }

    private sealed class TenantApiFactory(string databaseName) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Server=(localdb)\\MSSQLLocalDB;Database=SupportOpsTests;Trusted_Connection=True",
                    ["Jwt:Key"] = "SupportOps-Test-Key-With-More-Than-32-Characters",
                    ["Jwt:Issuer"] = "SupportOps.Tests",
                    ["Jwt:Audience"] = "SupportOps.Tests",
                    ["Jwt:ExpiryMinutes"] = "60",
                    ["Frontend:BaseUrl"] = "http://localhost:4200"
                });
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<SupportOpsDbContext>();
                services.RemoveAll<DbContextOptions<SupportOpsDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<SupportOpsDbContext>>();
                services.AddDbContext<SupportOpsDbContext>(
                    options => options.UseInMemoryDatabase(databaseName));
                services.RemoveAll<IHostedService>();
                services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "TenantTest";
                        options.DefaultChallengeScheme = "TenantTest";
                        options.DefaultForbidScheme = "TenantTest";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TenantTestAuthHandler>(
                        "TenantTest",
                        _ => { });
            });
        }
    }

    private sealed class TenantTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var userId = Request.Headers["X-Test-UserId"].FirstOrDefault();
            var role = Request.Headers["X-Test-Role"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(role))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId),
                    new Claim(ClaimTypes.Role, role)
                ],
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
