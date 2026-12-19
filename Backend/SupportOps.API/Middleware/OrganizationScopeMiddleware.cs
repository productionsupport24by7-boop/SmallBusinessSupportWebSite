using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;

namespace SupportOps.API.Middleware;

public sealed class OrganizationScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        SupportOpsDbContext dbContext,
        ICurrentOrganizationContext organizationContext)
    {
        var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (context.User.Identity?.IsAuthenticated == true &&
            int.TryParse(userIdValue, out var userId))
        {
            var membership = await dbContext.OrganizationUsers
                .AsNoTracking()
                .Where(user => user.UserId == userId &&
                               user.IsActive &&
                               user.Organization.Status == "Active")
                .Select(user => new
                {
                    user.OrganizationId,
                    user.OrganizationRole
                })
                .SingleOrDefaultAsync(context.RequestAborted);
            var role = context.User.IsInRole(OrganizationRoles.PlatformAdmin)
                ? OrganizationRoles.PlatformAdmin
                : membership?.OrganizationRole;

            organizationContext.Set(
                userId,
                membership?.OrganizationId,
                role);
        }

        await next(context);
    }
}
