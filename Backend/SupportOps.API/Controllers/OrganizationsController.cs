using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportOps.Application.DTOs.Organizations;
using SupportOps.Application.Interfaces;

namespace SupportOps.API.Controllers;

[ApiController]
[Route("api/organizations")]
[Authorize]
public sealed class OrganizationsController(
    IOrganizationManagementService organizationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrganizationResponse>>> GetOrganizations(
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.GetOrganizationsAsync(actorId, cancellationToken));
    }

    [HttpGet("{organizationId:int}")]
    public async Task<ActionResult<OrganizationResponse>> GetOrganization(
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        var organization = await organizationService.GetOrganizationAsync(
            actorId,
            organizationId,
            cancellationToken);
        return organization is null ? NotFound() : Ok(organization);
    }

    [HttpPost]
    public async Task<ActionResult<OrganizationResponse>> CreateOrganization(
        [FromBody] CreateOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var organization = await organizationService.CreateOrganizationAsync(
                actorId,
                request,
                cancellationToken);
            return CreatedAtAction(
                nameof(GetOrganization),
                new { organizationId = organization.Id },
                organization);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Organization conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpPut("{organizationId:int}")]
    public async Task<ActionResult<OrganizationResponse>> UpdateOrganization(
        int organizationId,
        [FromBody] UpdateOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var organization = await organizationService.UpdateOrganizationAsync(
                actorId,
                organizationId,
                request,
                cancellationToken);
            return organization is null ? NotFound() : Ok(organization);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Organization conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpPut("{organizationId:int}/status")]
    public async Task<ActionResult<OrganizationResponse>> SetOrganizationStatus(
        int organizationId,
        [FromBody] SetOrganizationStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        var organization = await organizationService.SetOrganizationStatusAsync(
            actorId,
            organizationId,
            request.IsActive,
            cancellationToken);
        return organization is null ? NotFound() : Ok(organization);
    }

    [HttpGet("{organizationId:int}/members")]
    public async Task<ActionResult<IReadOnlyList<OrganizationMemberResponse>>> GetMembers(
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.GetMembersAsync(actorId, organizationId, cancellationToken));
    }

    [HttpPost("{organizationId:int}/members")]
    public async Task<ActionResult<OrganizationMemberResponse>> AddMember(
        int organizationId,
        [FromBody] SetOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var member = await organizationService.AddMemberAsync(
                actorId,
                organizationId,
                request,
                cancellationToken);
            return Ok(member);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Membership conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpPut("{organizationId:int}/members/{userId:int}/role")]
    public async Task<ActionResult<OrganizationMemberResponse>> UpdateMemberRole(
        int organizationId,
        int userId,
        [FromBody] UpdateOrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var member = await organizationService.UpdateMemberRoleAsync(
                actorId,
                organizationId,
                userId,
                request.OrganizationRole,
                cancellationToken);
            return member is null ? NotFound() : Ok(member);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Membership conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpDelete("{organizationId:int}/members/{userId:int}")]
    public async Task<IActionResult> DeactivateMember(
        int organizationId,
        int userId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            return await organizationService.DeactivateMemberAsync(
                actorId,
                organizationId,
                userId,
                cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Membership conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpGet("{organizationId:int}/settings")]
    public async Task<ActionResult<IReadOnlyList<OrganizationSettingResponse>>> GetSettings(
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.GetSettingsAsync(actorId, organizationId, cancellationToken));
    }

    [HttpPut("{organizationId:int}/settings")]
    public async Task<ActionResult<OrganizationSettingResponse>> SetSetting(
        int organizationId,
        [FromBody] SetOrganizationSettingRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.SetSettingAsync(
            actorId,
            organizationId,
            request,
            cancellationToken));
    }

    [HttpGet("{organizationId:int}/audit")]
    public async Task<ActionResult<IReadOnlyList<OrganizationAuditResponse>>> GetAudit(
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.GetAuditAsync(actorId, organizationId, cancellationToken));
    }

    [HttpGet("{organizationId:int}/invitations")]
    public async Task<ActionResult<IReadOnlyList<CustomerInvitationResponse>>> GetInvitations(
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.GetInvitationsAsync(
            actorId,
            organizationId,
            cancellationToken));
    }

    [HttpPost("{organizationId:int}/invitations")]
    public async Task<ActionResult<CustomerInvitationResponse>> CreateInvitation(
        int organizationId,
        [FromBody] CreateCustomerInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var invitation = await organizationService.CreateInvitationAsync(
                actorId,
                organizationId,
                request,
                cancellationToken);
            return CreatedAtAction(
                nameof(GetInvitations),
                new { organizationId },
                invitation);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Invitation conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpDelete("{organizationId:int}/invitations/{invitationId:int}")]
    public async Task<IActionResult> RevokeInvitation(
        int organizationId,
        int invitationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            return await organizationService.RevokeInvitationAsync(
                actorId,
                organizationId,
                invitationId,
                cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Invitation conflict",
                Detail = exception.Message
            });
        }
    }

    [HttpGet("{organizationId:int}/service-agreements")]
    public async Task<ActionResult<IReadOnlyList<ServiceAgreementResponse>>> GetServiceAgreements(
        int organizationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return Ok(await organizationService.GetServiceAgreementsAsync(
            actorId,
            organizationId,
            cancellationToken));
    }

    [HttpGet("{organizationId:int}/service-agreements/{agreementId:int}")]
    public async Task<ActionResult<ServiceAgreementResponse>> GetServiceAgreement(
        int organizationId,
        int agreementId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        var agreement = await organizationService.GetServiceAgreementAsync(
            actorId,
            organizationId,
            agreementId,
            cancellationToken);
        return agreement is null ? NotFound() : Ok(agreement);
    }

    [HttpPost("{organizationId:int}/service-agreements")]
    public async Task<ActionResult<ServiceAgreementResponse>> CreateServiceAgreement(
        int organizationId,
        [FromBody] SaveServiceAgreementRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var agreement = await organizationService.CreateServiceAgreementAsync(
                actorId,
                organizationId,
                request,
                cancellationToken);
            return Created(
                $"/api/organizations/{organizationId}/service-agreements",
                agreement);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid service agreement",
                Detail = exception.Message
            });
        }
    }

    [HttpPut("{organizationId:int}/service-agreements/{agreementId:int}")]
    public async Task<ActionResult<ServiceAgreementResponse>> UpdateServiceAgreement(
        int organizationId,
        int agreementId,
        [FromBody] SaveServiceAgreementRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var agreement = await organizationService.UpdateServiceAgreementAsync(
                actorId,
                organizationId,
                agreementId,
                request,
                cancellationToken);
            return agreement is null ? NotFound() : Ok(agreement);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid service agreement",
                Detail = exception.Message
            });
        }
    }

    [HttpDelete("{organizationId:int}/service-agreements/{agreementId:int}")]
    public async Task<IActionResult> CancelServiceAgreement(
        int organizationId,
        int agreementId,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        return await organizationService.CancelServiceAgreementAsync(
            actorId,
            organizationId,
            agreementId,
            cancellationToken)
            ? NoContent()
            : NotFound();
    }

    private bool TryGetActorId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
