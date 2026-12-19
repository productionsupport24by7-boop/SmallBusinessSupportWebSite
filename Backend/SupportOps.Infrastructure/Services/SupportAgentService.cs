
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.Users;
using SupportOps.Application.Interfaces;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Infrastructure.Services;

public class SupportAgentService : ISupportAgentService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SupportOpsDbContext _dbContext;
    private readonly ICurrentOrganizationContext _organizationContext;

    public SupportAgentService(
        UserManager<ApplicationUser> userManager,
        SupportOpsDbContext dbContext,
        ICurrentOrganizationContext organizationContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _organizationContext = organizationContext;
    }

    public async Task<List<SupportAgentResponse>>
        GetAllSupportAgentsAsync()
    {
        if (_organizationContext.OrganizationId is not int organizationId)
        {
            return [];
        }

        return await (
            from membership in _dbContext.OrganizationUsers.AsNoTracking()
            join user in _dbContext.Users.AsNoTracking()
                on membership.UserId equals user.Id
            where membership.OrganizationId == organizationId &&
                  membership.OrganizationRole == "SupportAgent" &&
                  membership.IsActive &&
                  user.IsActive
            select new SupportAgentResponse
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty
            })
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .ToListAsync();
    }

    public async Task<bool> IsSupportAgentAsync(int userId)
    {
        if (_organizationContext.OrganizationId is not int organizationId)
        {
            return false;
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is { IsActive: true } &&
               await _dbContext.OrganizationUsers.AnyAsync(
                   membership => membership.UserId == userId &&
                                 membership.OrganizationId == organizationId &&
                                 membership.OrganizationRole == "SupportAgent" &&
                                 membership.IsActive);
    }
}
