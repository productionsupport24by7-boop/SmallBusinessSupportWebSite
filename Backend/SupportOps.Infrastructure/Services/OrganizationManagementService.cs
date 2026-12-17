using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SupportOps.Application.DTOs.Organizations;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Infrastructure.Services;

public sealed class OrganizationManagementService : IOrganizationManagementService
{
    private static readonly Regex SlugPattern = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex SettingKeyPattern = new(
        "^[a-zA-Z0-9._-]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly SupportOpsDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<OrganizationManagementService> _logger;
    private readonly IEmailNotificationService _emailNotificationService;
    private readonly IConfiguration _configuration;

    public OrganizationManagementService(
        SupportOpsDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ILogger<OrganizationManagementService> logger,
        IEmailNotificationService emailNotificationService,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _logger = logger;
        _emailNotificationService = emailNotificationService;
        _configuration = configuration;
    }

    public async Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync(
        int actorUserId,
        CancellationToken cancellationToken)
    {
        if (await IsPlatformAdministratorAsync(actorUserId))
        {
            return await _dbContext.Organizations
                .AsNoTracking()
                .OrderBy(organization => organization.Name)
                .Select(organization => ToResponse(organization))
                .ToListAsync(cancellationToken);
        }

        return await (
            from membership in _dbContext.OrganizationUsers.AsNoTracking()
            join organization in _dbContext.Organizations.AsNoTracking()
                on membership.OrganizationId equals organization.Id
            where membership.UserId == actorUserId &&
                  membership.IsActive &&
                  organization.Status == "Active"
            orderby organization.Name
            select ToResponse(organization))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationResponse?> GetOrganizationAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanViewAsync(actorUserId, organizationId, cancellationToken);
        var organization = await _dbContext.Organizations
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == organizationId, cancellationToken);
        return organization is null ? null : ToResponse(organization);
    }

    public async Task<OrganizationResponse> CreateOrganizationAsync(
        int actorUserId,
        CreateOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsurePlatformAdministratorAsync(actorUserId);
        ValidateOrganization(request.Name, request.Slug, request.TimeZone);

        var slug = NormalizeSlug(request.Slug);
        if (await _dbContext.Organizations.AnyAsync(
                organization => organization.Slug == slug,
                cancellationToken))
        {
            throw new InvalidOperationException("An organization with this slug already exists.");
        }

        var now = DateTimeOffset.UtcNow;
        var organization = new Organization
        {
            Name = request.Name.Trim(),
            Slug = slug,
            LegalName = NormalizeOptional(request.LegalName),
            ContactEmail = NormalizeOptional(request.ContactEmail),
            ContactPhone = NormalizeOptional(request.ContactPhone),
            TimeZone = request.TimeZone.Trim(),
            Status = "Active",
            CreatedOn = now,
            UpdatedOn = now
        };
        _dbContext.Organizations.Add(organization);
        _dbContext.OrganizationAuditLogs.Add(new OrganizationAuditLog
        {
            Organization = organization,
            ActorUserId = actorUserId,
            Action = "OrganizationCreated",
            Details = $"Slug={slug}",
            CreatedOn = now
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Organization {OrganizationId} created by user {ActorUserId}.",
            organization.Id,
            actorUserId);
        return ToResponse(organization);
    }

    public async Task<OrganizationResponse?> UpdateOrganizationAsync(
        int actorUserId,
        int organizationId,
        UpdateOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var organization = await GetOrganizationForManagerAsync(
            actorUserId,
            organizationId,
            cancellationToken);
        if (organization is null)
        {
            return null;
        }

        ValidateOrganization(request.Name, request.Slug, request.TimeZone);
        var slug = NormalizeSlug(request.Slug);
        if (await _dbContext.Organizations.AnyAsync(
                item => item.Id != organizationId && item.Slug == slug,
                cancellationToken))
        {
            throw new InvalidOperationException("An organization with this slug already exists.");
        }

        organization.Name = request.Name.Trim();
        organization.Slug = slug;
        organization.LegalName = NormalizeOptional(request.LegalName);
        organization.ContactEmail = NormalizeOptional(request.ContactEmail);
        organization.ContactPhone = NormalizeOptional(request.ContactPhone);
        organization.TimeZone = request.TimeZone.Trim();
        organization.UpdatedOn = DateTimeOffset.UtcNow;
        AddAudit(organizationId, actorUserId, "OrganizationUpdated");
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Organization {OrganizationId} updated by user {ActorUserId}.",
            organizationId,
            actorUserId);
        return ToResponse(organization);
    }

