using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using SupportOps.Application.DTOs.Tickets;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Enums;

namespace SupportOps.API.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly ISupportAgentService _supportAgentService;
    private readonly ITicketActivityService _ticketActivityService;
    private readonly ITicketCommunicationService _ticketCommunicationService;
    private readonly ICurrentOrganizationContext _organizationContext;

    public TicketsController(
        ITicketService ticketService,
        ISupportAgentService supportAgentService,
        ITicketActivityService ticketActivityService,
        ITicketCommunicationService ticketCommunicationService,
        ICurrentOrganizationContext organizationContext)
    {
        _ticketService = ticketService;
        _supportAgentService = supportAgentService;
        _ticketActivityService = ticketActivityService;
        _ticketCommunicationService = ticketCommunicationService;
        _organizationContext = organizationContext;
    }


    [HttpPut("{id:int}/assign")]
    public async Task<IActionResult> AssignTicket(
    int id,
    [FromBody] AssignTicketRequest request)
    {
        if (!TryGetCurrentUser(out var adminId, out var role))
        {
            return Forbid();
        }

        if (!IsOrganizationManager(role))
        {
            return Forbid();
        }

        if (request.AssignedToUserId <= 0)
        {
            return BadRequest(new
            {
                message = "A valid Support Agent must be selected."
            });
        }

        if (request.RowVersion is null)
        {
            return BadRequest(new { message = "A row-version value is required." });
        }

        var isSupportAgent =
            await _supportAgentService.IsSupportAgentAsync(
                request.AssignedToUserId);

        if (!isSupportAgent)
        {
            return BadRequest(new
            {
                message = "The selected user is not an active Support Agent."
            });
        }

        bool updated;
        try
        {
            updated = await _ticketService.AssignTicketAsync(
                id,
                request.AssignedToUserId,
                adminId,
                request.RowVersion);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Ticket update conflict",
                Detail = "This ticket has changed since it was loaded. Reload it and try again."
            });
        }

        if (!updated)
            return NotFound(new { message = "Ticket not found." });

        return NoContent();
    }


    [HttpPost]
    public async Task<IActionResult> Create(
     [FromBody] CreateTicketRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        if (!OrganizationRoles.IsValid(role))
        {
            return Forbid();
        }

        var result = await _ticketService.CreateAsync(request, userId);

        return CreatedAtAction(
        nameof(GetById),
        new { id = result.Id },
        result);
    }



    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        var ticket = await _ticketService.GetByIdAsync(id, userId, role);

        if (ticket == null)
        {
            return NotFound();
        }

        return Ok(ticket);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
     int id,
     UpdateTicketRequest request)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        if (request.RowVersion is null)
        {
            return BadRequest(new { message = "A row-version value is required." });
        }

        try
        {
            var updated = await _ticketService.UpdateAsync(
                id, request, userId, role);

            if (!updated)
                return NotFound();

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Ticket update conflict",
                Detail = "This ticket has changed since it was loaded. Reload it and try again."
            });
        }
    }


    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetCurrentUser(out _, out var role))
        {
            return Forbid();
        }

        if (!IsOrganizationManager(role))
        {
            return Forbid();
        }

        var deleted = await _ticketService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    // [HttpGet]
    // [Authorize(Roles = "Admin")]
    // public async Task<IActionResult> GetAll()
    // {
    //     var tickets = await _ticketService.GetAllAsync();

    //     return Ok(tickets);
    // }


    [HttpGet("queue")]
    public async Task<IActionResult> GetQueue(
        [FromQuery] TicketQueueRequest request)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        return Ok(await _ticketService.GetQueueAsync(request, userId, role));
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyTickets()
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        switch (role)
        {
            case OrganizationRoles.PlatformAdmin:
            case OrganizationRoles.OrganizationAdmin:
            case OrganizationRoles.SupportLead:
                return Ok(await _ticketService.GetAllAsync());

            case "SupportAgent":
                return Ok(await _ticketService.GetResponsibleTicketsAsync(userId));

            case "Customer":
                return Ok(await _ticketService.GetCustomerTicketsAsync(userId));

            default:
                return Forbid();
        }
    }

    [HttpGet("{id:int}/activities")]
    public async Task<IActionResult> GetTicketActivities(
    int id,
    CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        // Verify that this user is allowed to access this ticket.
        var ticket = await _ticketService.GetByIdAsync(
            id,
            userId,
            role);

        if (ticket == null)
        {
            // Do not disclose whether an inaccessible ticket exists.
            return NotFound();
        }

        var activities = await _ticketActivityService.GetActivitiesAsync(
            id,
            cancellationToken);

        if (role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
        {
            activities = activities
                .Where(activity => activity.ActivityType is not "InternalNoteAdded" and not "InternalAttachmentAdded")
                .ToList();
        }

        return Ok(activities);
    }

    [HttpGet("{id:int}/notes")]
    public async Task<IActionResult> GetTicketNotes(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        var notes = await _ticketCommunicationService.GetNotesAsync(
            id, userId, role, cancellationToken);
        return notes is null ? NotFound() : Ok(notes);
    }

    [HttpPost("{id:int}/notes")]
    public async Task<IActionResult> AddTicketNote(
        int id,
        [FromBody] CreateTicketNoteRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        try
        {
            var note = await _ticketCommunicationService.AddNoteAsync(
                id, userId, role, request.Note, request.Visibility, cancellationToken);
            return note is null ? NotFound() : Ok(note);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("{id:int}/attachments")]
    public async Task<IActionResult> GetTicketAttachments(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        var attachments = await _ticketCommunicationService.GetAttachmentsAsync(
            id, userId, role, cancellationToken);
        return attachments is null ? NotFound() : Ok(attachments);
    }

    [HttpPost("{id:int}/attachments")]
    [RequestSizeLimit(55_000_000)]
    public async Task<IActionResult> UploadTicketAttachments(
        int id,
        [FromForm] List<IFormFile> files,
        [FromForm] string visibility,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        if (await _ticketService.GetByIdAsync(id, userId, role) is null)
        {
            return NotFound();
        }

        if (files.Count is < 1 or > 5)
        {
            return BadRequest(new { message = "Upload between 1 and 5 files at a time." });
        }

        if (files.Any(file => file.Length is 0 or > 10 * 1024 * 1024))
        {
            return BadRequest(new { message = "Each attachment must be between 1 byte and 10 MB." });
        }

        var uploads = new List<TicketAttachmentUpload>(files.Count);
        foreach (var file in files)
        {
            await using var memory = new MemoryStream();
            await file.CopyToAsync(memory, cancellationToken);
            uploads.Add(new TicketAttachmentUpload(
                file.FileName,
                file.ContentType,
                memory.ToArray()));
        }

        try
        {
            var attachments = await _ticketCommunicationService.AddAttachmentsAsync(
                id, userId, role, visibility, uploads, cancellationToken);
            return attachments is null ? NotFound() : Ok(attachments);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("{id:int}/attachments/{attachmentId:int}/download")]
    public async Task<IActionResult> DownloadTicketAttachment(
        int id, int attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        var attachment = await _ticketCommunicationService.GetAttachmentAsync(
            id, attachmentId, userId, role, cancellationToken);
        return attachment is null
            ? NotFound()
            : File(attachment.Content, attachment.ContentType, attachment.FileName);
    }

    [HttpDelete("{id:int}/attachments/{attachmentId:int}")]
    public async Task<IActionResult> DeleteTicketAttachment(
        int id, int attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var role))
        {
            return Forbid();
        }

        try
        {
            var deleted = await _ticketCommunicationService.DeleteAttachmentAsync(
                id, attachmentId, userId, role, cancellationToken);
            return deleted is null ? NotFound() : NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private bool TryGetCurrentUser(out int userId, out string role)
    {
        userId = _organizationContext.UserId ?? 0;
        role = _organizationContext.OrganizationRole ?? string.Empty;
        return userId > 0 &&
               OrganizationRoles.IsValid(role) &&
               (_organizationContext.OrganizationId is not null ||
                role == OrganizationRoles.PlatformAdmin);
    }

    private static bool IsOrganizationManager(string role) =>
        role is OrganizationRoles.OrganizationAdmin or OrganizationRoles.SupportLead;
}