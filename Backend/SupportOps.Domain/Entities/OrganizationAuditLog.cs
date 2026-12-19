namespace SupportOps.Domain.Entities;

public sealed class OrganizationAuditLog
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int ActorUserId { get; set; }
    public int? TargetUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
    public Organization Organization { get; set; } = null!;
}
