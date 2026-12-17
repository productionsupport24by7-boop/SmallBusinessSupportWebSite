namespace SupportOps.Domain.Enums;

public static class OrganizationRoles
{
    public const string OrganizationAdmin = "OrganizationAdmin";
    public const string Customer = "Customer";
    public const string SupportAgent = "SupportAgent";
    public const string SupportLead = "SupportLead";

    public static bool IsValid(string? role) =>
        role is OrganizationAdmin or Customer or SupportAgent or SupportLead;
}
