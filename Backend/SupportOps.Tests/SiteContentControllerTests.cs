using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportOps.Application.DTOs.SiteContent;
using SupportOps.Domain.Entities;
using SupportOps.Infrastructure.Data;

namespace SupportOps.Tests;

[Trait("Category", "Integration")]
public sealed class SiteContentControllerTests : IAsyncLifetime
{
    private CmsApiFactory _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _factory = new CmsApiFactory(Guid.NewGuid().ToString());
        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task AdminEndpointsRequireAdminRole()
    {
        var anonymousResponse = await _client.GetAsync("/api/site-content/admin");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        _client.DefaultRequestHeaders.Add("X-Test-Role", "Customer");
        var customerResponse = await _client.GetAsync("/api/site-content/admin");
        Assert.Equal(HttpStatusCode.Forbidden, customerResponse.StatusCode);
    }

    [Fact]
    public async Task AdminCanCreatePageAndPublicCanReadPublishedContent()
    {
        _client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");
        var request = new CreateSitePageRequest
        {
            Slug = "customer-onboarding",
            Title = "Customer onboarding",
            Subtitle = "A page subtitle",
            Body = "Page introduction",
            IsPublished = true,
            Sections =
            [
                new SitePageSectionRequest
                {
                    Heading = "Getting started",
                    Body = "First steps",
                    Features = ["Create an account", "Submit a ticket"],
                    IsPublished = true
                }
            ]
        };

        var createResponse = await _client.PostAsJsonAsync("/api/site-content", request);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);
        var createdPage = await createResponse.Content.ReadFromJsonAsync<SitePageResponse>();
        Assert.NotNull(createdPage);
        Assert.Equal("customer-onboarding", createdPage.Slug);
        Assert.Equal(["Create an account", "Submit a ticket"], createdPage.Sections[0].Features);

        var publicResponse = await _client.GetAsync("/api/site-content/customer-onboarding");

        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        var publicPage = await publicResponse.Content.ReadFromJsonAsync<SitePageResponse>();
        Assert.NotNull(publicPage);
        Assert.Equal(createdPage.Id, publicPage.Id);
    }

    [Fact]
    public async Task AdminCanUpdateAndDeleteCustomPageButCannotDeleteBuiltInPage()
    {
        _client.DefaultRequestHeaders.Add("X-Test-Role", "Admin");
        var createResponse = await _client.PostAsJsonAsync(
            "/api/site-content",
            new CreateSitePageRequest
            {
                Slug = "service-policy",
                Title = "Service policy",
                Body = "Original body",
                IsPublished = false
            });
        var createdPage = await createResponse.Content.ReadFromJsonAsync<SitePageResponse>();
        Assert.NotNull(createdPage);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/site-content/{createdPage.Id}",
            new UpdateSitePageRequest
            {
                Slug = "service-policy",
                Title = "Updated service policy",
                Body = "Updated body",
                IsPublished = true
            });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedPage = await updateResponse.Content.ReadFromJsonAsync<SitePageResponse>();
        Assert.NotNull(updatedPage);
        Assert.Equal("Updated service policy", updatedPage.Title);

        int builtInPageId;
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<SupportOpsDbContext>();
            var builtInPage = new SitePage
            {
                Slug = "home",
                Title = "Home",
                Body = "Built-in page",
                IsPublished = true
            };
            dbContext.SitePages.Add(builtInPage);
            await dbContext.SaveChangesAsync();
            builtInPageId = builtInPage.Id;
        }

        var protectedDeleteResponse = await _client.DeleteAsync($"/api/site-content/{builtInPageId}");
        Assert.Equal(HttpStatusCode.BadRequest, protectedDeleteResponse.StatusCode);

        var deleteResponse = await _client.DeleteAsync($"/api/site-content/{createdPage.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        var missingPageResponse = await _client.GetAsync("/api/site-content/service-policy");
        Assert.Equal(HttpStatusCode.NotFound, missingPageResponse.StatusCode);
    }

    private sealed class CmsApiFactory(string databaseName) : WebApplicationFactory<Program>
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
                    ["Jwt:ExpiryMinutes"] = "60"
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
                        options.DefaultAuthenticateScheme = "Test";
                        options.DefaultChallengeScheme = "Test";
                        options.DefaultForbidScheme = "Test";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            });
        }
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var role = Request.Headers["X-Test-Role"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(role))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "test-user"), new Claim(ClaimTypes.Role, role)],
                Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
