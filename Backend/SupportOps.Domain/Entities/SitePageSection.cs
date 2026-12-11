namespace SupportOps.Domain.Entities;

public class SitePageSection
{
    public int Id { get; set; }

    public int SitePageId { get; set; }

    public SitePage SitePage { get; set; } = null!;

    public string Heading { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Icon { get; set; }

    public string BulletPoints { get; set; } = string.Empty;

    public string? ActionLabel { get; set; }

    public string? ActionUrl { get; set; }

    public int SortOrder { get; set; }

    public bool IsPublished { get; set; }
}
