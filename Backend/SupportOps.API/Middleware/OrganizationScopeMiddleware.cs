using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SupportOps.Application.Interfaces;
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

            organizationContext.Set(
                userId,
                membership?.OrganizationId,
                membership?.OrganizationRole);
        }

        await next(context);
    }
}
