namespace SupportOps.Application.DTOs.SiteContent;

/// <summary>Represents a website page and its ordered sections.</summary>
public sealed record SitePageResponse(
    int Id,
    string Slug,
    string Title,
    string Subtitle,
    string Body,
    string? ActionLabel,
    string? ActionUrl,
    bool IsPublished,
    int SortOrder,
    DateTimeOffset CreatedOn,
    DateTimeOffset UpdatedOn,
    IReadOnlyList<SitePageSectionResponse> Sections);
