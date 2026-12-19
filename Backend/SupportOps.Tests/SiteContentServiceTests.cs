using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.SiteContent;
using SupportOps.Domain.Entities;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Services;

namespace SupportOps.Tests;

[Trait("Category", "Unit")]
public sealed class SiteContentServiceTests : IAsyncLifetime
{
    private SupportOpsDbContext _dbContext = null!;
    private SiteContentService _service = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<SupportOpsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new SupportOpsDbContext(options);
        await _dbContext.Database.EnsureCreatedAsync();
        _service = new SiteContentService(_dbContext);
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
    }

    [Fact]
    public async Task PublishedPageReadsExcludeDraftPagesAndSections()
    {
        _dbContext.SitePages.AddRange(
            new SitePage
            {
                Slug = "public-guide",
                Title = "Public guide",
                Body = "Public body",
                IsPublished = true,
                Sections =
                [
                    new SitePageSection
                    {
                        Heading = "Visible",
                        Body = "Visible content",
                        IsPublished = true
                    },
                    new SitePageSection
                    {
                        Heading = "Draft",
                        Body = "Draft content",
                        IsPublished = false
                    }
                ]
            },
            new SitePage
            {
                Slug = "draft-guide",
                Title = "Draft guide",
                Body = "Draft body",
                IsPublished = false
            });
        await _dbContext.SaveChangesAsync();

        var pages = await _service.GetPublishedPagesAsync(CancellationToken.None);

        var page = Assert.Single(pages);
        Assert.Equal("public-guide", page.Slug);
        Assert.Equal("Visible", Assert.Single(page.Sections).Heading);
        Assert.Null(await _service.GetPublishedPageAsync("draft-guide", CancellationToken.None));
    }

    [Fact]
    public async Task CreatePageRejectsReservedSlugAndUnsafeLink()
    {
        var reserved = CreateRequest("tickets");
        var unsafeLink = CreateRequest("new-guide") with
        {
            ActionLabel = "Open",
            ActionUrl = "javascript:alert(1)"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreatePageAsync(reserved, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.CreatePageAsync(unsafeLink, CancellationToken.None));
    }

    [Fact]
    public async Task CreatePageRejectsDuplicateSlugs()
    {
        await _service.CreatePageAsync(CreateRequest("service-guide"), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreatePageAsync(CreateRequest("service-guide"), CancellationToken.None));
    }

    private static CreateSitePageRequest CreateRequest(string slug) => new()
    {
        Slug = slug,
        Title = "Guide",
        Body = "Guide content",
        IsPublished = true
    };
}
