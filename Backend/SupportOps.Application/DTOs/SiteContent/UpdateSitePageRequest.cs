using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.SiteContent;

/// <summary>Payload for replacing the editable content of a website page.</summary>
public sealed record UpdateSitePageRequest
{
    /// <summary>Unique lowercase URL slug, such as "privacy-policy".</summary>
    [Required, StringLength(80), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public required string Slug { get; init; }

    /// <summary>Page title.</summary>
    [Required, StringLength(160)]
    public required string Title { get; init; }

    /// <summary>Optional page subtitle.</summary>
    [StringLength(400)]
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>Plain-text page introduction.</summary>
    [Required, StringLength(6000)]
    public required string Body { get; init; }

    /// <summary>Optional page-level call-to-action label.</summary>
    [StringLength(80)]
    public string? ActionLabel { get; init; }

    /// <summary>Optional local or safe external call-to-action URL.</summary>
    [StringLength(500)]
    public string? ActionUrl { get; init; }

    /// <summary>Whether the page should be publicly visible.</summary>
    public bool IsPublished { get; init; }

    /// <summary>Display order relative to other published pages.</summary>
    public int SortOrder { get; init; }

    /// <summary>Replacement ordered content sections for this page.</summary>
    [MaxLength(24)]
    public IReadOnlyList<SitePageSectionRequest> Sections { get; init; } =
        Array.Empty<SitePageSectionRequest>();
}
