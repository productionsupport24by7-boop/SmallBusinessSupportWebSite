using Microsoft.AspNetCore.Authorization;
using SupportOps.Application.Security;

namespace SupportOps.API.Configuration;

public static class SecurityPolicyConfiguration
{
    public static IServiceCollection AddSupportOpsAuthorization(
        this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            AddRolePolicy(options, SupportOpsPermissions.UsersManage,
                "Admin", "OrganizationAdmin", "PlatformAdmin");
            AddRolePolicy(options, SupportOpsPermissions.OrganizationsManage,
                "Admin", "OrganizationAdmin", "PlatformAdmin");
            AddRolePolicy(options, SupportOpsPermissions.TicketsCreate,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "Customer", "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.TicketsReadOwn,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "Customer", "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.TicketsReadOrganization,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.TicketsAssign,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.TicketsUpdate,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.NotesCreatePublic,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "Customer", "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.NotesCreateInternal,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.AttachmentsUpload,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "Customer", "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.AttachmentsDownload,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "Customer", "SupportAgent", "SupportLead");
            AddRolePolicy(options, SupportOpsPermissions.ReportsView,
                "Admin", "OrganizationAdmin", "PlatformAdmin",
                "SupportLead");
        });

        return services;
    }

    private static void AddRolePolicy(
        AuthorizationOptions options,
        string policyName,
        params string[] roles)
    {
        options.AddPolicy(policyName, policy =>
            policy.RequireAuthenticatedUser()
                  .RequireRole(roles));
    }
}
