namespace SupportOps.Application.Interfaces;

public interface ICurrentOrganizationContext
{
    int? UserId { get; }
    int? OrganizationId { get; }
    string? OrganizationRole { get; }

    void Set(int userId, int? organizationId, string? organizationRole);
}
