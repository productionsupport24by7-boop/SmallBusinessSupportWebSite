namespace SupportOps.Domain.Entities;

public sealed class OrganizationUser
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int UserId { get; set; }
    public string OrganizationRole { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset JoinedOn { get; set; } = DateTimeOffset.UtcNow;
    public Organization Organization { get; set; } = null!;
}
