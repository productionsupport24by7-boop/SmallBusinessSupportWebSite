using SupportOps.Application.DTOs.Tickets;

namespace SupportOps.Application.Interfaces;

public interface ITicketCommunicationService
{
    Task<IReadOnlyList<TicketNoteResponse>?> GetNotesAsync(
        int ticketId, int userId, string role, CancellationToken cancellationToken);

    Task<TicketNoteResponse?> AddNoteAsync(
        int ticketId, int userId, string role, string note, string visibility, CancellationToken cancellationToken);

    Task<IReadOnlyList<TicketAttachmentResponse>?> GetAttachmentsAsync(
        int ticketId, int userId, string role, CancellationToken cancellationToken);

    Task<IReadOnlyList<TicketAttachmentResponse>?> AddAttachmentsAsync(
        int ticketId, int userId, string role, string visibility,
        IReadOnlyList<TicketAttachmentUpload> uploads, CancellationToken cancellationToken);

    Task<TicketAttachmentDownload?> GetAttachmentAsync(
        int ticketId, int attachmentId, int userId, string role, CancellationToken cancellationToken);

    Task<bool?> DeleteAttachmentAsync(
        int ticketId, int attachmentId, int userId, string role, CancellationToken cancellationToken);

    Task QueueTicketEventAsync(
        int ticketId, string eventName, string summary, bool internalOnly = false);
}
