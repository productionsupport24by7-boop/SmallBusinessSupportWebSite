namespace SupportOps.Domain.Entities;

public sealed class CustomerInvitation
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public int InvitedByUserId { get; set; }
    public int? AcceptedByUserId { get; set; }
    public DateTimeOffset CreatedOn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresOn { get; set; }
    public DateTimeOffset? AcceptedOn { get; set; }
    public DateTimeOffset? RevokedOn { get; set; }
}
