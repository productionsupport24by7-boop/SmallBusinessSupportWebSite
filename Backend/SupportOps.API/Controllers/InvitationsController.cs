using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportOps.Application.DTOs.Organizations;
using SupportOps.Application.Interfaces;

namespace SupportOps.API.Controllers;

[ApiController]
[Route("api/invitations")]
[AllowAnonymous]
public sealed class InvitationsController(
    ICustomerInvitationAcceptanceService invitationService) : ControllerBase
{
    [HttpPost("accept")]
    public async Task<IActionResult> Accept(
        [FromBody] AcceptCustomerInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await invitationService.AcceptAsync(request, cancellationToken);
        return result.Succeeded
            ? Ok(new { message = "Invitation accepted. You can now sign in." })
            : BadRequest(new { message = "Invitation could not be accepted.", errors = result.Errors });
    }
}
