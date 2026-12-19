using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.Tickets;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Infrastructure.Services;

public sealed class TicketCommunicationService : ITicketCommunicationService
{
    private const int MaxFileSize = 10 * 1024 * 1024;
    private const int MaxFilesPerUpload = 5;

    private readonly SupportOpsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITicketAttachmentStorage _storage;
    private readonly ITicketActivityService _activityService;
    private readonly ICurrentOrganizationContext _organizationContext;

    public TicketCommunicationService(
        SupportOpsDbContext context,
        UserManager<ApplicationUser> userManager,
        ITicketAttachmentStorage storage,
        ITicketActivityService activityService,
        ICurrentOrganizationContext organizationContext)
    {
        _context = context;
        _userManager = userManager;
        _storage = storage;
        _activityService = activityService;
        _organizationContext = organizationContext;
    }

    public async Task<IReadOnlyList<TicketNoteResponse>?> GetNotesAsync(
        int ticketId, int userId, string role, CancellationToken cancellationToken)
    {
        var ticket = await GetAuthorizedTicketAsync(
            ticketId, userId, role, cancellationToken, allowPlatformAdmin: true);
        if (ticket is null)
        {
            return null;
        }

        var notes = await (
            from note in _context.Set<TicketNote>().AsNoTracking()
            join user in _context.Users.AsNoTracking() on note.CreatedByUserId equals user.Id
            where note.TicketId == ticketId &&
                  (IsStaff(role) || note.Visibility == "Public")
            orderby note.CreatedOn
            select new TicketNoteResponse
            {
                Id = note.Id,
                Note = note.Note,
                Visibility = note.Visibility,
                CreatedByUserId = note.CreatedByUserId,
                CreatedByName = string.IsNullOrWhiteSpace(user.FirstName + user.LastName)
                    ? user.Email ?? "Unknown User"
                    : (user.FirstName + " " + user.LastName).Trim(),
                CreatedOn = note.CreatedOn
            }).ToListAsync(cancellationToken);

        return notes;
    }

