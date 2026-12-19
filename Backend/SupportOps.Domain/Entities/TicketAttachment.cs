namespace SupportOps.Domain.Entities;

public class TicketAttachment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public int? OrganizationId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public string Visibility { get; set; } = "Public";

    public int UploadedByUserId { get; set; }

    public DateTime UploadedOn { get; set; } = DateTime.UtcNow;

    public string ScanStatus { get; set; } = "Pending";

    public bool IsDeleted { get; set; }

    public DateTime? DeletedOn { get; set; }

    public Ticket Ticket { get; set; } = null!;
}
