using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.Organizations;
using SupportOps.Application.Interfaces;
using SupportOps.Application.Models;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Infrastructure.Services;

public sealed class CustomerInvitationAcceptanceService(
    SupportOpsDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<int>> roleManager) : ICustomerInvitationAcceptanceService
{
    public async Task<RegistrationResult> AcceptAsync(
        AcceptCustomerInvitationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = new RegistrationResult();
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            result.Errors.Add("The invitation is invalid, expired, or has already been used.");
            return result;
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken)
            : null;

        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var now = DateTimeOffset.UtcNow;
        var invitation = await dbContext.CustomerInvitations
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
        if (invitation is null ||
            invitation.AcceptedOn is not null ||
            invitation.RevokedOn is not null ||
            invitation.ExpiresOn <= now)
        {
            result.Errors.Add("The invitation is invalid, expired, or has already been used.");
            return result;
        }

        var organizationIsActive = await dbContext.Organizations.AnyAsync(
            organization => organization.Id == invitation.OrganizationId &&
                            organization.Status == "Active",
            cancellationToken);
        if (!organizationIsActive)
        {
            result.Errors.Add("The invited organization is not active.");
            return result;
        }

        if (!await roleManager.RoleExistsAsync(OrganizationRoles.Customer))
        {
            result.Errors.Add("Customer role is not configured.");
            return result;
        }

        var user = await userManager.FindByEmailAsync(invitation.Email);
        if (user is { IsActive: false })
        {
            result.Errors.Add("This account is inactive. Contact the organization administrator.");
            return result;
        }

        var membership = user is null
            ? null
            : await dbContext.OrganizationUsers.SingleOrDefaultAsync(
                item => item.UserId == user.Id,
                cancellationToken);
        if (membership is { IsActive: true })
        {
            result.Errors.Add("This account already has an active organization membership.");
            return result;
        }

        if (user is null)
        {
            user = new ApplicationUser
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = invitation.Email,
                UserName = invitation.Email,
                EmailConfirmed = true,
                IsActive = true,
                CreatedOn = DateTime.UtcNow
            };
            var createResult = await userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                result.Errors.AddRange(
                    createResult.Errors.Select(error => error.Description));
                return result;
            }
        }

        if (!await userManager.IsInRoleAsync(user, OrganizationRoles.Customer))
        {
            var roleResult = await userManager.AddToRoleAsync(user, OrganizationRoles.Customer);
            if (!roleResult.Succeeded)
            {
                result.Errors.AddRange(
                    roleResult.Errors.Select(error => error.Description));
                return result;
            }
        }

        if (membership is null)
        {
            dbContext.OrganizationUsers.Add(new OrganizationUser
            {
                OrganizationId = invitation.OrganizationId,
                UserId = user.Id,
                OrganizationRole = OrganizationRoles.Customer,
                IsActive = true,
                JoinedOn = now
            });
        }
        else
        {
            membership.OrganizationId = invitation.OrganizationId;
            membership.OrganizationRole = OrganizationRoles.Customer;
            membership.IsActive = true;
            membership.JoinedOn = now;
        }

        invitation.AcceptedOn = now;
        invitation.AcceptedByUserId = user.Id;
        dbContext.OrganizationAuditLogs.Add(new OrganizationAuditLog
        {
            OrganizationId = invitation.OrganizationId,
            ActorUserId = user.Id,
            TargetUserId = user.Id,
            Action = "CustomerInvitationAccepted",
            Details = $"InvitationId={invitation.Id}",
            CreatedOn = now
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        result.Succeeded = true;
        return result;
    }
}