    public async Task<TicketNoteResponse?> AddNoteAsync(
        int ticketId, int userId, string role, string note, string visibility, CancellationToken cancellationToken)
    {
        var ticket = await GetAuthorizedTicketAsync(ticketId, userId, role, cancellationToken);
        if (ticket is null)
        {
            return null;
        }

        ValidateVisibility(visibility, role);
        var normalizedNote = note?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedNote) || normalizedNote.Length > 4000)
        {
            throw new ArgumentException("A note of 1 to 4000 characters is required.");
        }

        var entity = new TicketNote
        {
            TicketId = ticketId,
            Note = normalizedNote,
            Visibility = visibility,
            CreatedByUserId = userId,
            CreatedOn = DateTime.UtcNow
        };
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        _context.Set<TicketNote>().Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        var user = await _userManager.FindByIdAsync(userId.ToString());
        await _activityService.RecordActivityAsync(
            ticketId,
            visibility == "Internal" ? "InternalNoteAdded" : "PublicNoteAdded",
            userId,
            comment: visibility == "Internal" ? "Internal note added." : "Public note added.",
            cancellationToken: cancellationToken);
        await QueueTicketEventAsync(
            ticketId,
            visibility == "Internal" ? "Internal note added" : "New public note",
            visibility == "Internal" ? "A staff-only note was added." : normalizedNote,
            visibility == "Internal");
        await transaction.CommitAsync(cancellationToken);

        return new TicketNoteResponse
        {
            Id = entity.Id,
            Note = entity.Note,
            Visibility = entity.Visibility,
            CreatedByUserId = userId,
            CreatedByName = user is null ? "Unknown User" : $"{user.FirstName} {user.LastName}".Trim(),
            CreatedOn = entity.CreatedOn
        };
    }

    public async Task<IReadOnlyList<TicketAttachmentResponse>?> GetAttachmentsAsync(
        int ticketId, int userId, string role, CancellationToken cancellationToken)
    {
        if (await GetAuthorizedTicketAsync(
                ticketId, userId, role, cancellationToken, allowPlatformAdmin: true) is null)
        {
            return null;
        }

        var attachments = await _context.Set<TicketAttachment>()
            .AsNoTracking()
            .Where(x => x.TicketId == ticketId &&
                        !x.IsDeleted &&
                        (IsStaff(role) || x.Visibility == "Public"))
            .OrderBy(x => x.UploadedOn)
            .Select(x => MapAttachment(x))
            .ToListAsync(cancellationToken);

        return attachments;
    }

    public async Task<IReadOnlyList<TicketAttachmentResponse>?> AddAttachmentsAsync(
        int ticketId, int userId, string role, string visibility,
        IReadOnlyList<TicketAttachmentUpload> uploads, CancellationToken cancellationToken)
    {
        var ticket = await GetAuthorizedTicketAsync(ticketId, userId, role, cancellationToken);
        if (ticket is null)
        {
            return null;
        }

        ValidateVisibility(visibility, role);
        if (uploads.Count is < 1 or > MaxFilesPerUpload)
        {
            throw new ArgumentException($"Upload between 1 and {MaxFilesPerUpload} files at a time.");
        }

        var prepared = uploads.Select(ValidateUpload).ToList();
        var storedKeys = new List<string>();
        var entities = new List<TicketAttachment>();

        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            foreach (var item in prepared)
            {
                var storageKey = await _storage.SaveAsync(
                    item.Extension, item.Upload.Content, cancellationToken);
                storedKeys.Add(storageKey);
                entities.Add(new TicketAttachment
                {
                    TicketId = ticketId,
                    OrganizationId = ticket.OrganizationId ?? throw new InvalidOperationException(
                        "The ticket must belong to an organization before attachments can be uploaded."),
                    FileName = item.FileName,
                    StorageKey = storageKey,
                    ContentType = item.ContentType,
                    FileSize = item.Upload.Content.Length,
                    Visibility = visibility,
                    UploadedByUserId = userId,
                    UploadedOn = DateTime.UtcNow,
                    ScanStatus = "Pending"
                });
            }

            _context.Set<TicketAttachment>().AddRange(entities);
            await _context.SaveChangesAsync(cancellationToken);
            foreach (var attachment in entities)
            {
                await _activityService.RecordActivityAsync(
                    ticketId,
                    visibility == "Internal" ? "InternalAttachmentAdded" : "AttachmentAdded",
                    userId,
                    comment: visibility == "Internal" ? "Internal attachment uploaded." : "Attachment uploaded.",
                    cancellationToken: cancellationToken);
                await QueueTicketEventAsync(
                    ticketId,
                    visibility == "Internal" ? "Internal attachment uploaded" : "New attachment",
                    visibility == "Internal"
                        ? $"A staff-only file was uploaded: {attachment.FileName}"
                        : $"A file was uploaded: {attachment.FileName}",
                    visibility == "Internal");
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            foreach (var storageKey in storedKeys)
            {
                await _storage.DeleteAsync(storageKey, CancellationToken.None);
            }

            throw;
        }

        return entities.Select(MapAttachment).ToList();
    }

    public async Task<TicketAttachmentDownload?> GetAttachmentAsync(
        int ticketId, int attachmentId, int userId, string role, CancellationToken cancellationToken)
    {
        if (await GetAuthorizedTicketAsync(
                ticketId, userId, role, cancellationToken, allowPlatformAdmin: true) is null)
        {
            return null;
        }

        var attachment = await _context.Set<TicketAttachment>()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == attachmentId &&
                     x.TicketId == ticketId &&
                     !x.IsDeleted &&
                     (IsStaff(role) || x.Visibility == "Public"),
                cancellationToken);

        if (attachment is null)
        {
            return null;
        }

        var content = await _storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        return new TicketAttachmentDownload(content, attachment.FileName, attachment.ContentType);
    }

    public async Task<bool?> DeleteAttachmentAsync(
        int ticketId, int attachmentId, int userId, string role, CancellationToken cancellationToken)
    {
        if (!IsOrganizationStaff(role))
        {
            throw new UnauthorizedAccessException("Only organization staff may delete attachments.");
        }

        if (await GetAuthorizedTicketAsync(
                ticketId, userId, role, cancellationToken, allowPlatformAdmin: true) is null)
        {
            return null;
        }

        var attachment = await _context.Set<TicketAttachment>()
            .FirstOrDefaultAsync(
                x => x.Id == attachmentId &&
                     x.TicketId == ticketId &&
                     !x.IsDeleted,
                cancellationToken);
        if (attachment is null)
        {
            return null;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        attachment.IsDeleted = true;
        attachment.DeletedOn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        await _activityService.RecordActivityAsync(
            ticketId,
            "AttachmentDeleted",
            userId,
            comment: "Attachment deleted.",
            cancellationToken: cancellationToken);
        await QueueTicketEventAsync(
            ticketId,
            "Attachment deleted",
            $"An attachment was deleted: {attachment.FileName}",
            attachment.Visibility == "Internal");

        await transaction.CommitAsync(cancellationToken);
        await _storage.DeleteAsync(attachment.StorageKey, CancellationToken.None);
        return true;
    }

    public async Task QueueTicketEventAsync(
        int ticketId, string eventName, string summary, bool internalOnly = false)
    {
        var ticket = await _context.Tickets.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == ticketId);
        if (ticket is null)
        {
            throw new InvalidOperationException($"Ticket {ticketId} was not found for notification.");
        }

        if (ticket.OrganizationId is not int organizationId)
        {
            throw new UnauthorizedAccessException("The ticket is not assigned to an organization.");
        }

        if (_organizationContext.OrganizationRole != OrganizationRoles.PlatformAdmin &&
            _organizationContext.OrganizationId != organizationId)
        {
            throw new UnauthorizedAccessException("Ticket notification is outside the active organization.");
        }

        var recipients = new List<ApplicationUser>();
        var customer = await _userManager.FindByIdAsync(ticket.CustomerId.ToString());
        if (!internalOnly && customer is { IsActive: true })
        {
            recipients.Add(customer);
        }

        if (ticket.AssignedToUserId is int assignedToUserId)
        {
            var agent = await _userManager.FindByIdAsync(assignedToUserId.ToString());
            if (agent is { IsActive: true })
            {
                recipients.Add(agent);
            }
        }

        var organizationStaffIds = await _context.OrganizationUsers
            .Where(membership => membership.OrganizationId == organizationId &&
                                 membership.IsActive &&
                                 (membership.OrganizationRole == "OrganizationAdmin" ||
                                  membership.OrganizationRole == "SupportLead"))
            .Select(membership => membership.UserId)
            .ToListAsync();
        recipients.AddRange(await _context.Users
            .Where(user => organizationStaffIds.Contains(user.Id) && user.IsActive)
            .ToListAsync());

        var subject = $"[{ticket.TicketNumber}] {eventName}";
        var encodedSummary = HtmlEncoder.Default.Encode(summary);
        var body = $"""
            <p>{HtmlEncoder.Default.Encode(eventName)} on ticket <strong>{HtmlEncoder.Default.Encode(ticket.TicketNumber)}</strong>.</p>
            <p><strong>{HtmlEncoder.Default.Encode(ticket.Title)}</strong></p>
            <p>{encodedSummary}</p>
            <p>Sign in to SupportOps to view the ticket.</p>
            """;

        var emails = recipients
            .Where(x => !string.IsNullOrWhiteSpace(x.Email))
            .Select(x => x.Email!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var email in emails)
        {
            _context.EmailOutbox.Add(new EmailOutbox
            {
                ToEmail = email,
                TemplateCode = "TicketUpdate",
                Subject = subject,
                Body = body,
                Status = "Pending",
                CreatedOn = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
    }

    private async Task<Ticket?> GetAuthorizedTicketAsync(
        int ticketId,
        int userId,
        string role,
        CancellationToken cancellationToken,
        bool allowPlatformAdmin = false)
    {
        var isPlatformAdmin =
            allowPlatformAdmin && role == OrganizationRoles.PlatformAdmin;
        if (!isPlatformAdmin && _organizationContext.OrganizationId is not int)
        {
            return null;
        }

        var query = _context.Tickets.AsNoTracking().Where(x => x.Id == ticketId);
        if (!isPlatformAdmin)
        {
            var organizationId = _organizationContext.OrganizationId!.Value;
            query = query.Where(x => x.OrganizationId == organizationId);
        }

        var ticket = await query.FirstOrDefaultAsync(cancellationToken);
        if (ticket is null)
        {
            return null;
        }

        if (IsOrganizationStaff(role) ||
            (role.Equals("Customer", StringComparison.OrdinalIgnoreCase) && ticket.CustomerId == userId) ||
            (role.Equals("SupportAgent", StringComparison.OrdinalIgnoreCase) && ticket.AssignedToUserId == userId))
        {
            return ticket;
        }

        return null;
    }

    private static void ValidateVisibility(string visibility, string role)
    {
        if (visibility is not ("Public" or "Internal"))
        {
            throw new ArgumentException("Visibility must be Public or Internal.");
        }

        if (visibility == "Internal" && !IsStaff(role))
        {
            throw new ArgumentException("Only Support Agents and Admins may create internal content.");
        }
    }

    private static bool IsStaff(string role) =>
        IsOrganizationStaff(role) ||
        role.Equals("SupportAgent", StringComparison.OrdinalIgnoreCase);

    private static bool IsOrganizationStaff(string role) =>
        role.Equals(OrganizationRoles.PlatformAdmin, StringComparison.OrdinalIgnoreCase) ||
        role.Equals("OrganizationAdmin", StringComparison.OrdinalIgnoreCase) ||
        role.Equals("SupportLead", StringComparison.OrdinalIgnoreCase);

    private static PreparedUpload ValidateUpload(TicketAttachmentUpload upload)
    {
        if (upload.Content.Length is 0 or > MaxFileSize)
        {
            throw new ArgumentException("Each attachment must be between 1 byte and 10 MB.");
        }

        var normalizedFileName = Path.GetFileName(upload.FileName.Replace('\\', '/'));
        normalizedFileName = new string(normalizedFileName
            .Where(character => !char.IsControl(character))
            .ToArray())
            .Trim();
        if (string.IsNullOrWhiteSpace(normalizedFileName) || normalizedFileName.Length > 255)
        {
            throw new ArgumentException("The attachment filename is invalid.");
        }

        var extension = Path.GetExtension(normalizedFileName).ToLowerInvariant();
        var contentType = GetExpectedContentType(extension);
        var suppliedContentType = upload.ContentType.Split(';', 2)[0].Trim();
        var acceptedContentType = extension == ".csv"
            ? string.Equals(suppliedContentType, "text/csv", StringComparison.OrdinalIgnoreCase) ||
              string.Equals(suppliedContentType, "application/vnd.ms-excel", StringComparison.OrdinalIgnoreCase)
            : string.Equals(contentType, suppliedContentType, StringComparison.OrdinalIgnoreCase);
        if (!acceptedContentType || !HasValidSignature(extension, upload.Content))
        {
            throw new ArgumentException($"The file '{normalizedFileName}' is not an approved file type or is invalid.");
        }

        return new PreparedUpload(upload, normalizedFileName, extension, contentType);
    }

    private static string GetExpectedContentType(string extension) => extension switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".pdf" => "application/pdf",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".txt" => "text/plain",
        ".csv" => "text/csv",
        _ => throw new ArgumentException("This file extension is not approved.")
    };

    private static bool HasValidSignature(string extension, byte[] content)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => content.Length >= 3 &&
                                 content[0] == 0xff && content[1] == 0xd8 && content[2] == 0xff,
            ".png" => content.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            ".pdf" => content.AsSpan().StartsWith("%PDF-"u8),
            ".docx" => IsOfficeDocument(content, "word/document.xml"),
            ".xlsx" => IsOfficeDocument(content, "xl/workbook.xml"),
            ".txt" or ".csv" => IsPlainText(content),
            _ => false
        };
    }

    private static bool IsOfficeDocument(byte[] content, string requiredEntry)
    {
        if (content.Length < 4 || content[0] != 0x50 || content[1] != 0x4b)
        {
            return false;
        }

        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            return archive.GetEntry("[Content_Types].xml") is not null &&
                   archive.GetEntry(requiredEntry) is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static bool IsPlainText(byte[] content)
    {
        try
        {
            var text = new UTF8Encoding(false, true).GetString(content);
            return !text.Any(character =>
                character == '\0' ||
                (char.IsControl(character) && character is not '\r' and not '\n' and not '\t'));
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static TicketAttachmentResponse MapAttachment(TicketAttachment attachment) => new()
    {
        Id = attachment.Id,
        FileName = attachment.FileName,
        ContentType = attachment.ContentType,
        FileSize = attachment.FileSize,
        Visibility = attachment.Visibility,
        UploadedByUserId = attachment.UploadedByUserId,
        UploadedOn = attachment.UploadedOn,
        ScanStatus = attachment.ScanStatus
    };

    private sealed record PreparedUpload(
        TicketAttachmentUpload Upload,
        string FileName,
        string Extension,
        string ContentType);
}
