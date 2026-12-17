namespace SupportOps.Application.DTOs.Organizations;

public sealed record OrganizationResponse(
    int Id,
    string Name,
    string Slug,
    string? LegalName,
    string Status,
    string? ContactEmail,
    string? ContactPhone,
    string TimeZone,
    DateTimeOffset CreatedOn,
    DateTimeOffset UpdatedOn);

public sealed record OrganizationMemberResponse(
    int UserId,
    string Email,
    string FirstName,
    string LastName,
    string OrganizationRole,
    bool IsActive,
    DateTimeOffset JoinedOn);

public sealed record OrganizationSettingResponse(
    string SettingKey,
    string SettingValue,
    DateTimeOffset UpdatedOn);

public sealed record OrganizationAuditResponse(
    int Id,
    int ActorUserId,
    int? TargetUserId,
    string Action,
    string? Details,
    DateTimeOffset CreatedOn);

public sealed record CustomerInvitationResponse(
    int Id,
    int OrganizationId,
    string Email,
    DateTimeOffset CreatedOn,
    DateTimeOffset ExpiresOn,
    DateTimeOffset? AcceptedOn,
    DateTimeOffset? RevokedOn,
    string Status);

public sealed record ServiceAgreementResponse(
    int Id,
    int OrganizationId,
    string Name,
    string Description,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    string Status,
    string SupportHours,
    DateTimeOffset CreatedOn,
    DateTimeOffset UpdatedOn);
