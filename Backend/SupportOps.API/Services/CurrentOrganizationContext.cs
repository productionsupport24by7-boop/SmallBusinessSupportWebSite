using SupportOps.Application.Interfaces;

namespace SupportOps.API.Services;

public sealed class CurrentOrganizationContext : ICurrentOrganizationContext
{
    public int? UserId { get; private set; }
    public int? OrganizationId { get; private set; }
    public string? OrganizationRole { get; private set; }

    public void Set(int userId, int? organizationId, string? organizationRole)
    {
        UserId = userId;
        OrganizationId = organizationId;
        OrganizationRole = organizationRole;
    }
}
