namespace SupportOps.Domain.Entities;

public sealed class Organization
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string Status { get; set; } = "Active";
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string TimeZone { get; set; } = "UTC";
    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedOn { get; set; } = DateTimeOffset.UtcNow;
}
