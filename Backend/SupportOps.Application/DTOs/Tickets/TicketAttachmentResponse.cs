namespace SupportOps.Application.DTOs.Tickets;

public sealed class TicketAttachmentResponse
{
    public int Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public string Visibility { get; set; } = string.Empty;

    public int UploadedByUserId { get; set; }

    public DateTime UploadedOn { get; set; }

    public string ScanStatus { get; set; } = "Pending";
}
