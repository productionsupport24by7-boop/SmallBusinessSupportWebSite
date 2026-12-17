using SupportOps.Application.DTOs.Organizations;
using SupportOps.Application.Models;

namespace SupportOps.Application.Interfaces;

public interface ICustomerInvitationAcceptanceService
{
    Task<RegistrationResult> AcceptAsync(
        AcceptCustomerInvitationRequest request,
        CancellationToken cancellationToken);
}