    public async Task<OrganizationResponse?> SetOrganizationStatusAsync(
        int actorUserId,
        int organizationId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        await EnsurePlatformAdministratorAsync(actorUserId);
        var organization = await _dbContext.Organizations
            .SingleOrDefaultAsync(item => item.Id == organizationId, cancellationToken);
        if (organization is null)
        {
            return null;
        }

        var status = isActive ? "Active" : "Inactive";
        if (organization.Status == status)
        {
            return ToResponse(organization);
        }

        organization.Status = status;
        organization.UpdatedOn = DateTimeOffset.UtcNow;
        AddAudit(organizationId, actorUserId, isActive ? "OrganizationActivated" : "OrganizationDeactivated");
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "Organization {OrganizationId} changed to {Status} by user {ActorUserId}.",
            organizationId,
            status,
            actorUserId);
        return ToResponse(organization);
    }

    public async Task<IReadOnlyList<OrganizationMemberResponse>> GetMembersAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        return await (
            from membership in _dbContext.OrganizationUsers.AsNoTracking()
            join user in _dbContext.Users.AsNoTracking() on membership.UserId equals user.Id
            where membership.OrganizationId == organizationId
            orderby user.LastName, user.FirstName
            select new OrganizationMemberResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                membership.OrganizationRole,
                membership.IsActive,
                membership.JoinedOn))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationMemberResponse> AddMemberAsync(
        int actorUserId,
        int organizationId,
        SetOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var role = NormalizeRole(request.OrganizationRole);
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || !user.IsActive)
        {
            throw new KeyNotFoundException("The selected user was not found or is inactive.");
        }

        var membership = await _dbContext.OrganizationUsers
            .SingleOrDefaultAsync(item => item.UserId == request.UserId, cancellationToken);
        if (membership is { IsActive: true })
        {
            throw new InvalidOperationException("The user already has an active organization membership.");
        }

        var now = DateTimeOffset.UtcNow;
        if (membership is null)
        {
            membership = new OrganizationUser
            {
                UserId = request.UserId,
                OrganizationId = organizationId,
                OrganizationRole = role,
                IsActive = true,
                JoinedOn = now
            };
            _dbContext.OrganizationUsers.Add(membership);
        }
        else
        {
            membership.OrganizationId = organizationId;
            membership.OrganizationRole = role;
            membership.IsActive = true;
            membership.JoinedOn = now;
        }

        AddAudit(
            organizationId,
            actorUserId,
            "MemberAdded",
            request.UserId,
            $"Role={role}");
        await InvalidateUserSessionsAsync(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "User {TargetUserId} added to organization {OrganizationId} as {OrganizationRole} by {ActorUserId}.",
            user.Id,
            organizationId,
            role,
            actorUserId);
        return ToResponse(membership, user);
    }

    public async Task<OrganizationMemberResponse?> UpdateMemberRoleAsync(
        int actorUserId,
        int organizationId,
        int userId,
        string organizationRole,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var role = NormalizeRole(organizationRole);
        var membership = await _dbContext.OrganizationUsers
            .SingleOrDefaultAsync(
                item => item.OrganizationId == organizationId &&
                        item.UserId == userId &&
                        item.IsActive,
                cancellationToken);
        if (membership is null)
        {
            return null;
        }

        if (membership.OrganizationRole == OrganizationRoles.OrganizationAdmin &&
            role != OrganizationRoles.OrganizationAdmin)
        {
            await EnsureAnotherOrganizationAdminAsync(organizationId, cancellationToken);
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
        {
            throw new KeyNotFoundException("The selected user was not found or is inactive.");
        }

        var previousRole = membership.OrganizationRole;
        membership.OrganizationRole = role;
        AddAudit(organizationId, actorUserId, "MemberRoleChanged", userId, $"From={previousRole};To={role}");
        await InvalidateUserSessionsAsync(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "User {TargetUserId} role changed in organization {OrganizationId} by {ActorUserId}.",
            userId,
            organizationId,
            actorUserId);
        return ToResponse(membership, user);
    }

    public async Task<bool> DeactivateMemberAsync(
        int actorUserId,
        int organizationId,
        int userId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var membership = await _dbContext.OrganizationUsers
            .SingleOrDefaultAsync(
                item => item.OrganizationId == organizationId &&
                        item.UserId == userId &&
                        item.IsActive,
                cancellationToken);
        if (membership is null)
        {
            return false;
        }

        if (membership.OrganizationRole == OrganizationRoles.OrganizationAdmin)
        {
            await EnsureAnotherOrganizationAdminAsync(organizationId, cancellationToken);
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            throw new KeyNotFoundException("The selected user was not found.");
        }

        membership.IsActive = false;
        AddAudit(organizationId, actorUserId, "MemberDeactivated", userId);
        await InvalidateUserSessionsAsync(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "User {TargetUserId} deactivated in organization {OrganizationId} by {ActorUserId}.",
            userId,
            organizationId,
            actorUserId);
        return true;
    }

    public async Task<IReadOnlyList<OrganizationSettingResponse>> GetSettingsAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        return await _dbContext.OrganizationSettings
            .AsNoTracking()
            .Where(setting => setting.OrganizationId == organizationId)
            .OrderBy(setting => setting.SettingKey)
            .Select(setting => new OrganizationSettingResponse(
                setting.SettingKey,
                setting.SettingValue,
                setting.UpdatedOn))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrganizationSettingResponse> SetSettingAsync(
        int actorUserId,
        int organizationId,
        SetOrganizationSettingRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var key = request.SettingKey.Trim();
        if (!SettingKeyPattern.IsMatch(key))
        {
            throw new ArgumentException("Setting keys may contain only letters, numbers, dots, underscores, and hyphens.");
        }

        var setting = await _dbContext.OrganizationSettings
            .SingleOrDefaultAsync(
                item => item.OrganizationId == organizationId && item.SettingKey == key,
                cancellationToken);
        if (setting is null)
        {
            setting = new OrganizationSetting
            {
                OrganizationId = organizationId,
                SettingKey = key
            };
            _dbContext.OrganizationSettings.Add(setting);
        }

        setting.SettingValue = request.SettingValue;
        setting.UpdatedOn = DateTimeOffset.UtcNow;
        AddAudit(organizationId, actorUserId, "SettingUpdated", details: $"Key={key}");
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new OrganizationSettingResponse(setting.SettingKey, setting.SettingValue, setting.UpdatedOn);
    }

    public async Task<IReadOnlyList<OrganizationAuditResponse>> GetAuditAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        return await _dbContext.OrganizationAuditLogs
            .AsNoTracking()
            .Where(entry => entry.OrganizationId == organizationId)
            .OrderByDescending(entry => entry.CreatedOn)
            .Take(100)
            .Select(entry => new OrganizationAuditResponse(
                entry.Id,
                entry.ActorUserId,
                entry.TargetUserId,
                entry.Action,
                entry.Details,
                entry.CreatedOn))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CustomerInvitationResponse>> GetInvitationsAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return await _dbContext.CustomerInvitations
            .AsNoTracking()
            .Where(invitation => invitation.OrganizationId == organizationId)
            .OrderByDescending(invitation => invitation.CreatedOn)
            .Select(invitation => new CustomerInvitationResponse(
                invitation.Id,
                invitation.OrganizationId,
                invitation.Email,
                invitation.CreatedOn,
                invitation.ExpiresOn,
                invitation.AcceptedOn,
                invitation.RevokedOn,
                invitation.AcceptedOn != null
                    ? "Accepted"
                    : invitation.RevokedOn != null
                        ? "Revoked"
                        : invitation.ExpiresOn <= now
                            ? "Expired"
                            : "Pending"))
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerInvitationResponse> CreateInvitationAsync(
        int actorUserId,
        int organizationId,
        CreateCustomerInvitationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var organization = await _dbContext.Organizations
            .SingleOrDefaultAsync(
                item => item.Id == organizationId && item.Status == "Active",
                cancellationToken);
        if (organization is null)
        {
            throw new InvalidOperationException("The organization is not active.");
        }

        var email = request.Email.Trim();
        var normalizedEmail = _userManager.NormalizeEmail(email) ?? email.ToUpperInvariant();
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null &&
            await _dbContext.OrganizationUsers.AnyAsync(
                membership => membership.UserId == existingUser.Id && membership.IsActive,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "The user already has an active organization membership.");
        }

        var frontendBaseUrl = _configuration["Frontend:BaseUrl"];
        if (!Uri.TryCreate(frontendBaseUrl, UriKind.Absolute, out var frontendUri) ||
            (frontendUri.Scheme != Uri.UriSchemeHttps &&
             !(frontendUri.Scheme == Uri.UriSchemeHttp && frontendUri.IsLoopback)))
        {
            throw new InvalidOperationException(
                "Frontend:BaseUrl must be an absolute HTTPS URL (HTTP is allowed for localhost development).");
        }

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var now = DateTimeOffset.UtcNow;
        var pendingInvitations = await _dbContext.CustomerInvitations
            .Where(invitation =>
                invitation.OrganizationId == organizationId &&
                invitation.NormalizedEmail == normalizedEmail &&
                invitation.AcceptedOn == null &&
                invitation.RevokedOn == null &&
                invitation.ExpiresOn > now)
            .ToListAsync(cancellationToken);
        foreach (var pendingInvitation in pendingInvitations)
        {
            pendingInvitation.RevokedOn = now;
        }

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var invitation = new CustomerInvitation
        {
            OrganizationId = organizationId,
            Email = email,
            NormalizedEmail = normalizedEmail,
            TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))),
            InvitedByUserId = actorUserId,
            CreatedOn = now,
            ExpiresOn = now.AddDays(7)
        };
        _dbContext.CustomerInvitations.Add(invitation);
        AddAudit(
            organizationId,
            actorUserId,
            "CustomerInvited",
            existingUser?.Id,
            "A customer invitation was created.");

        var acceptanceUrl = new Uri(
            frontendUri,
            $"accept-invitation?token={Uri.EscapeDataString(token)}").AbsoluteUri;
        await _emailNotificationService.QueueEmailAsync(
            "CUSTOMER_INVITATION",
            email,
            new Dictionary<string, string>
            {
                ["OrganizationName"] = await _dbContext.Organizations
                    .Where(item => item.Id == organizationId)
                    .Select(item => item.Name)
                    .SingleAsync(cancellationToken),
                ["InvitationUrl"] = acceptanceUrl,
                ["ExpiresOn"] = invitation.ExpiresOn.ToString("u")
            });
        await _dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "Customer invitation {InvitationId} created for organization {OrganizationId} by {ActorUserId}.",
            invitation.Id,
            organizationId,
            actorUserId);
        return ToResponse(invitation, now);
    }

    public async Task<bool> RevokeInvitationAsync(
        int actorUserId,
        int organizationId,
        int invitationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var invitation = await _dbContext.CustomerInvitations
            .SingleOrDefaultAsync(
                item => item.Id == invitationId && item.OrganizationId == organizationId,
                cancellationToken);
        if (invitation is null)
        {
            return false;
        }

        if (invitation.AcceptedOn is not null)
        {
            throw new InvalidOperationException("An accepted invitation cannot be revoked.");
        }

        if (invitation.RevokedOn is null)
        {
            invitation.RevokedOn = DateTimeOffset.UtcNow;
            AddAudit(
                organizationId,
                actorUserId,
                "CustomerInvitationRevoked",
                details: $"InvitationId={invitation.Id}");
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<IReadOnlyList<ServiceAgreementResponse>> GetServiceAgreementsAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        return await _dbContext.ServiceAgreements
            .AsNoTracking()
            .Where(agreement => agreement.OrganizationId == organizationId)
            .OrderByDescending(agreement => agreement.EffectiveFrom)
            .Select(agreement => ToResponse(agreement))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceAgreementResponse?> GetServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        int agreementId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var agreement = await _dbContext.ServiceAgreements
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == agreementId && item.OrganizationId == organizationId,
                cancellationToken);
        return agreement is null ? null : ToResponse(agreement);
    }

    public async Task<ServiceAgreementResponse> CreateServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        SaveServiceAgreementRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        ValidateServiceAgreement(request);

        var now = DateTimeOffset.UtcNow;
        var agreement = new ServiceAgreement
        {
            OrganizationId = organizationId,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            Status = request.Status,
            SupportHours = request.SupportHours.Trim(),
            CreatedOn = now,
            UpdatedOn = now
        };
        _dbContext.ServiceAgreements.Add(agreement);
        AddAudit(
            organizationId,
            actorUserId,
            "ServiceAgreementCreated",
            details: $"Status={agreement.Status}");
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(agreement);
    }

    public async Task<ServiceAgreementResponse?> UpdateServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        int agreementId,
        SaveServiceAgreementRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        ValidateServiceAgreement(request);
        var agreement = await _dbContext.ServiceAgreements
            .SingleOrDefaultAsync(
                item => item.Id == agreementId && item.OrganizationId == organizationId,
                cancellationToken);
        if (agreement is null)
        {
            return null;
        }

        agreement.Name = request.Name.Trim();
        agreement.Description = request.Description.Trim();
        agreement.EffectiveFrom = request.EffectiveFrom;
        agreement.EffectiveTo = request.EffectiveTo;
        agreement.Status = request.Status;
        agreement.SupportHours = request.SupportHours.Trim();
        agreement.UpdatedOn = DateTimeOffset.UtcNow;
        AddAudit(
            organizationId,
            actorUserId,
            "ServiceAgreementUpdated",
            details: $"AgreementId={agreement.Id};Status={agreement.Status}");
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(agreement);
    }

    public async Task<bool> CancelServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        int agreementId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        var agreement = await _dbContext.ServiceAgreements
            .SingleOrDefaultAsync(
                item => item.Id == agreementId && item.OrganizationId == organizationId,
                cancellationToken);
        if (agreement is null)
        {
            return false;
        }

        if (agreement.Status != "Cancelled")
        {
            agreement.Status = "Cancelled";
            agreement.UpdatedOn = DateTimeOffset.UtcNow;
            AddAudit(
                organizationId,
                actorUserId,
                "ServiceAgreementCancelled",
                details: $"AgreementId={agreement.Id}");
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    private async Task<bool> IsPlatformAdministratorAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
        {
            return false;
        }

        return await _userManager.IsInRoleAsync(user, "PlatformAdmin") ||
               await _userManager.IsInRoleAsync(user, "Admin");
    }

    private async Task EnsurePlatformAdministratorAsync(int userId)
    {
        if (!await IsPlatformAdministratorAsync(userId))
        {
            throw new UnauthorizedAccessException("Platform administrator access is required.");
        }
    }

    private async Task EnsureCanViewAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (await IsPlatformAdministratorAsync(actorUserId))
        {
            return;
        }

        var canView = await _dbContext.OrganizationUsers
            .AnyAsync(
                membership => membership.OrganizationId == organizationId &&
                              membership.UserId == actorUserId &&
                              membership.IsActive &&
                              membership.Organization.Status == "Active",
                cancellationToken);
        if (!canView)
        {
            throw new UnauthorizedAccessException("An active organization membership is required.");
        }
    }

    private async Task EnsureCanManageAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (await IsPlatformAdministratorAsync(actorUserId))
        {
            return;
        }

        var canManage = await _dbContext.OrganizationUsers
            .AnyAsync(
                membership => membership.OrganizationId == organizationId &&
                              membership.UserId == actorUserId &&
                              membership.IsActive &&
                              membership.Organization.Status == "Active" &&
                              membership.OrganizationRole == OrganizationRoles.OrganizationAdmin,
                cancellationToken);
        if (!canManage)
        {
            throw new UnauthorizedAccessException("Organization administrator access is required.");
        }
    }

    private async Task<Organization?> GetOrganizationForManagerAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(actorUserId, organizationId, cancellationToken);
        return await _dbContext.Organizations
            .SingleOrDefaultAsync(item => item.Id == organizationId, cancellationToken);
    }

    private async Task EnsureAnotherOrganizationAdminAsync(
        int organizationId,
        CancellationToken cancellationToken)
    {
        var activeAdmins = await _dbContext.OrganizationUsers.CountAsync(
            membership => membership.OrganizationId == organizationId &&
                          membership.IsActive &&
                          membership.OrganizationRole == OrganizationRoles.OrganizationAdmin,
            cancellationToken);
        if (activeAdmins <= 1)
        {
            throw new InvalidOperationException(
                "The last active organization administrator cannot be removed or demoted.");
        }
    }

    private async Task InvalidateUserSessionsAsync(ApplicationUser user)
    {
        var result = await _userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "The user's sessions could not be revoked: " +
                string.Join(", ", result.Errors.Select(error => error.Description)));
        }
    }

    private void AddAudit(
        int organizationId,
        int actorUserId,
        string action,
        int? targetUserId = null,
        string? details = null)
    {
        _dbContext.OrganizationAuditLogs.Add(new OrganizationAuditLog
        {
            OrganizationId = organizationId,
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            Action = action,
            Details = details,
            CreatedOn = DateTimeOffset.UtcNow
        });
    }

    private static OrganizationResponse ToResponse(Organization organization) =>
        new(
            organization.Id,
            organization.Name,
            organization.Slug,
            organization.LegalName,
            organization.Status,
            organization.ContactEmail,
            organization.ContactPhone,
            organization.TimeZone,
            organization.CreatedOn,
            organization.UpdatedOn);

    private static OrganizationMemberResponse ToResponse(
        OrganizationUser membership,
        ApplicationUser user) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            membership.OrganizationRole,
            membership.IsActive,
            membership.JoinedOn);

    private static CustomerInvitationResponse ToResponse(
        CustomerInvitation invitation,
        DateTimeOffset now) =>
        new(
            invitation.Id,
            invitation.OrganizationId,
            invitation.Email,
            invitation.CreatedOn,
            invitation.ExpiresOn,
            invitation.AcceptedOn,
            invitation.RevokedOn,
            invitation.AcceptedOn is not null
                ? "Accepted"
                : invitation.RevokedOn is not null
                    ? "Revoked"
                    : invitation.ExpiresOn <= now
                        ? "Expired"
                        : "Pending");

    private static ServiceAgreementResponse ToResponse(ServiceAgreement agreement) =>
        new(
            agreement.Id,
            agreement.OrganizationId,
            agreement.Name,
            agreement.Description,
            agreement.EffectiveFrom,
            agreement.EffectiveTo,
            agreement.Status,
            agreement.SupportHours,
            agreement.CreatedOn,
            agreement.UpdatedOn);

    private static string NormalizeRole(string role)
    {
        var allowedRoles = new[]
        {
            OrganizationRoles.OrganizationAdmin,
            OrganizationRoles.Customer,
            OrganizationRoles.SupportAgent,
            OrganizationRoles.SupportLead
        };
        var normalized = allowedRoles.FirstOrDefault(
            allowed => string.Equals(allowed, role?.Trim(), StringComparison.OrdinalIgnoreCase));
        return normalized ?? throw new ArgumentException("The organization role is not allowed.");
    }

    private static string NormalizeSlug(string slug) => slug.Trim().ToLowerInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ValidateOrganization(string name, string slug, string timeZone)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 160)
        {
            throw new ArgumentException("Organization name is required and must be 160 characters or fewer.");
        }

        var normalizedSlug = NormalizeSlug(slug ?? string.Empty);
        if (normalizedSlug.Length is < 2 or > 80 || !SlugPattern.IsMatch(normalizedSlug))
        {
            throw new ArgumentException("Organization slug must use lowercase letters, numbers, and single hyphens.");
        }

        if (string.IsNullOrWhiteSpace(timeZone) || timeZone.Trim().Length > 100)
        {
            throw new ArgumentException("A valid time zone is required.");
        }
    }

    private static void ValidateServiceAgreement(SaveServiceAgreementRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Description) ||
            string.IsNullOrWhiteSpace(request.SupportHours))
        {
            throw new ArgumentException(
                "Name, description, and support hours are required.");
        }

        if (request.EffectiveFrom == default ||
            request.EffectiveTo is DateTimeOffset effectiveTo &&
            effectiveTo < request.EffectiveFrom)
        {
            throw new ArgumentException(
                "The agreement end date must be on or after its effective date.");
        }

        if (request.Status is not ("Draft" or "Active" or "Expired" or "Cancelled"))
        {
            throw new ArgumentException("The service agreement status is invalid.");
        }
    }
}
