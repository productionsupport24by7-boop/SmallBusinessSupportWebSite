namespace SupportOps.Application.DTOs.SiteContent;

/// <summary>Represents a public or editable website page section.</summary>
public sealed record SitePageSectionResponse(
    int Id,
    string Heading,
    string Body,
    string? Icon,
    IReadOnlyList<string> Features,
    string? ActionLabel,
    string? ActionUrl,
    bool IsPublished,
    int SortOrder);
