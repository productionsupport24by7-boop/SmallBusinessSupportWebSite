using SupportOps.Application.DTOs.Organizations;

namespace SupportOps.Application.Interfaces;

public interface IOrganizationManagementService
{
    Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync(
        int actorUserId,
        CancellationToken cancellationToken);

    Task<OrganizationResponse?> GetOrganizationAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken);

    Task<OrganizationResponse> CreateOrganizationAsync(
        int actorUserId,
        CreateOrganizationRequest request,
        CancellationToken cancellationToken);

    Task<OrganizationResponse?> UpdateOrganizationAsync(
        int actorUserId,
        int organizationId,
        UpdateOrganizationRequest request,
        CancellationToken cancellationToken);

    Task<OrganizationResponse?> SetOrganizationStatusAsync(
        int actorUserId,
        int organizationId,
        bool isActive,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrganizationMemberResponse>> GetMembersAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken);

    Task<OrganizationMemberResponse> AddMemberAsync(
        int actorUserId,
        int organizationId,
        SetOrganizationMemberRequest request,
        CancellationToken cancellationToken);

    Task<OrganizationMemberResponse?> UpdateMemberRoleAsync(
        int actorUserId,
        int organizationId,
        int userId,
        string organizationRole,
        CancellationToken cancellationToken);

    Task<bool> DeactivateMemberAsync(
        int actorUserId,
        int organizationId,
        int userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrganizationSettingResponse>> GetSettingsAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken);

    Task<OrganizationSettingResponse> SetSettingAsync(
        int actorUserId,
        int organizationId,
        SetOrganizationSettingRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrganizationAuditResponse>> GetAuditAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CustomerInvitationResponse>> GetInvitationsAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken);

    Task<CustomerInvitationResponse> CreateInvitationAsync(
        int actorUserId,
        int organizationId,
        CreateCustomerInvitationRequest request,
        CancellationToken cancellationToken);

    Task<bool> RevokeInvitationAsync(
        int actorUserId,
        int organizationId,
        int invitationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ServiceAgreementResponse>> GetServiceAgreementsAsync(
        int actorUserId,
        int organizationId,
        CancellationToken cancellationToken);

    Task<ServiceAgreementResponse?> GetServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        int agreementId,
        CancellationToken cancellationToken);

    Task<ServiceAgreementResponse> CreateServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        SaveServiceAgreementRequest request,
        CancellationToken cancellationToken);

    Task<ServiceAgreementResponse?> UpdateServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        int agreementId,
        SaveServiceAgreementRequest request,
        CancellationToken cancellationToken);

    Task<bool> CancelServiceAgreementAsync(
        int actorUserId,
        int organizationId,
        int agreementId,
        CancellationToken cancellationToken);
}
