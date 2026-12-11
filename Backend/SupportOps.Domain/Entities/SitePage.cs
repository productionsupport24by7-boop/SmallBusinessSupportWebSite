namespace SupportOps.Domain.Entities;

public class SitePage
{
    public int Id { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Subtitle { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? ActionLabel { get; set; }

    public string? ActionUrl { get; set; }

    public bool IsPublished { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedOn { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<SitePageSection> Sections { get; set; } = new List<SitePageSection>();
}
