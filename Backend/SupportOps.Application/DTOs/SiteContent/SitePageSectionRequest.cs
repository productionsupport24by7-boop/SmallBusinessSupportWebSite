using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.SiteContent;

/// <summary>Editable content and presentation options for one page section.</summary>
public sealed record SitePageSectionRequest
{
    /// <summary>Section heading shown on the public page.</summary>
    [Required, StringLength(160)]
    public required string Heading { get; init; }

    /// <summary>Plain-text section body.</summary>
    [StringLength(3000)]
    public string Body { get; init; } = string.Empty;

    /// <summary>Optional Material icon name.</summary>
    [StringLength(80)]
    public string? Icon { get; init; }

    /// <summary>Optional bullet points displayed below the body.</summary>
    [MaxLength(16)]
    public IReadOnlyList<string> Features { get; init; } = Array.Empty<string>();

    /// <summary>Optional link label.</summary>
    [StringLength(80)]
    public string? ActionLabel { get; init; }

    /// <summary>Optional local or safe external link.</summary>
    [StringLength(500)]
    public string? ActionUrl { get; init; }

    /// <summary>Display order within the page.</summary>
    public int SortOrder { get; init; }

    /// <summary>Whether this section is visible on the public page.</summary>
    public bool IsPublished { get; init; } = true;
}
