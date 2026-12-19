using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.SiteContent;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Entities;
using SupportOps.Infrastructure.Data;

namespace SupportOps.Infrastructure.Services;

public sealed class SiteContentService(SupportOpsDbContext dbContext) : ISiteContentService
{
    private static readonly HashSet<string> ReservedSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        "about",
        "access-denied",
        "admin",
        "change-password",
        "contact",
        "customer",
        "home",
        "login",
        "profile",
        "register",
        "services",
        "tickets"
    };

    private static readonly Regex SlugPattern = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public async Task<IReadOnlyList<SitePageResponse>> GetPublishedPagesAsync(
        CancellationToken cancellationToken)
    {
        var pages = await dbContext.SitePages
            .AsNoTracking()
            .Include(page => page.Sections)
            .Where(page => page.IsPublished)
            .OrderBy(page => page.SortOrder)
            .ThenBy(page => page.Title)
            .ToListAsync(cancellationToken);

        return pages.Select(page => MapPage(page, includeUnpublishedSections: false)).ToList();
    }

    public async Task<SitePageResponse?> GetPublishedPageAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var page = await dbContext.SitePages
            .AsNoTracking()
            .Include(item => item.Sections)
            .SingleOrDefaultAsync(
                item => item.Slug == slug && item.IsPublished,
                cancellationToken);

        return page is null ? null : MapPage(page, includeUnpublishedSections: false);
    }

    public async Task<IReadOnlyList<SitePageResponse>> GetAllPagesAsync(
        CancellationToken cancellationToken)
    {
        var pages = await dbContext.SitePages
            .AsNoTracking()
            .Include(page => page.Sections)
            .OrderBy(page => page.SortOrder)
            .ThenBy(page => page.Title)
            .ToListAsync(cancellationToken);

        return pages.Select(page => MapPage(page, includeUnpublishedSections: true)).ToList();
    }

    public async Task<SitePageResponse?> GetPageByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var page = await dbContext.SitePages
            .AsNoTracking()
            .Include(item => item.Sections)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return page is null ? null : MapPage(page, includeUnpublishedSections: true);
    }

    public async Task<SitePageResponse> CreatePageAsync(
        CreateSitePageRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var slug = NormalizeSlug(request.Slug);
        ValidateSlug(slug);
        ValidatePageContent(
            request.Title,
            request.Subtitle,
            request.Body,
            request.ActionLabel,
            request.ActionUrl);
        ValidateSections(request.Sections);

        if (ReservedSlugs.Contains(slug))
        {
            throw new ArgumentException("This URL is reserved for an application page.");
        }

        if (await dbContext.SitePages.AnyAsync(page => page.Slug == slug, cancellationToken))
        {
            throw new InvalidOperationException("A page with this URL already exists.");
        }

        var now = DateTimeOffset.UtcNow;
        var page = new SitePage
        {
            Slug = slug,
            Title = request.Title.Trim(),
            Subtitle = request.Subtitle?.Trim() ?? string.Empty,
            Body = request.Body.Trim(),
            ActionLabel = NormalizeOptional(request.ActionLabel),
            ActionUrl = NormalizeOptional(request.ActionUrl),
            IsPublished = request.IsPublished,
            SortOrder = request.SortOrder,
            CreatedOn = now,
            UpdatedOn = now,
            Sections = request.Sections.Select(MapSection).ToList()
        };

        dbContext.SitePages.Add(page);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapPage(page, includeUnpublishedSections: true);
    }

    public async Task<SitePageResponse?> UpdatePageAsync(
        int id,
        UpdateSitePageRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var page = await dbContext.SitePages
            .Include(item => item.Sections)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (page is null)
        {
            return null;
        }

        var slug = NormalizeSlug(request.Slug);
        ValidateSlug(slug);
        ValidatePageContent(
            request.Title,
            request.Subtitle,
            request.Body,
            request.ActionLabel,
            request.ActionUrl);
        ValidateSections(request.Sections);

        if (ReservedSlugs.Contains(page.Slug) && !string.Equals(slug, page.Slug, StringComparison.Ordinal))
        {
            throw new ArgumentException("The URL for a built-in page cannot be changed.");
        }

        if (ReservedSlugs.Contains(slug) && !string.Equals(slug, page.Slug, StringComparison.Ordinal))
        {
            throw new ArgumentException("This URL is reserved for an application page.");
        }

        if (await dbContext.SitePages.AnyAsync(
                item => item.Id != id && item.Slug == slug,
                cancellationToken))
        {
            throw new InvalidOperationException("A page with this URL already exists.");
        }

        page.Slug = slug;
        page.Title = request.Title.Trim();
        page.Subtitle = request.Subtitle?.Trim() ?? string.Empty;
        page.Body = request.Body.Trim();
        page.ActionLabel = NormalizeOptional(request.ActionLabel);
        page.ActionUrl = NormalizeOptional(request.ActionUrl);
        page.IsPublished = request.IsPublished;
        page.SortOrder = request.SortOrder;
        page.UpdatedOn = DateTimeOffset.UtcNow;
        page.Sections.Clear();

        foreach (var section in request.Sections)
        {
            page.Sections.Add(MapSection(section));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapPage(page, includeUnpublishedSections: true);
    }

    public async Task<bool> DeletePageAsync(int id, CancellationToken cancellationToken)
    {
        var page = await dbContext.SitePages
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (page is null)
        {
            return false;
        }

        if (ReservedSlugs.Contains(page.Slug))
        {
            throw new ArgumentException("A built-in page cannot be deleted.");
        }

        dbContext.SitePages.Remove(page);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static SitePageSection MapSection(SitePageSectionRequest section)
    {
        ArgumentNullException.ThrowIfNull(section.Features);
        var features = section.Features
            .Select(feature => feature.Trim())
            .Where(feature => feature.Length > 0)
            .ToArray();

        if (features.Any(feature => feature.Length > 160))
        {
            throw new ArgumentException("Each feature must be 160 characters or fewer.");
        }

        ValidateAction(section.ActionLabel, section.ActionUrl);

        return new SitePageSection
        {
            Heading = section.Heading.Trim(),
            Body = section.Body?.Trim() ?? string.Empty,
            Icon = NormalizeOptional(section.Icon),
            BulletPoints = string.Join('\n', features),
            ActionLabel = NormalizeOptional(section.ActionLabel),
            ActionUrl = NormalizeOptional(section.ActionUrl),
            IsPublished = section.IsPublished,
            SortOrder = section.SortOrder
        };
    }

    private static SitePageResponse MapPage(SitePage page, bool includeUnpublishedSections)
    {
        var sections = page.Sections
            .Where(section => includeUnpublishedSections || section.IsPublished)
            .OrderBy(section => section.SortOrder)
            .ThenBy(section => section.Id)
            .Select(section => new SitePageSectionResponse(
                section.Id,
                section.Heading,
                section.Body,
                section.Icon,
                section.BulletPoints
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                section.ActionLabel,
                section.ActionUrl,
                section.IsPublished,
                section.SortOrder))
            .ToList();

        return new SitePageResponse(
            page.Id,
            page.Slug,
            page.Title,
            page.Subtitle,
            page.Body,
            page.ActionLabel,
            page.ActionUrl,
            page.IsPublished,
            page.SortOrder,
            page.CreatedOn,
            page.UpdatedOn,
            sections);
    }

    private static void ValidateSections(IReadOnlyList<SitePageSectionRequest> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);

        if (sections.Count > 24)
        {
            throw new ArgumentException("A page can have no more than 24 sections.");
        }

        foreach (var section in sections)
        {
            if (section is null ||
                section.Features is null ||
                section.Features.Any(feature => feature is null) ||
                string.IsNullOrWhiteSpace(section.Heading) ||
                section.Heading.Length > 160 ||
                section.Body?.Length > 3000 ||
                section.Icon?.Length > 80 ||
                section.Features.Count > 16)
            {
                throw new ArgumentException("A page section contains invalid content.");
            }

            if (section.Features.Any(feature => feature.Length > 160))
            {
                throw new ArgumentException("Each feature must be 160 characters or fewer.");
            }

            ValidateAction(section.ActionLabel, section.ActionUrl);
        }
    }

    private static void ValidatePageContent(
        string? title,
        string? subtitle,
        string? body,
        string? actionLabel,
        string? actionUrl)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160)
        {
            throw new ArgumentException("A page title is required and must be 160 characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > 6000)
        {
            throw new ArgumentException("Page body content is required and must be 6000 characters or fewer.");
        }

        if (subtitle?.Trim().Length > 400)
        {
            throw new ArgumentException("Page subtitle cannot exceed 400 characters.");
        }

        ValidateAction(actionLabel, actionUrl);
    }

    private static void ValidateAction(string? actionLabel, string? actionUrl)
    {
        if (string.IsNullOrWhiteSpace(actionLabel) != string.IsNullOrWhiteSpace(actionUrl))
        {
            throw new ArgumentException("A link label and URL must be provided together.");
        }

        if (actionLabel?.Trim().Length > 80 || actionUrl?.Trim().Length > 500)
        {
            throw new ArgumentException("Link labels and URLs exceed the allowed length.");
        }

        if (!string.IsNullOrWhiteSpace(actionUrl) && !IsSafeUrl(actionUrl.Trim()))
        {
            throw new ArgumentException("Only local paths and HTTP, HTTPS, mailto, or tel links are allowed.");
        }
    }

    private static bool IsSafeUrl(string url)
    {
        if ((url.StartsWith('/') &&
             !url.StartsWith("//", StringComparison.Ordinal) &&
             !url.Contains('\\') &&
             !url.Any(char.IsControl)) ||
            url.StartsWith('#'))
        {
            return true;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            uri.Scheme is "http" or "https" or "mailto" or "tel";
    }

    private static string NormalizeSlug(string? slug) => slug?.Trim().ToLowerInvariant() ?? string.Empty;

    private static void ValidateSlug(string slug)
    {
        if (slug.Length is < 2 or > 80 || !SlugPattern.IsMatch(slug))
        {
            throw new ArgumentException("Page URLs must use lowercase letters, numbers, and single hyphens.");
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
