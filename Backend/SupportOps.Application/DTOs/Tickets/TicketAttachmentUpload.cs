namespace SupportOps.Application.DTOs.Tickets;

public sealed record TicketAttachmentUpload(
    string FileName,
    string ContentType,
    byte[] Content);
