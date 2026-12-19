namespace SupportOps.Application.DTOs.Tickets;

public sealed record TicketAttachmentDownload(
    Stream Content,
    string FileName,
    string ContentType);
